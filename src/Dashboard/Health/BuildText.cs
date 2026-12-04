using System.Globalization;

namespace Dashboard.Health;

/// <summary>The build's facts in the words of the "Code" card.</summary>
public static class BuildText
{
    /// <summary>How many languages the bar names before the rest becomes "Other": one per colour of the bar.</summary>
    public const int NamedLanguages = 5;

    /// <summary>How many characters of a commit the page shows: git's own short form.</summary>
    private const int ShortCommitLength = 7;

    public const string Other = "Other";

    /// <summary>
    /// The scale of a share: the hundred the percent of the lines of all languages is cut from, as
    /// <see cref="LanguageShare.Percent" /> says it - the one <see cref="Dashboard.Shares.PercentScale" /> every
    /// share of the dashboard stands on.
    /// </summary>
    private const double PercentScale = Dashboard.Shares.PercentScale;

    /// <summary>
    /// The slot the first named language stands on, as the <see cref="LanguageShare.Slot" /> doc says it: 1 for the largest
    /// language, the bar colour <c>langbar__part--1</c>, each of the rest on the slot after it.
    /// </summary>
    private const int FirstNamedSlot = 1;

    /// <summary>
    /// The slot the "Other" part stands on, as the <see cref="LanguageShare.Slot" /> doc says it: 0, the bar colour
    /// <c>langbar__part--0</c>.
    /// </summary>
    private const int OtherSlot = 0;

    /// <summary>
    /// The upper edge of the small-share window <see cref="SharePercent" /> says as <c>&lt;1 %</c>: a share above zero
    /// and below this bound is a language that is there and small, not one that is not; zero itself and the bound itself
    /// are said as whole percentages.
    /// </summary>
    private const double SmallShareBound = 1d;

    /// <summary>
    /// The mark <see cref="SharePercent" /> says instead of the number for a share above zero and below the
    /// <see cref="SmallShareBound" />: the language is there and small, <c>&lt;1 %</c>.
    /// </summary>
    private const string BelowOneMark = "<1";

    /// <summary>
    /// The format of a count: a whole number with group separators, <c>84,210</c>. Read from the one owner,
    /// <see cref="Dashboard.Shares.CountFormat" />.
    /// </summary>
    private const string CountFormat = Dashboard.Shares.CountFormat;

    /// <summary>
    /// The format of a percent and of a number: at most one decimal, none for a whole number - <c>81.2</c>, <c>80</c>.
    /// <see cref="Percent" /> and <see cref="Number" /> both read it, so they round the same way. The one
    /// <see cref="Dashboard.Shares.TenthFormat" /> reads it, so a number of the "Code" card can never say a tenth
    /// differently from the availability and rework lines.
    /// </summary>
    private const string OneDecimalFormat = Dashboard.Shares.TenthFormat;

    /// <summary>The noun <see cref="Problems(int)" /> counts with: <c>1 problem</c>, <c>2 problems</c>.</summary>
    private const string ProblemNoun = "problem";

    /// <summary>The noun <see cref="CrapOver" /> counts with: <c>1 method</c>, <c>2 methods</c>.</summary>
    private const string MethodNoun = "method";

    /// <summary>The unit <see cref="Size(CodeSize)" /> puts after a line count: <c>84,210 lines</c>.</summary>
    private const string LinesWord = "lines";

    /// <summary>The unit <see cref="Size(CodeSize)" /> puts after a file count: <c>1,203 files</c>.</summary>
    private const string FilesWord = "files";

    /// <summary>
    /// The join <see cref="Size(CodeSize)" /> puts between the line count and the file count:
    /// <c>84,210 lines in 1,203 files</c>.
    /// </summary>
    private const string InJoin = " in ";

    /// <summary>The lead <see cref="Complexity" /> and <see cref="Crap" /> put before their largest score: <c>worst 34</c>.</summary>
    private const string WorstLead = "worst";

    /// <summary>The lead <see cref="Complexity" /> puts before its average score: <c>average 1.9</c>.</summary>
    private const string AverageLead = "average";

    /// <summary>
    /// The unit <see cref="Complexity" /> puts after its method count: <c>(5,210 methods)</c>. The card does not
    /// pluralise it, so a count of one says <c>(1 methods)</c>.
    /// </summary>
    private const string MethodsWord = "methods";

