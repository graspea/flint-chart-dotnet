using System.Globalization;

namespace Graspea.Flint.CSharp;

/// <summary>
/// C# expressions for JSON values, shared by the fluent and the model writers. Every typed expression is used only when
/// the value it writes, compared as JSON, equals the input value (design §12.3, the fidelity rule); the methods return
/// null otherwise, and the caller falls back to an <c>Extensions</c> entry or a raw JSON value.
/// </summary>
internal sealed class ValueWriter
{
    private readonly SortedSet<string> _usings;

    public ValueWriter(SortedSet<string> usings, bool qualified = false)
    {
        _usings = usings;
        Qualified = qualified;
    }

    /// <summary>Whether every type is written <c>global::</c>-qualified, for generated code that has no using directives
    /// (design §12.6.3); otherwise types are written by their simple names and their namespaces are collected as usings.</summary>
    public bool Qualified { get; }

    /// <summary>Whether a <c>Json</c> helper call was written, so the class needs the helper.</summary>
    public bool UsesJsonHelper { get; private set; }

    /// <summary>The private helper that parses an <c>Extensions</c> value: <c>Json</c>, or the reserved <c>__flint_Json</c>
    /// in generated code (design §12.6.3).</summary>
    public string JsonHelper => Qualified ? "__flint_Json" : "Json";

    public void Using(string ns) => _usings.Add(ns);

    /// <summary>A type of <paramref name="ns"/>: its simple name, with the namespace added to the usings, or
    /// <c>global::</c>-qualified.</summary>
    public string Type(string ns, string name)
    {
        if (Qualified)
        {
            return $"global::{ns}.{name}";
        }

        Using(ns);
        return name;
    }

    /// <summary>A type of <c>Graspea.Flint</c>, such as <c>Chart</c> or <c>LineChartInterpolate</c>.</summary>
    public string Flint(string name) => Type("Graspea.Flint", name);

    /// <summary>A <c>JsonElement</c> for an <c>Extensions</c> entry: <c>Json("…")</c>.</summary>
    public string Element(JsonItem item)
    {
        UsesJsonHelper = true;
        if (!Qualified)
        {
            Using("System.Text.Json");
        }

        return $"{JsonHelper}({Fragment(item)})";
    }

    /// <summary>A <c>JsonNode?</c> value: scalars through the implicit conversions, the rest parsed.</summary>
    public string Node(JsonItem item)
    {
        switch (item.Kind)
        {
            case JsonItemKind.String:
                return CSharpText.StringLiteral(item.Value!);
            case JsonItemKind.Number when CSharpText.FitsDouble(item.Value!):
                return CSharpText.NumberLiteral(item.Value!);
            case JsonItemKind.True:
                return "true";
            case JsonItemKind.False:
                return "false";
            case JsonItemKind.Null:
                return "null";
            default:
                return $"{Type("System.Text.Json.Nodes", "JsonNode")}.Parse({Fragment(item)})";
        }
    }

    /// <summary>A C# literal holding the compact JSON of the value: a raw string for an object or an array, a regular
    /// string otherwise.</summary>
    public static string Fragment(JsonItem item)
    {
        var json = JsonText.Compact(item);
        return item.IsObject || item.IsArray ? CSharpText.RawStringLiteral(json) : CSharpText.StringLiteral(json);
    }

    /// <summary>A number as a <c>double</c> argument, or null when <c>double</c> cannot hold it.</summary>
    public static string? Number(JsonItem item) =>
        item.IsNumber && CSharpText.FitsDouble(item.Value!) ? CSharpText.NumberLiteral(item.Value!) : null;

    /// <summary>A string-backed constant: <c>Type.Member</c> when registered, <c>new Type("…")</c> otherwise.</summary>
    public string Constant(string type, string value, string? member) =>
        member is null ? $"new {Flint(type)}({CSharpText.StringLiteral(value)})" : $"{Flint(type)}.{member}";

