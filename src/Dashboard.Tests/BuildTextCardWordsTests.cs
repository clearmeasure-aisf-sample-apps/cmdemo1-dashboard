namespace Dashboard.Tests;

/// <summary>
/// The rest of the "Code" card's words, pinned arm by arm: the test kinds of <see cref="BuildText.Tests" />, the tails
/// of <see cref="BuildText.Coverage" />, the lead and count word of <see cref="BuildText.Complexity" />, the threshold
/// words of <see cref="BuildText.Crap" /> and the words of <see cref="BuildText.Problems" /> - including today's
/// wording of a count of one methods, which the card does not pluralise.
/// </summary>
public sealed class BuildTextCardWordsTests
{
    [Fact]
    public void TestsSaysEachKindAfterTheTotal() =>
        Assert.Equal("1,417: 1,009 unit, 240 integration, 168 acceptance", BuildText.Tests(new TestCounts(1009, 240, 168)));

    [Fact]
    public void TestsSaysOneKindWithoutTheTotal() =>
        Assert.Equal("5 unit", BuildText.Tests(new TestCounts(5, null, null)));

    [Fact]
    public void CoverageSaysLinesAndBranches() =>
        Assert.Equal("81.2 % of lines, 70.1 % of branches", BuildText.Coverage(new CoverageFacts(81.2, 70.1)));

    [Fact]
    public void CoverageSaysLinesAlone() =>
        Assert.Equal("81.2 % of lines", BuildText.Coverage(new CoverageFacts(81.2, null)));

    [Fact]
    public void CoverageSaysBranchesAlone() =>
        Assert.Equal("70.1 % of branches", BuildText.Coverage(new CoverageFacts(null, 70.1)));

    [Fact]
    public void ComplexitySaysAverageWorstAndMethods() =>
        Assert.Equal("average 1.9, worst 34 (5,210 methods)", BuildText.Complexity(new ComplexityFacts(1.9, 34, 5210)));

    [Fact]
    public void ComplexityDoesNotPluraliseACountOfOne() =>
        Assert.Equal("worst 34 (1 methods)", BuildText.Complexity(new ComplexityFacts(null, 34, 1)));

    [Fact]
    public void CrapSaysTheThresholdWhenNothingIsCountedOverIt() =>
        Assert.Equal("threshold 30", BuildText.Crap(new CrapFacts(null, 30, null)));

    [Fact]
    public void CrapSaysNoneOverTheThresholdNumber() =>
        Assert.Equal("none over 30", BuildText.Crap(new CrapFacts(null, 30, 0)));

    [Fact]
    public void CrapSaysOneMethodOverTheThresholdNumber() =>
        Assert.Equal("1 method over 30", BuildText.Crap(new CrapFacts(null, 30, 1)));

    [Fact]
    public void CrapSaysMethodsOverTheThresholdNumber() =>
        Assert.Equal("3 methods over 30", BuildText.Crap(new CrapFacts(null, 30, 3)));

    [Fact]
    public void CrapSaysMethodsOverTheThresholdWithoutItsNumber() =>
        Assert.Equal("3 methods over the threshold", BuildText.Crap(new CrapFacts(null, null, 3)));

    [Fact]
    public void ProblemsSaysNoProblemsForZero() =>
        Assert.Equal("no problems", BuildText.Problems(0));

    [Fact]
    public void ProblemsSaysOneProblem() =>
        Assert.Equal("1 problem", BuildText.Problems(1));

    [Fact]
    public void ProblemsSaysTwelveProblems() =>
        Assert.Equal("12 problems", BuildText.Problems(12));
}
