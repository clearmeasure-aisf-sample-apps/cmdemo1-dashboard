using System.Collections;

using static Dashboard.Tests.HealthStates;

namespace Dashboard.Tests;

/// <summary>
/// The boundary, null/empty, inconsistent and fixed-value tests of <see cref="HealthSummary" />, the counts the
/// header weighs its round on, declared in <c>src/Dashboard/Health/HealthSummary.cs</c>: the record of three counts
/// with <c>NotHealthy</c> subtracted from them, <c>Level</c> fallen out of the three and <c>Text</c> worded from all
/// four, and <c>Of</c>, the one way the counts are counted out of a heap of answers.
/// <para>
/// What the counts say for the answers a round really brings is pinned where the summary is used:
/// <see cref="HealthSummaryTests" /> pins the level, the words and <c>NotHealthy</c> for every combination a round
/// produces - all healthy, a problem among the answers, everything waiting, answers arriving, a problem before every
/// answer arrived - together with the topology of no nodes and the three singular readings;
/// <see cref="SummaryLevelEdgeCaseTests" /> pins <c>NotHealthy</c> and the level of the eight exact count triples the
/// public constructor is asked to weigh - of the counts that add up and of the one triple that cannot be
/// (<c>10, 20, 5</c>) - and the four levels themselves, their numbers, their names, their order and the text that is
/// and is not one of them.
/// </para>
/// <para>
/// What both of those leave open is pinned here, and only that: the words of counts at the ends of
/// <see cref="int" /> (<c>Text</c>, which neither of those files reads at all) - the largest count there is, healthy
/// throughout; the total at the ends of <see cref="int" /> being the whole count of the topology, where with the
/// validating constructor the difference can no longer overflow and stands within the counts that made it;
/// <c>Of</c> refusing nothing as its source - a source walked
/// over before <c>Of</c> answers, the same source counted the same twice over, a source found changed between two
/// calls and counted as the call found it, a source that dies mid-walk or refuses the walk outright with its
/// exception carried out untouched, and a heap that changes under the walk; and the record that the three counts
/// make - the same counts made twice being one summary, one count moved making another, the same words worded from
/// different counts not being one summary, a copy made through the constructor moving the one count it names and
/// carrying the other two along out of a copy that is not the summary it was copied from, the three counts coming
/// out of the record in the order they went in, and the record's own words - its three counts, its difference, its
/// level and its words - in the one string the record says them in.
/// </para>
/// <para>
/// Nothing here reaches the network and nothing asks a clock what time it is: every count and every heap of answers
/// is one the test brings.
/// </para>
/// </summary>
public class HealthSummaryEdgeCaseTests
{
    // ----- the words of counts at the ends of int

    /// <summary>The words of counts at the ends of <see cref="int" />: the largest count there is, healthy
    /// throughout, says everything being well.</summary>
    [Theory]
    // The ends of int: the largest count there is, healthy throughout.
    [InlineData(int.MaxValue, int.MaxValue, 0, "All 2147483647 nodes healthy")]
    public void TheWordsFollowTheCountsTheyAreGiven(int total, int healthy, int pending, string expected) =>
        Assert.Equal(expected, Summary(total, healthy, pending).Text);

    // ----- the total is the whole count of the topology, at the ends of int

    /// <summary>The constructor validates the counts, so the total is the whole count of the topology: the healthy
    /// and the pending counts stand under it, <c>NotHealthy</c> is what is left of it, and the difference can no
    /// longer overflow - it stays within the counts that made it. The level and the words of those extremes are
    /// pinned elsewhere as far as they are pinned at all: <see cref="SummaryLevelEdgeCaseTests" /> for the level of
    /// exact counts, <see cref="HealthSummaryTests" /> for the words of the counts a round brings.</summary>
    [Theory]
    // The ends of int: the largest count there is with nothing behind it, the largest count there is healthy
    // throughout, and the empty topology.
    [InlineData(int.MaxValue, 0, 0)]
    [InlineData(int.MaxValue, int.MaxValue, 0)]
    [InlineData(0, 0, 0)]
    public void TheTotalIsTheWholeCountOfTheTopologyAtTheEndsOfInt(int total, int healthy, int pending)
    {
        var summary = Summary(total, healthy, pending);

        Assert.True(summary.NotHealthy >= 0);
        Assert.Equal(summary.Total, summary.Healthy + summary.Pending + summary.NotHealthy);
    }

    // ----- the constructor refuses counts a round could never produce

