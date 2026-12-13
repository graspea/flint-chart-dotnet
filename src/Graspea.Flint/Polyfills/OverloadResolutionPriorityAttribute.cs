#if !NET9_0_OR_GREATER
namespace System.Runtime.CompilerServices;

/// <summary>The C# 13 overload priority attribute, which the framework declares only from .NET 9, so this copy is
/// compiled for net8.0 alone (a second declaration would conflict with the framework's); the compiler matches it by
/// name. It ranks the <c>IAsyncEnumerable</c> overload above the <c>IEnumerable</c> one for a source that implements
/// both (design §13.5). Compile-time only.</summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Constructor | AttributeTargets.Property, AllowMultiple = false, Inherited = false)]
internal sealed class OverloadResolutionPriorityAttribute(int priority) : Attribute
{
    /// <summary>The priority; higher wins.</summary>
    public int Priority { get; } = priority;
}
#endif