    /// <summary>
    /// A value of a generated options or theming member type (<see cref="MemberName.Type"/>), or null when the type cannot
    /// write exactly this value.
    /// </summary>
    public string? Typed(JsonItem item, string type)
    {
        switch (type)
        {
            case "string":
                return item.IsString ? CSharpText.StringLiteral(item.Value!) : null;
            case "double":
                return Number(item);
            case "bool":
                return item.IsBoolean ? (item.Kind == JsonItemKind.True ? "true" : "false") : null;
            case "JsonNode":
            case "JsonNode?":
                return item.IsNull ? null : Node(item);
            case "Graspea.Flint.ChartSize":
                return Size(item);
            case "Graspea.Flint.ContinuousMarkCrossSection":
                return CrossSection(item);
            case "Graspea.Flint.Theming.TypeWeight" or "Graspea.Flint.Theming.ThemeLength" or "Graspea.Flint.Theming.TickDensity":
                return item.IsString ? CSharpText.StringLiteral(item.Value!) : Number(item);
            case "Graspea.Flint.Theming.LabelOverflow":
                if (item.IsString)
                {
                    return CSharpText.StringLiteral(item.Value!);
                }

                return item.IsArray && item.Items.All(i => i.IsString)
                    ? $"new string[] {{ {string.Join(", ", item.Items.Select(i => CSharpText.StringLiteral(i.Value!)))} }}"
                    : null;
            case "Graspea.Flint.StrokeDash":
                return item.IsString ? CSharpText.StringLiteral(item.Value!) : Lengths(item);
            case "Graspea.Flint.DivergingNeutral":
                return item.Kind == JsonItemKind.False ? $"{Flint("DivergingNeutral")}.Break" : Number(item);
            case "Graspea.Flint.Theming.RuleSpec" or "Graspea.Flint.Theming.MinorGridSpec" or "Graspea.Flint.Theming.LegendSwatchSpec" or "Graspea.Flint.Theming.AxisEnds" or "Graspea.Flint.ChartSource" when item.IsString:
                return CSharpText.StringLiteral(item.Value!); // the string form; the object form is written as a class below
            case "Graspea.Flint.ChartSource" when item.Get("text") is not { IsString: true }:
                return null; // the object form needs its text, which a null or absent text cannot set
            case "Graspea.Flint.ChartChrome" when item.Kind == JsonItemKind.False:
                return $"{Flint("ChartChrome")}.None";
            case "Graspea.Flint.AssistedTargeting" or "Graspea.Flint.TargetDetails" or "Graspea.Flint.SparseFill" or "Graspea.Flint.TitleWrap"
                or "Graspea.Flint.InteractionDefaults" when item.IsBoolean:
                return item.Kind == JsonItemKind.True ? "true" : "false"; // the boolean form; the object form is written as a class below
            case "Graspea.Flint.UpdateTarget" when Selector(item) is { } selector:
                return selector; // a key or where selector alone; any other target is written as a class below
        }

        if (type.EndsWith("[]", StringComparison.Ordinal))
        {
            if (!item.IsArray)
            {
                return null;
            }

            var element = type.Substring(0, type.Length - 2);
            var items = new List<string>();
            foreach (var entry in item.Items)
            {
                var value = !entry.IsNull ? Typed(entry, element) : element == "JsonNode?" ? "null" : IsReference(element) ? "null!" : null;
                if (value is null)
                {
                    return null;
                }

                items.Add(value);
            }

            return $"[{string.Join(", ", items)}]";
        }

        if (MapValueType(type) is (var intKeys, var valueType))
        {
            if (!item.IsObject)
            {
                return null;
            }

            var entries = new List<string>();
            foreach (var member in item.Members)
            {
                var key = intKeys ? (IntKey(member.Key) is { } k ? Invariant(k) : null) : CSharpText.StringLiteral(member.Key);
                var value = member.Value.IsNull ? (valueType == "JsonNode?" ? "null" : IsReference(valueType) ? "null!" : null) : Typed(member.Value, valueType);
                if (key is null || value is null)
                {
                    return null;
                }

                entries.Add($"[{key}] = {value}");
            }

            return entries.Count == 0 ? "new()" : $"new() {{ {string.Join(", ", entries)} }}";
        }

        if (NameTables.StringUnion(type) is { } union)
        {
            // A literal is its static readonly field; any other string converts implicitly.
            return !item.IsString ? null
                : union.Literals.FirstOrDefault(l => l.Wire == item.Value) is { } literal ? $"{TypeName(union.Name)}.{literal.Member}"
                : CSharpText.StringLiteral(item.Value!);
        }

        if (type is "InteractionEntry" or "Graspea.Flint.InteractionEntry" && Preset(item) is { } preset)
        {
            return preset;
        }

        if (NameTables.Union(type) is { } discriminated)
        {
            return Union(discriminated, item);
        }

        return NameTables.Class(type) is { } names && item.IsObject ? Object(names, item) : null;
    }