    /// <summary>The constructor refuses the counts a round could never produce and names the argument that is not a
    /// count a round could have counted out: the examples from the issue, a negative part, a part past the total with
    /// nothing negative behind it, and the one row at the ends of <see cref="int" /> whose negative part is the
    /// healthy count.</summary>
    [Theory]
    [InlineData(0, 2, 1, "pending")]
    [InlineData(3, 3, 1, "pending")]
    [InlineData(10, 20, 5, "pending")]
    [InlineData(-1, 0, 0, "total")]
    [InlineData(1, -2, 0, "healthy")]
    [InlineData(1, 0, -3, "pending")]
    [InlineData(2, 3, 0, "pending")]
    [InlineData(1, int.MaxValue, int.MaxValue, "pending")]
    [InlineData(int.MaxValue, int.MinValue, 0, "healthy")]
    public void TheConstructorRefusesTheCountsARoundCouldNeverProduce(int total, int healthy, int pending, string paramName)
    {
        var fault = Assert.Throws<ArgumentOutOfRangeException>(() => new HealthSummary(total, healthy, pending));

        Assert.Equal(paramName, fault.ParamName);
    }

    // ----- Of refuses nothing as its source

    /// <summary>Nothing at all is no heap of answers: <c>Of</c> says so before it counts anything, and says which of
    /// its own arguments was nothing.</summary>
    [Fact]
    public void OfRefusesNothingAsItsSource()
    {
        var fault = Assert.Throws<ArgumentNullException>(() => HealthSummary.Of(null!));

        Assert.Equal("states", fault.ParamName);
    }

    // ----- Of over a source that is counted as it is walked

    /// <summary>The source is walked over before <c>Of</c> answers: the summary holds numbers and not a walk still to
    /// make, so whatever the source hands out as it is walked is counted as the walk reached it, and the walk is over
    /// by the time the counts are read - which is also the last time anything is walked.</summary>
    [Fact]
    public void OfWalksItsSourceOverBeforeItAnswers()
    {
        int read = 0;
        IEnumerable<HealthState> Answers()
        {
            foreach (var state in States(Healthy, Unhealthy, Pending, Unreachable))
            {
                read++;
                yield return state;
            }
        }

        var summary = HealthSummary.Of(Answers());

        Assert.Equal(4, read);
        Assert.Equal(4, summary.Total);
        Assert.Equal(1, summary.Healthy);
        Assert.Equal(1, summary.Pending);

        Assert.Equal(4, read);
    }

    /// <summary>The same source asked twice is walked twice and counted the same both times: <c>Of</c> keeps nothing
    /// of one call for the next, and two calls over one heap of answers make two equal summaries rather than one
    /// summary handed back twice.</summary>
    [Fact]
    public void OfCountsTheSameSourceTheSameTwiceOver()
    {
        var source = new WalkCounting(States(Healthy, Pending, Unreachable, Healthy));

        var first = HealthSummary.Of(source);
        var second = HealthSummary.Of(source);

        Assert.Equal(2, source.Walks);
        Assert.Equal(8, source.ItemsRead);
        Assert.Equal(first, second);
        Assert.NotSame(first, second);
    }

    /// <summary>A summary holds its counts and not the source they were counted from: the heap a summary was made out
    /// of may be emptied and filled with other answers afterwards, and the summary still says what the one call found
    /// - while the same source, asked again, is counted as it stands at that second call.</summary>
    [Fact]
    public void ASummaryHoldsItsCountsAndNotTheSourceTheyWereCountedFrom()
    {
        var source = new WalkCounting(States(Healthy, Pending));
        var counted = HealthSummary.Of(source);

        source.Items.Clear();
        source.Items.Add(Unhealthy);

        Assert.Equal(2, counted.Total);
        Assert.Equal(1, counted.Healthy);
        Assert.Equal(1, counted.Pending);

        var again = HealthSummary.Of(source);

        Assert.Equal(1, again.Total);
        Assert.Equal(0, again.Healthy);
        Assert.Equal(0, again.Pending);
        Assert.NotEqual(counted, again);
    }

    /// <summary>A source that dies on the walk is not swallowed and not answered with counts of what was reached
    /// before the death: the exception the source threw is the exception <c>Of</c> throws, that very one. A source
    /// that refuses to be walked at all dies the same way, and a heap that changes under the walk is the source's own
    /// broken promise rather than a summary counted out of half of it.</summary>
    [Fact]
    public void ASourceThatDiesOnTheWalkDiesOutOfOf()
    {
        var raised = new InvalidOperationException("the third answer never came");
        IEnumerable<HealthState> Broken()
        {
            foreach (var state in States(Healthy, 2))
            {
                yield return state;
            }

            throw raised;
        }

        var fault = Assert.Throws<InvalidOperationException>(() => HealthSummary.Of(Broken()));
        Assert.Same(raised, fault);

        Assert.Throws<InvalidOperationException>(() => HealthSummary.Of(new RefusesTheWalk()));

        List<HealthState> answers = [Healthy, Unhealthy];
        IEnumerable<HealthState> GrowsWhileWalked()
        {
            foreach (var state in answers)
            {
                answers.Add(Healthy);
                yield return state;
            }
        }

        Assert.Throws<InvalidOperationException>(() => HealthSummary.Of(GrowsWhileWalked()));
    }