    /// <summary>The kind <see cref="Tests" /> puts after the unit test count: <c>1,009 unit</c>.</summary>
    private const string UnitKind = "unit";

    /// <summary>The kind <see cref="Tests" /> puts after the integration test count: <c>240 integration</c>.</summary>
    private const string IntegrationKind = "integration";

    /// <summary>The kind <see cref="Tests" /> puts after the acceptance test count: <c>168 acceptance</c>.</summary>
    private const string AcceptanceKind = "acceptance";

    /// <summary>The tail <see cref="Coverage" /> puts after the line percent: <c>81.2 % of lines</c>.</summary>
    private const string OfLinesTail = "of lines";

    /// <summary>The tail <see cref="Coverage" /> puts after the branch percent: <c>70.1 % of branches</c>.</summary>
    private const string OfBranchesTail = "of branches";

    /// <summary>
    /// The word <see cref="Crap" /> and <see cref="CrapOver" /> call the CRAP limit by: <c>threshold 30</c>,
    /// <c>3 methods over the threshold</c>.
    /// </summary>
    private const string ThresholdWord = "threshold";

    /// <summary>The lead <see cref="CrapOver" /> puts before the CRAP limit: <c>over 30</c>.</summary>
    private const string OverLead = "over";

    /// <summary>
    /// The article <see cref="CrapOver" /> puts before the <see cref="ThresholdWord" /> when the build gave no number
    /// for the limit: <c>over the threshold</c>.
    /// </summary>
    private const string TheArticle = "the ";

    /// <summary>
    /// The lead <see cref="CrapOver" /> puts before the limit when no method is over it: <c>none over 30</c>.
    /// The value is the one <see cref="AvailabilityText.NoneCounted" /> holds, so the two words never drift apart.
    /// </summary>
    private const string NoneLead = AvailabilityText.NoneCounted;

    /// <summary>What <see cref="Problems(int)" /> says for zero: <c>no problems</c>.</summary>
    private const string NoProblems = "no problems";

    /// <summary>
    /// The lead <see cref="BarLabel" /> puts before <see cref="Describe" />: the words the "Code" card's language bar
    /// says of itself in its accessible name, <c>Lines of code by language: </c>.
    /// </summary>
    private const string BarLead = "Lines of code by language: ";

    /// <summary>What every percent word ends with: the <see cref="Dashboard.Shares.PercentSign" />, <c>81.2 %</c>.</summary>
    private const string PercentSign = Dashboard.Shares.PercentSign;

    /// <summary>
    /// The separator between the shares of the bar in words, <see cref="Describe" />, and between a share's parts in
    /// its hover text, <see cref="ShareTitle" />: a comma and a space, <c>C# 73 %, Razor 12 %</c>. The value is the one
    /// <see cref="CardParts.PartSeparator" /> holds.
    /// </summary>
    private const string ListSeparator = CardParts.PartSeparator;

    /// <summary>
    /// The lead between a label and what it says: a colon and a space. <see cref="Tests" /> puts it between the total
    /// and the kinds, <c>1,417: 1,009 unit, 240 integration</c>, and <see cref="ShareTitle" /> between a language's
    /// name and its line count, <c>C#: 1,234 lines, 73 %</c>.
    /// </summary>
    private const string LabelLead = ": ";

    /// <summary>What the page calls itself next to the dashboard's name: the chip of its heading.</summary>
    public const string ThisPage = "this page";

    /// <summary>What the dashboard's own "Code" card is, as the hover text of its section's chip.</summary>
    public const string DashboardHelp =
        "The build that serves this page, as its own site publishes it: the same facts every app of the system reports about its build.";

    /// <summary>Whose code the dashboard's own "Code" card is about: <c>dashboard (this page)</c>.</summary>
    public static string DashboardContext(string name) => $"{name} ({ThisPage})";

    /// <summary>
    /// The first <see cref="ShortCommitLength" /> characters of a commit, cut by <see cref="Clip.At" />: the
    /// dashboard's one rule for cutting a line short at its head without a mark.
    /// </summary>
    public static string ShortCommit(string commit)
    {
        ArgumentNullException.ThrowIfNull(commit);
        return Clip.At(commit, ShortCommitLength);
    }