    /// <summary>
    /// A value of a generated discriminated union: <c>new SetStyleOp { … }</c>, the class its discriminator names, which writes
    /// the discriminator itself; <c>new UnknownChartUpdateOp("…") { Extensions = … }</c> for a discriminator no class has. Null
    /// when the value is not an object with a string discriminator (the library refuses it), or when the class cannot write it
    /// exactly (<see cref="Members"/>).
    /// </summary>
    private string? Union(UnionNames union, JsonItem item)
    {
        if (!item.IsObject || item.Get(union.Discriminator) is not { IsString: true } tag)
        {
            return null;
        }

        if (Array.Find(union.Members, m => m.Wire == tag.Value) is not { } derived)
        {
            var others = item.Members.Where(m => m.Key != union.Discriminator).ToList();
            var unknown = $"new {TypeName(union.Unknown)}({CSharpText.StringLiteral(tag.Value!)})";
            return others.Count == 0 ? unknown : $"{unknown} {{ Extensions = {Extensions(others)} }}";
        }

        return NameTables.Class(derived.Member) is { } names ? Object(names, item, union.Discriminator) : null;
    }

    /// <summary>
    /// <c>InteractionEntry.Navigate(new NavigateOptions { … }, id: "…")</c> for an entry of a known preset that has only
    /// <c>type</c>, <c>id</c> and <c>options</c>; null otherwise, and the entry is written as a class with its options map.
    /// The factory writes no <c>options</c> for an empty options object, so an entry with <c>"options": {}</c> is not one.
    /// </summary>
    private string? Preset(JsonItem item)
    {
        if (!item.IsObject || item.Get("type") is not { IsString: true } type || NameTables.Preset(type.Value!) is not { } preset
            || item.Members.Any(m => m.Key is not ("type" or "id" or "options")) || NameTables.Class(preset.Options) is not { } names)
        {
            return null;
        }

        var options = item.Get("options");
        if (options is not null && (!options.IsObject || options.Members.Count == 0))
        {
            return null;
        }

        var id = item.Get("id");
        if (id is not null && !id.IsString)
        {
            return null;
        }

        if ((options is null ? $"new {TypeName(names.Name)}()" : Object(names, options)) is not { } written)
        {
            return null;
        }

        var arguments = new List<string> { written };
        if (id is not null)
        {
            arguments.Add($"id: {CSharpText.StringLiteral(id.Value!)}");
        }

        return $"{TypeName("Graspea.Flint.InteractionEntry")}.{preset.Method}({string.Join(", ", arguments)})";
    }

    /// <summary>
    /// <c>UpdateTarget.Key(new() { … })</c> or <c>UpdateTarget.Where(new() { … })</c>, with the <c>visual</c> as the second
    /// argument when there is one, for a target whose only member is a <c>select</c> that has a key or a where (not both), at
    /// most a visual and nothing else, each written exactly; null otherwise, and the target is written as a class
    /// (<c>new UpdateTarget { Select = new TargetSelector { … } }</c>).
    /// </summary>
    private string? Selector(JsonItem item)
    {
        if (!item.IsObject || item.Members.Count != 1 || item.Get("select") is not { IsObject: true } select
            || select.Members.Any(m => m.Key is not ("key" or "where" or "visual")))
        {
            return null;
        }

        var key = select.Get("key");
        var where = select.Get("where");
        if ((key is null) == (where is null))
        {
            return null;
        }

        var arguments = new List<string?> { key is not null ? Typed(key, "Dictionary<string, JsonNode?>") : Typed(where!, "Dictionary<string, Graspea.Flint.FilterValue>") };
        if (select.Get("visual") is { } visual)
        {
            arguments.Add(Typed(visual, "Graspea.Flint.TargetVisual"));
        }

        return arguments.Contains(null) ? null : $"{TypeName("Graspea.Flint.UpdateTarget")}.{(key is not null ? "Key" : "Where")}({string.Join(", ", arguments)})";
    }