    // ----- the record: the three counts it is, and the copy made through the constructor

    /// <summary>The same three counts made twice are one summary: equal both ways round, one to the <c>==</c>, not
    /// two to the <c>!=</c>, of one hash code, and of the same hash code from call to call.</summary>
    [Fact]
    public void TheSameThreeCountsMadeTwiceAreOneSummary()
    {
        var first = Summary(7, 5, 2);
        var second = Summary(7, 5, 2);

        Assert.True(first.Equals(second));
        Assert.True(second.Equals(first));
        Assert.True(first == second);
        Assert.False(first != second);
        Assert.Equal(first.GetHashCode(), second.GetHashCode());
        Assert.Equal(first.GetHashCode(), first.GetHashCode());
    }

    /// <summary>The counts a round counted out of its answers are the counts the constructor is given: one summary
    /// either way, before the answers are looked at and after them.</summary>
    [Fact]
    public void TheCountsOfASourceAreTheCountsOfTheRecord()
    {
        Assert.Equal(Summary(4, 1, 2), HealthSummary.Of(States(Healthy, Pending, Pending, Unreachable)));
    }

    /// <summary>One count moved is another summary: the total, the healthy count and the pending count each count on
    /// their own, and counts of nothing are not counts of something. The negative counts that used to stand in here
    /// are no longer a thing: the constructor refuses them outright, so a moved count is refused rather than another
    /// summary.</summary>
    [Theory]
    [InlineData(9, 5, 2)]
    [InlineData(7, 4, 2)]
    [InlineData(7, 5, 1)]
    [InlineData(0, 0, 0)]
    public void OneCountMovedMakesAnotherSummary(int total, int healthy, int pending)
    {
        var summary = Summary(7, 5, 2);
        var moved = Summary(total, healthy, pending);

        Assert.False(summary.Equals(moved));
        Assert.False(moved.Equals(summary));
        Assert.True(summary != moved);
    }

    /// <summary>A summary is one thing: itself, and nothing else - not a null, not the words it says itself in, not a
    /// shape of the same three numbers under another name.</summary>
    [Fact]
    public void ASummaryIsOneSummaryAndNothingElse()
    {
        var summary = Summary(7, 5, 2);

        Assert.True(summary.Equals(summary));
        Assert.False(summary.Equals(null));
        Assert.False(summary.Equals("7 of 7 nodes not healthy"));
        Assert.False(summary.Equals(new { Total = 7, Healthy = 5, Pending = 2 }));
    }

    /// <summary>Equality is of the three counts and not of what they are made to say: two summaries of different
    /// counts word the very same sentence and are not one summary, because the record keeps the counts it was given
    /// and not the reading taken out of them.</summary>
    [Fact]
    public void TwoSummariesThatSayTheSameWordsAreNotOneSummary()
    {
        var first = Summary(5, 1, 2);
        var second = Summary(5, 2, 1);

        Assert.Equal(first.Text, second.Text);
        Assert.False(first.Equals(second));
        Assert.True(first != second);

        var third = Summary(4, 0, 3);
        var fourth = Summary(4, 1, 2);

        Assert.Equal(third.Text, fourth.Text);
        Assert.NotEqual(third, fourth);
    }

    /// <summary>A copy with nothing moved is the summary it was copied from in every way but one: equal to it, one to
    /// the <c>==</c>, of one hash code, and not that same summary in memory.</summary>
    [Fact]
    public void ACopyWithNothingMovedIsThatSummaryAndNotIt()
    {
        var original = Summary(4, 3, 1);
        var copy = new HealthSummary(original.Total, original.Healthy, original.Pending);

        Assert.Equal(original, copy);
        Assert.True(original == copy);
        Assert.False(original != copy);
        Assert.NotSame(original, copy);
        Assert.Equal(original.GetHashCode(), copy.GetHashCode());
    }