    /// <summary><c>84,210</c>.</summary>
    public static string Count(long number) => number.ToString(CountFormat, CultureInfo.InvariantCulture);

    /// <summary><c>81.2 %</c>.</summary>
    public static string Percent(double percent) => Number(percent) + PercentSign;

    /// <summary><c>4.2</c>.</summary>
    public static string Number(double number) => number.ToString(OneDecimalFormat, CultureInfo.InvariantCulture);

    /// <summary><c>84,210 lines in 1,203 files</c>.</summary>
    public static string? Size(CodeSize code)
    {
        ArgumentNullException.ThrowIfNull(code);
        return (code.LinesOfCode, code.Files) switch
        {
            ({ } lines, { } files) => $"{Lines(lines)}{InJoin}{Files(files)}",
            ({ } lines, null) => Lines(lines),
            (null, { } files) => Files(files),
            _ => null,
        };
    }

    /// <summary>
    /// The parts of the language bar: the largest languages by name, the rest as "Other", each with its share of the
    /// lines of all languages. Empty without languages.
    /// </summary>
    public static IReadOnlyList<LanguageShare> Shares(CodeSize code)
    {
        ArgumentNullException.ThrowIfNull(code);
        var total = code.Languages.Sum(language => language.Lines);
        if (total <= 0)
        {
            return [];
        }

        var shares = code.Languages
            .Take(NamedLanguages)
            .Select((language, index) => new LanguageShare(language.Name, language.Lines, ShareOf(language.Lines, total), index + FirstNamedSlot))
            .ToList();
        var rest = code.Languages.Skip(NamedLanguages).Sum(language => language.Lines);
        if (rest > 0)
        {
            shares.Add(new LanguageShare(Other, rest, ShareOf(rest, total), OtherSlot));
        }

        return shares;
    }

    /// <summary>
    /// A part's share of the lines of all languages, as the <see cref="LanguageShare.Percent" /> doc says it: the
    /// <see cref="Dashboard.Shares" /> rule of the percent a part holds of a whole - the part's lines over the
    /// whole, then the <see cref="PercentScale" /> - in the one order the dashboard's percents of a part of a whole
    /// are cut.
    /// </summary>
    private static double ShareOf(long lines, long total) => Dashboard.Shares.Of(lines, total);

    /// <summary>The bar in words: <c>C# 73 %, Razor 12 %, Other 15 %</c>.</summary>
    public static string Describe(IEnumerable<LanguageShare> shares) =>
        string.Join(ListSeparator, shares.Select(ShareWords));

    /// <summary>A share in words, its name and its percent, <c>C# 73 %</c>.</summary>
    public static string ShareWords(LanguageShare share)
    {
        ArgumentNullException.ThrowIfNull(share);
        return $"{share.Name} {SharePercent(share.Percent)}";
    }

    /// <summary>
    /// A share as a whole percentage, by <see cref="Dashboard.Shares.WholePercent" />; a share above zero and below
    /// the <see cref="SmallShareBound" /> as <c>&lt;1 %</c>.
    /// </summary>
    public static string SharePercent(double percent) =>
        percent is > 0 and < SmallShareBound
            ? BelowOneMark + PercentSign
            : Dashboard.Shares.WholePercent(percent);

    /// <summary>
    /// A share's line count in words, the same unit word <see cref="Size(CodeSize)" /> says: <c>1,234 lines</c> -
    /// the hover text of one part of the "Code" card's language bar and of one of its legend items.
    /// </summary>
    public static string LinesTitle(LanguageShare share)
    {
        ArgumentNullException.ThrowIfNull(share);
        return Lines(share.Lines);
    }

    /// <summary>
    /// A share's full hover text for a part of the "Code" card's language bar: its name, its line count in words and
    /// its share of the lines of all languages, <c>C#: 1,234 lines, 73 %</c>.
    /// </summary>
    public static string ShareTitle(LanguageShare share)
    {
        ArgumentNullException.ThrowIfNull(share);
        return $"{share.Name}{LabelLead}{LinesTitle(share)}{ListSeparator}{SharePercent(share.Percent)}";
    }