    /// <summary><c>new T { … }</c> for a generated class: typed members where they write the value, the rest (unknown keys,
    /// nulls, values of another kind) in <c>Extensions</c>; null when the class cannot write the value exactly
    /// (<see cref="Members"/>). The <paramref name="discriminator"/> of a discriminated union's class is left out: the class
    /// writes it.</summary>
    public string? Object(ClassNames names, JsonItem item, string? discriminator = null)
    {
        var (assignments, extensions, exact) = Members(names, item, discriminator);
        if (!exact)
        {
            return null;
        }

        if (extensions.Count > 0)
        {
            assignments.Add($"Extensions = {Extensions(extensions)}");
        }

        var type = TypeName(names.Name);
        return assignments.Count == 0 ? $"new {type}()" : $"new {type} {{ {string.Join(", ", assignments)} }}";
    }

    /// <summary>
    /// The typed assignments (<c>Name = value</c>) and the members left for <c>Extensions</c>, and whether the class writes
    /// the value exactly with them. A member the class writes as <c>null</c> when unset (<see cref="NameTables.WrittenWhenNull"/>)
    /// is left unassigned for a JSON <c>null</c>; the class cannot write the value when such a member is absent, or holds a
    /// value the member cannot hold, because it would write that member twice or add it. The
    /// <paramref name="discriminator"/>, which the class writes itself, is skipped.
    /// </summary>
    public (List<string> Assignments, List<JsonMember> Extensions, bool Exact) Members(ClassNames names, JsonItem item, string? discriminator = null)
    {
        var assignments = new List<string>();
        var extensions = new List<JsonMember>();
        var exact = Array.TrueForAll(NameTables.WrittenWhenNull, m => m.Class != names.Name || item.Get(m.Wire) is not null);
        foreach (var member in item.Members)
        {
            if (member.Key == discriminator)
            {
                continue;
            }

            var declared = names.Members.FirstOrDefault(m => m.Wire == member.Key);
            var writesNull = declared is not null && NameTables.WritesNull(names.Name, member.Key);
            if (writesNull && member.Value.IsNull)
            {
                continue;
            }

            var value = declared is null ? null : Typed(member.Value, declared.Type);
            if (value is null)
            {
                extensions.Add(member);
                exact &= !writesNull;
            }
            else
            {
                assignments.Add($"{declared!.Name} = {value}");
            }
        }

        return (assignments, extensions, exact);
    }

    /// <summary><c>new() { ["k"] = Json("…"), … }</c> for an <c>Extensions</c> dictionary.</summary>
    public string Extensions(IEnumerable<JsonMember> members) =>
        $"new() {{ {string.Join(", ", members.Select(m => $"[{CSharpText.StringLiteral(m.Key)}] = {Element(m.Value)}"))} }}";

    /// <summary>The simple name of a generated class, adding the using of its namespace.</summary>
    public string TypeName(string qualified) => Type(NameTables.Namespace(qualified), NameTables.SimpleName(qualified));

    private string? Size(JsonItem item)
    {
        if (!item.IsObject || item.Members.Count != 2 || item.Get("width") is not { } width || item.Get("height") is not { } height)
        {
            return null;
        }

        return Number(width) is { } w && Number(height) is { } h ? $"new {Flint("ChartSize")}({w}, {h})" : null;
    }

    /// <summary><c>new double[] { 4, 2 }</c> for an array of numbers that <c>double</c> holds, which converts to a
    /// <c>StrokeDash</c>; null otherwise.</summary>
    private static string? Lengths(JsonItem item)
    {
        var lengths = item.IsArray ? item.Items.Select(Number).ToList() : null;
        return lengths is null || lengths.Contains(null) ? null
            : lengths.Count == 0 ? "new double[] { }"
            : $"new double[] {{ {string.Join(", ", lengths)} }}";
    }

