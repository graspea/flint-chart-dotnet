using Graspea.Flint.Validation.Rules;

namespace Graspea.Flint.Tests.Validation;

/// <summary><c>Js.DateParses</c>, the validator's decision of V8's <c>Date.parse</c> for the dotted dates and decade
/// words that tests/fixtures/flint-chart@1.2.2/probes.json (<c>dateParse</c>) records.</summary>
public sealed class JsDateParseTests
{
    // source: tests/fixtures/flint-chart@1.2.2/probes.json dateParse (V8 Date.parse; node 24.14.1 verified)
    [TestCase("01.15.2020", true)]
    [TestCase("12.01.2020", true)]
    [TestCase("2.30.2020", true)]
    [TestCase("1.1.2020", true)]
    [TestCase("15.01.2020", false)]
    [TestCase("1.32.2020", false)]
    [TestCase("0.15.2020", false)]
    [TestCase("13.01.2020", false)]
    [TestCase("1950s", false)]
    [TestCase("2000s", false)]
    [TestCase("01.01.20", null)]
    [TestCase("1950S", null)]
    [TestCase("50s", null)]
    // V8 reads a last component of 0001..0031 as the day of a year-first date; left undecided
    [TestCase("0.1.0001", null)]
    [TestCase("99.12.0031", null)]
    [TestCase("0/1/0001", null)]
    [TestCase("13.1.0032", false)]
    public void DateParses_DecidesDottedDatesAndDecadeWords(string value, bool? expected) =>
        Assert.That(Js.DateParses(value), Is.EqualTo(expected));
}