    /// <summary>
    /// The accessible name of the "Code" card's language bar: the lead word and the bar in words,
    /// <c>Lines of code by language: C# 73 %, Razor 12 %, Other 15 %</c>; the lead alone when the bar names no
    /// language.
    /// </summary>
    public static string BarLabel(IEnumerable<LanguageShare> shares)
    {
        ArgumentNullException.ThrowIfNull(shares);
        return BarLead + Describe(shares);
    }

    /// <summary><c>1,417: 1,009 unit, 240 integration, 168 acceptance</c>.</summary>
    public static string Tests(TestCounts tests)
    {
        ArgumentNullException.ThrowIfNull(tests);
        var parts = new CardParts()
            .Add(Counted(tests.Unit, UnitKind))
            .Add(Counted(tests.Integration, IntegrationKind))
            .Add(Counted(tests.Acceptance, AcceptanceKind));
        return parts.Count == 1 ? parts.Join() : $"{Count(tests.Total)}{LabelLead}{parts.Join()}";
    }

    /// <summary><c>81.2 % of lines, 70.1 % of branches</c>.</summary>
    public static string Coverage(CoverageFacts coverage)
    {
        ArgumentNullException.ThrowIfNull(coverage);
        return new CardParts()
            .Add(coverage.LinePercent is { } lines ? $"{Percent(lines)} {OfLinesTail}" : null)
            .Add(coverage.BranchPercent is { } branches ? $"{Percent(branches)} {OfBranchesTail}" : null)
            .Join();
    }

    /// <summary><c>average 1.9, worst 34 (5,210 methods)</c>.</summary>
    public static string Complexity(ComplexityFacts complexity)
    {
        ArgumentNullException.ThrowIfNull(complexity);
        return new CardParts()
            .Add(complexity.Average is { } average ? $"{AverageLead} {Number(average)}" : null)
            .Add(complexity.Max is { } max ? $"{WorstLead} {Count(max)}" : null)
            .Join(complexity.Methods is { } methods ? $"({Count(methods)} {MethodsWord})" : null);
    }

    /// <summary><c>worst 28.5, none over 30</c>; <c>worst 41, 3 methods over 30</c>.</summary>
    public static string Crap(CrapFacts crap)
    {
        ArgumentNullException.ThrowIfNull(crap);
        return new CardParts()
            .Add(crap.Max is { } max ? $"{WorstLead} {Number(max)}" : null)
            .Add(CrapOver(crap) ?? (crap.Threshold is { } threshold ? $"{ThresholdWord} {Number(threshold)}" : null))
            .Join();
    }

    /// <summary><c>1,009 unit</c>; null when the build did not count that kind.</summary>
    private static string? Counted(int? count, string kind) => count is { } value ? $"{Count(value)} {kind}" : null;

    /// <summary><c>84,210 lines</c>: a line count and the unit the card says with it.</summary>
    private static string Lines(long lines) => $"{Count(lines)} {LinesWord}";

    /// <summary><c>1,203 files</c>: a file count and the unit the card says with it.</summary>
    private static string Files(int files) => $"{Count(files)} {FilesWord}";

    /// <summary><c>none over 30</c>, <c>1 method over 30</c>, <c>3 methods over the threshold</c>; null when not counted.</summary>
    private static string? CrapOver(CrapFacts crap)
    {
        var limit = crap.Threshold is { } threshold ? $"{OverLead} {Number(threshold)}" : $"{OverLead} {TheArticle}{ThresholdWord}";
        return crap.OverThreshold switch
        {
            null => null,
            0 => $"{NoneLead} {limit}",
            { } over => $"{Plural.Of((long)over, MethodNoun)} {limit}",
        };
    }

    /// <summary>True when a method's CRAP score is over the threshold: the card marks it.</summary>
    public static bool CrapIsOver(CrapFacts crap)
    {
        ArgumentNullException.ThrowIfNull(crap);
        return crap.IsOver();
    }

    /// <summary><c>no problems</c>, <c>1 problem</c>, <c>12 problems</c>.</summary>
    public static string Problems(int problems) => problems switch
    {
        0 => NoProblems,
        _ => Plural.Of((long)problems, ProblemNoun),
    };
}