    private string? CrossSection(JsonItem item)
    {
        if (Number(item) is { } uniform)
        {
            return uniform;
        }

        if (!item.IsObject || item.Get("x") is not { } xItem || item.Get("y") is not { } yItem || Number(xItem) is not { } x || Number(yItem) is not { } y)
        {
            return null;
        }

        var arguments = new List<string> { x, y };
        foreach (var member in item.Members)
        {
            switch (member.Key)
            {
                case "x":
                case "y":
                    continue;
                case "elasticity" or "maxStretch" when Number(member.Value) is { } number:
                    arguments.Add($"{member.Key}: {number}");
                    continue;
                case "seriesCountAxis" when member.Value.IsString:
                    arguments.Add($"seriesCountAxis: {Constant("SeriesCountAxis", member.Value.Value!, NameTables.SeriesCountAxis(member.Value.Value!))}");
                    continue;
                default:
                    return null;
            }
        }

        return $"{Flint("ContinuousMarkCrossSection")}.Axes({string.Join(", ", arguments)})";
    }

    /// <summary><c>new ChartEncoding { … }</c>: field, type, aggregate, sortOrder, sortBy, scheme, title and the colour
    /// scale members typed, the rest in <c>Extensions</c>.</summary>
    public string Encoding(JsonItem item)
    {
        var assignments = new List<string>();
        var extensions = new List<JsonMember>();
        foreach (var member in item.Members)
        {
            var value = member.Value.IsString ? member.Value.Value! : null;
            var assignment = (member.Key, value) switch
            {
                ("field", { } v) => $"Field = {CSharpText.StringLiteral(v)}",
                ("type", { } v) => $"Type = {Constant("EncodingType", v, NameTables.EncodingType(v))}",
                ("aggregate", { } v) => $"Aggregate = {Constant("Aggregate", v, NameTables.Aggregate(v))}",
                ("sortOrder", { } v) => $"SortOrder = {Constant("SortOrder", v, NameTables.SortOrder(v))}",
                ("sortBy", { } v) => $"SortBy = {CSharpText.StringLiteral(v)}",
                ("scheme", { } v) => $"ColorScheme = {CSharpText.StringLiteral(v)}",
                ("scheme", null) when member.Value.IsArray && member.Value.Items.All(i => i.IsString) =>
                    $"ColorScheme = new string[] {{ {string.Join(", ", member.Value.Items.Select(i => CSharpText.StringLiteral(i.Value!)))} }}",
                ("title", { } v) => $"Title = {CSharpText.StringLiteral(v)}",
                ("title", null) when member.Value.IsNull => $"Title = {Flint("ChannelTitle")}.None",
                ("reverse", null) => Typed(member.Value, "bool") is { } reverse ? $"Reverse = {reverse}" : null,
                ("axis", null) => Typed(member.Value, "bool") is { } axis ? $"Axis = {axis}" : null,
                ("labels", null) => Typed(member.Value, "bool") is { } labels ? $"Labels = {labels}" : null,
                ("mid", null) => Number(member.Value) is { } mid ? $"Mid = {mid}" : null,
                ("bins", { } v) => $"BinsValue = {CSharpText.StringLiteral(v)}",
                ("bins", null) => Number(member.Value) is { } bins ? $"BinsValue = {bins}" : null,
                ("domain", null) => Typed(member.Value, "double[]") is { } domain ? $"Domain = {domain}" : null,
                ("colors", null) => Typed(member.Value, "Dictionary<string, string>") is { } colors ? $"Colors = {colors}" : null,
                _ => null,
            };
            if (assignment is null)
            {
                extensions.Add(member);
            }
            else
            {
                assignments.Add(assignment);
            }
        }

        if (extensions.Count > 0)
        {
            assignments.Add($"Extensions = {Extensions(extensions)}");
        }

        var type = Flint("ChartEncoding");
        return assignments.Count == 0 ? $"new {type}()" : $"new {type} {{ {string.Join(", ", assignments)} }}";
    }

    /// <summary>The field of a plain field binding: a string, or an object whose only member is a string <c>field</c>.</summary>
    public static string? PlainField(JsonItem item) =>
        item.IsString ? item.Value
        : item.IsObject && item.Members.Count == 1 && item.Get("field") is { IsString: true } field ? field.Value
        : null;

    /// <summary><c>SemanticType.X</c> or <c>new SemanticType("…")</c>.</summary>
    public string SemanticType(string name) => Constant("SemanticType", name, NameTables.SemanticType(name)?.Member);