    /// <summary>A copy made through the constructor moves the one count it names and carries the other two along,
    /// and the copy's <c>NotHealthy</c> is subtracted from the copy's counts rather than from the counts it came
    /// from - while the summary it was copied from stands exactly where it stood.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(0)]
    public void WithMovesTheCountItNamesAndCarriesTheOtherTwoAlong(int pending)
    {
        var original = Summary(9, 6, 3);
        var moved = new HealthSummary(9, 6, pending);

        Assert.Equal(pending, moved.Pending);
        Assert.Equal(9, moved.Total);
        Assert.Equal(6, moved.Healthy);
        Assert.Equal(3 - pending, moved.NotHealthy);

        Assert.NotEqual(original, moved);
        Assert.Equal(3, original.Pending);
        Assert.Equal(0, original.NotHealthy);
    }

    /// <summary>A copy made through the constructor that moves the total moves what is subtracted from it as well:
    /// the count the copy was not given carries along, and the summary the copy was made from keeps its own total,
    /// its own healthy count and its own difference.</summary>
    [Fact]
    public void ACopysDifferenceIsSubtractedFromItsOwnCounts()
    {
        var original = Summary(9, 6, 3);
        var moved = new HealthSummary(8, 2, 3);

        Assert.Equal(8, moved.Total);
        Assert.Equal(2, moved.Healthy);
        Assert.Equal(3, moved.Pending);
        Assert.Equal(3, moved.NotHealthy);

        Assert.Equal(9, original.Total);
        Assert.Equal(6, original.Healthy);
        Assert.Equal(0, original.NotHealthy);
    }

    /// <summary>The three counts come out of the summary in the order they went in - the total, then the healthy
    /// count, then the pending count - whether the summary is asked for them at once or one after the other, and
    /// what came out goes back in the same way: the summary the three numbers fall apart into is the summary they
    /// were, and the summary of nothing falls apart into nothing and is still that summary.</summary>
    [Fact]
    public void TheThreeCountsComeOutOfTheSummaryInTheOrderTheyWentIn()
    {
        var (total, healthy, pending) = Summary(7, 5, 2);

        Assert.Equal(7, total);
        Assert.Equal(5, healthy);
        Assert.Equal(2, pending);
        Assert.Equal(Summary(7, 5, 2), Summary(total, healthy, pending));

        var summary = Summary(166, 164, 1);
        summary.Deconstruct(out var totalOfTheSummary, out var healthyOfTheSummary, out var pendingOfTheSummary);

        Assert.Equal(166, totalOfTheSummary);
        Assert.Equal(164, healthyOfTheSummary);
        Assert.Equal(1, pendingOfTheSummary);

        var (nothing, none, notPending) = Summary(0, 0, 0);

        Assert.Equal(0, nothing);
        Assert.Equal(0, none);
        Assert.Equal(0, notPending);
    }

    /// <summary>The summary says its whole self in the one string the record says: the three counts in the order
    /// the constructor names them, the difference, the level and the words the counts say - and no reader's culture
    /// turns them: a reader of German is told the same words as the reader of the invariant culture, which is what
    /// the page may count on when it says the summary it holds rather than the words it draws from one.</summary>
    [Fact]
    public void TheSummarySaysItsWholeSelfInTheStringTheRecordSays()
    {
        var summary = Summary(7, 5, 2);
        const string words = "HealthSummary { Total = 7, Healthy = 5, Pending = 2, NotHealthy = 0, Level = Pending, Text = 5 of 7 nodes healthy, 2 being checked }";

        Assert.Equal(words, summary.ToString());
        Assert.Equal("HealthSummary { Total = 1, Healthy = 1, Pending = 0, NotHealthy = 0, Level = AllHealthy, Text = The only node is healthy }", Summary(1, 1, 0).ToString());
        Assert.Equal("HealthSummary { Total = 0, Healthy = 0, Pending = 0, NotHealthy = 0, Level = Empty, Text = No nodes in the topology }", Summary(0, 0, 0).ToString());

        ViewerCulture.German(() => Assert.Equal(words, summary.ToString()));
    }

    /// <summary>A heap of answers that says, from its own side, how many times it was walked and how many answers it
    /// handed out over those walks, so "the same source twice" and "the source found changed between two calls" are
    /// both seen from the source rather than from the summary.</summary>
    private sealed class WalkCounting(HealthState[] answers) : IEnumerable<HealthState>
    {
        public List<HealthState> Items { get; } = [.. answers];

        public int Walks { get; private set; }

        public int ItemsRead { get; private set; }

        public IEnumerator<HealthState> GetEnumerator()
        {
            Walks++;
            return Walk();
        }

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        private IEnumerator<HealthState> Walk()
        {
            foreach (var state in Items)
            {
                ItemsRead++;
                yield return state;
            }
        }
    }

    /// <summary>A heap of answers that will not be walked at all.</summary>
    private sealed class RefusesTheWalk : IEnumerable<HealthState>
    {
        public IEnumerator<HealthState> GetEnumerator() => throw new InvalidOperationException("no walk at all");

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