    /// <summary>The semantic type of an annotation that writes as its string form: a string, or an object whose only
    /// member is a string <c>semanticType</c> (the canonical form, design §5.2).</summary>
    public static string? TrivialAnnotation(JsonItem item) =>
        item.IsString ? item.Value
        : item.IsObject && item.Members.Count == 1 && item.Get("semanticType") is { IsString: true } type ? type.Value
        : null;

    /// <summary>An annotation: <c>SemanticType.X</c> for the string form, otherwise <c>new SemanticAnnotation { … }</c>
    /// with unknown keys and nulls in <c>Extensions</c>; null when the value is neither (the reader of the library refuses
    /// it, so it does not happen after the double read).</summary>
    public string? Annotation(JsonItem item)
    {
        if (TrivialAnnotation(item) is { } trivial)
        {
            return SemanticType(trivial);
        }

        if (!item.IsObject || item.Get("semanticType") is not { IsString: true } type)
        {
            return null;
        }

        var assignments = new List<string> { $"Type = {SemanticType(type.Value!)}" };
        var extensions = new List<JsonMember>();
        foreach (var member in item.Members)
        {
            var assignment = member.Key switch
            {
                "semanticType" => string.Empty,
                "intrinsicDomain" => Typed(member.Value, "double[]") is { } domain ? $"IntrinsicDomain = {domain}" : null,
                "unit" => Typed(member.Value, "string") is { } unit ? $"Unit = {unit}" : null,
                "divergingMidpoint" => Number(member.Value) is { } midpoint ? $"DivergingMidpoint = {midpoint}" : null,
                "sortOrder" => Typed(member.Value, "string[]") is { } order ? $"SortOrder = {order}" : null,
                "colors" => Typed(member.Value, "Dictionary<string, string>") is { } colors ? $"Colors = {colors}" : null,
                "polarity" => member.Value.IsString ? $"Polarity = {Constant("Polarity", member.Value.Value!, NameTables.Polarity(member.Value.Value!))}" : null,
                "percentScale" => member.Value.IsString ? $"PercentScale = {Constant("PercentScale", member.Value.Value!, NameTables.PercentScale(member.Value.Value!))}" : null,
                "unitPlacement" => member.Value.IsString ? $"UnitPlacement = {Constant("UnitPlacement", member.Value.Value!, NameTables.UnitPlacement(member.Value.Value!))}" : null,
                "divergingNeutral" => Typed(member.Value, "Graspea.Flint.DivergingNeutral") is { } neutral ? $"DivergingNeutral = {neutral}" : null,
                _ => null,
            };
            if (assignment is null)
            {
                extensions.Add(member);
            }
            else if (assignment.Length > 0)
            {
                assignments.Add(assignment);
            }
        }

        if (extensions.Count > 0)
        {
            assignments.Add($"Extensions = {Extensions(extensions)}");
        }

        return $"new {Flint("SemanticAnnotation")} {{ {string.Join(", ", assignments)} }}";
    }

    /// <summary>For <c>Dictionary&lt;string, T&gt;</c> or <c>Dictionary&lt;int, T&gt;</c>: whether the keys are integers, and
    /// <c>T</c>; null for any other type.</summary>
    internal static (bool IntKeys, string ValueType)? MapValueType(string type)
    {
        foreach (var (prefix, intKeys) in new[] { ("Dictionary<string, ", false), ("Dictionary<int, ", true) })
        {
            if (type.StartsWith(prefix, StringComparison.Ordinal) && type.EndsWith(">", StringComparison.Ordinal))
            {
                return (intKeys, type.Substring(prefix.Length, type.Length - prefix.Length - 1));
            }
        }

        return null;
    }

    /// <summary>The integer of a key in its invariant form (<c>"3"</c>, <c>"-1"</c>), as <c>IntKeyDictionaryConverter</c>
    /// reads it; null for any other key (<c>"03"</c>, <c>"2.5"</c>), which would not write back as itself.</summary>
    internal static int? IntKey(string key) =>
        int.TryParse(key, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value) && Invariant(value) == key ? value : null;

    private static bool IsReference(string type) =>
        type is "string" || type.EndsWith("[]", StringComparison.Ordinal) || type.StartsWith("Dictionary<", StringComparison.Ordinal)
        || NameTables.Class(type) is not null || NameTables.Union(type) is not null;

    internal static string Invariant(int value) => value.ToString(CultureInfo.InvariantCulture);
}
