using Xunit.Sdk;

namespace Dashboard.Tests;

/// <summary>
/// The tests of <see cref="EnumVocabulary" />, the BCL half of an enum's pin written once: that it passes for an
/// enum that keeps the house's claim, and - just as much - that it fails, naming the enum, for one that does not, so
/// that a pin handed to it can never pass by saying nothing.
/// <para>
/// The enums the helper is tried against are declared here, each one breaking exactly one part of the claim; the
/// house's own enums are run through it in <see cref="EnumVocabularyHouseEnumsTests" />.
/// </para>
/// </summary>
public class EnumVocabularyTests
{
    private enum Three
    {
        First,
        Second,
        Third,
    }

    [Flags]
    private enum Set
    {
        None = 0,
        One = 1,
        Two = 2,
    }

    private enum Wide : long
    {
        Only,
    }

    private enum Gapped
    {
        Low = 0,
        High = 2,
    }

    private enum StartsAtOne
    {
        One = 1,
        Two = 2,
    }

    private enum ReachesTheTop
    {
        Bottom = 0,
        Top = int.MaxValue,
    }

    private enum Tense
    {
        Past,
        Present,
        Future,
    }

    // ----- a vocabulary that keeps the claim passes -----

    [Fact]
    public void AVocabularyThatKeepsTheClaimPassesEveryPart()
    {
        EnumVocabulary.AssertWholeVocabulary<Three>([Three.First, Three.Second, Three.Third], ["First", "Second", "Third"], Three.First);
        EnumVocabulary.AssertUnderlyingTypeAndNotFlags<Three>();
        EnumVocabulary.AssertNothingOutsideTheVocabularyIsDefined<Three>(Three.First, Three.Third);
        EnumVocabulary.AssertSaysItsOwnNumberOutsideTheVocabulary<Three>(Three.First, Three.Third);
    }

    // ----- the whole vocabulary -----

    [Fact]
    public void AVocabularyMissingAValueFailsAndNamesTheEnum()
    {
        var failure = Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary.AssertWholeVocabulary<Three>([Three.First, Three.Second], ["First", "Second"], Three.First));

        Assert.Contains(nameof(Three), failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ANameMismatchFailsAndNamesTheEnum()
    {
        var failure = Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary.AssertWholeVocabulary<Three>([Three.First, Three.Second, Three.Third], ["First", "WRONG", "Third"], Three.First));

        Assert.Contains(nameof(Three), failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AVocabularyInAnotherOrderFails()
    {
        Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary.AssertWholeVocabulary<Three>([Three.Second, Three.First, Three.Third], ["Second", "First", "Third"], Three.First));
    }

    [Fact]
    public void ANameInAnotherCaseOrSpellingFails()
    {
        Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary.AssertWholeVocabulary<Three>([Three.First, Three.Second, Three.Third], ["first", "Second", "Third"], Three.First));
        Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary.AssertWholeVocabulary<Three>([Three.First, Three.Second, Three.Third], ["First", "Second"], Three.First));
    }

    [Fact]
    public void AnUnsetValueThatIsNotTheFirstFails()
    {
        var failure = Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary.AssertWholeVocabulary<Three>([Three.First, Three.Second, Three.Third], ["First", "Second", "Third"], Three.Second));

        Assert.Contains("unset", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AVocabularyThatSkipsANumberOrStartsPastZeroFails()
    {
        Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary.AssertWholeVocabulary<Gapped>([Gapped.Low, Gapped.High], ["Low", "High"], Gapped.Low));
        Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary.AssertWholeVocabulary<StartsAtOne>([StartsAtOne.One, StartsAtOne.Two], ["One", "Two"], default));
    }

    [Fact]
    public void NoListHandedIsRefused()
    {
        Assert.Throws<ArgumentNullException>(() => EnumVocabulary.AssertWholeVocabulary<Three>(null!, ["First"], Three.First));
        Assert.Throws<ArgumentNullException>(() => EnumVocabulary.AssertWholeVocabulary<Three>([Three.First], null!, Three.First));
    }

    // ----- an int underneath, and no set -----

    [Fact]
    public void ASetFailsAndNamesTheEnum()
    {
        var failure = Assert.ThrowsAny<XunitException>(EnumVocabulary.AssertUnderlyingTypeAndNotFlags<Set>);

        Assert.Contains(nameof(Set), failure.Message, StringComparison.Ordinal);
        Assert.Contains("Flags", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnEnumOnALongFailsAndNamesTheEnum()
    {
        var failure = Assert.ThrowsAny<XunitException>(EnumVocabulary.AssertUnderlyingTypeAndNotFlags<Wide>);

        Assert.Contains(nameof(Wide), failure.Message, StringComparison.Ordinal);
        Assert.Contains(nameof(Int64), failure.Message, StringComparison.Ordinal);
    }

    // ----- nothing outside the vocabulary -----

    [Fact]
    public void ABoundaryDrawnInsideTheVocabularyFails()
    {
        // Handed Second as the last, the helper finds Third defined one above it.
        var failure = Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary.AssertNothingOutsideTheVocabularyIsDefined<Three>(Three.First, Three.Second));

        Assert.Contains("outside", failure.Message, StringComparison.Ordinal);

        // Handed Second as the first, the helper finds First defined one below it.
        Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary.AssertNothingOutsideTheVocabularyIsDefined<Three>(Three.Second, Three.Third));
    }

    [Fact]
    public void AGapInsideTheVocabularyFails()
    {
        var failure = Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary.AssertNothingOutsideTheVocabularyIsDefined<Gapped>(Gapped.Low, Gapped.High));

        Assert.Contains("inside", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AVocabularyThatReachesTheTopOfIntFailsAtTheTopAndStepsNoFurther()
    {
        // The top of int is defined, so it is not "outside"; the helper does not step past it into an overflow.
        Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary.AssertNothingOutsideTheVocabularyIsDefined<ReachesTheTop>(ReachesTheTop.Top, ReachesTheTop.Top));
        Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary.AssertSaysItsOwnNumberOutsideTheVocabulary<ReachesTheTop>(ReachesTheTop.Top, ReachesTheTop.Top));
    }

    // ----- unset + nothing outside -----

    [Fact]
    public void AnUnsetValueWithNothingOutsidePasses()
    {
        EnumVocabulary.AssertUnsetIsFirstAndNothingOutsideIsDefined<Three>(Three.First, Three.Third, 3);
    }

    [Fact]
    public void AWrongUnsetValueFailsAndNamesTheEnum()
    {
        var failure = Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary.AssertUnsetIsFirstAndNothingOutsideIsDefined<Three>(Three.Second, Three.Third, 3));

        Assert.Contains(nameof(Three), failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ACountThatMakesAboveDefinedFailsAndNamesTheEnum()
    {
        // Handed 2, the value standing on it is Third, defined; Above is no longer outside.
        var failure = Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary.AssertUnsetIsFirstAndNothingOutsideIsDefined<Three>(Three.First, Three.Third, 2));

        Assert.Contains(nameof(Three), failure.Message, StringComparison.Ordinal);
    }

    // ----- a value outside says its own number -----

    [Fact]
    public void AnEnumThatNamesTheTopOfIntDoesNotSayItsNumberThere()
    {
        var failure = Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary.AssertSaysItsOwnNumberOutsideTheVocabulary<ReachesTheTop>(ReachesTheTop.Top, ReachesTheTop.Top));

        Assert.Contains(nameof(ReachesTheTop), failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheEndsOfIntAreSpelledAsTheBclSpellsThem()
    {
        Assert.Equal("-2147483648", ((Three)int.MinValue).ToString());
        Assert.Equal("2147483647", ((Three)int.MaxValue).ToString());
        Assert.Equal("3", ((Three)3).ToString());
        Assert.Equal("-1", ((Three)(-1)).ToString());
    }

    // ----- the readings an enum's own file asserts its words against -----

    [Fact]
    public void TheReadingsOfAVocabularyAreItsNamesNumbersCountAndType()
    {
        Assert.Equal(["First", "Second", "Third"], EnumVocabulary.Names<Three>());
        Assert.Equal([0, 1, 2], EnumVocabulary.Numbers<Three>());
        Assert.Equal(3, EnumVocabulary.Count<Three>());
        Assert.Equal(typeof(int), EnumVocabulary.UnderlyingType<Three>());
        Assert.False(EnumVocabulary.IsFlags<Three>());
        Assert.Equal(Three.Third, EnumVocabulary.Of<Three>(2));
    }

    [Fact]
    public void TheReadingsSayWhatABrokenVocabularyIs()
    {
        Assert.Equal([0, 2], EnumVocabulary.Numbers<Gapped>());
        Assert.Equal([1, 2], EnumVocabulary.Numbers<StartsAtOne>());
        Assert.True(EnumVocabulary.IsFlags<Set>());
        Assert.Equal(typeof(long), EnumVocabulary.UnderlyingType<Wide>());
    }

    [Fact]
    public void TheFourValuesOutsideAVocabularyStandOnMinusOneTheCountAndTheEndsOfInt()
    {
        var outside = EnumVocabulary.OutsideOf<Three>(3);

        Assert.Equal((Three)(-1), outside.Below);
        Assert.Equal((Three)3, outside.Above);
        Assert.Equal((Three)int.MinValue, outside.Lowest);
        Assert.Equal((Three)int.MaxValue, outside.Highest);
    }

    [Fact]
    public void TheDeclaredMembersAreTheStorageFieldAndTheLiteralsInDeclaredOrder()
    {
        var instance = Assert.Single(EnumVocabulary.InstanceMembers<Gapped>());
        Assert.Equal("value__", instance.Name);

        Assert.Equal(["Low", "High"], EnumVocabulary.Literals<Gapped>().Select(literal => literal.Name));
        Assert.Equal([0, 2], EnumVocabulary.LiteralNumbers<Gapped>());
    }

    [Fact]
    public void ALiteralThatIsNoIntIsNotWidenedIntoOne()
    {
        Assert.Throws<InvalidCastException>(() => EnumVocabulary.LiteralNumbers<Wide>());
    }

    // ----- the declaration, said once -----

    [Fact]
    public void AWellFormedIntBackedVocabularyPassesItsDeclaration()
    {
        EnumVocabulary.AssertDeclared<Tense>([Tense.Past, Tense.Present, Tense.Future], [0, 1, 2], ["Past", "Present", "Future"]);
    }

    [Fact]
    public void ANameSpelledOtherwiseFailsAndNamesTheEnum()
    {
        var failure = Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary.AssertDeclared<Tense>([Tense.Past, Tense.Present, Tense.Future], [0, 1, 2], ["Past", "Presente", "Future"]));

        Assert.Contains(nameof(Tense), failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheNamesInAnotherOrderFailAndNameTheEnum()
    {
        var failure = Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary.AssertDeclared<Tense>([Tense.Past, Tense.Present, Tense.Future], [0, 1, 2], ["Present", "Past", "Future"]));

        Assert.Contains(nameof(Tense), failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ANumberNotOnItsPositionFailsAndNamesTheEnum()
    {
        var failure = Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary.AssertDeclared<Tense>([Tense.Past, Tense.Present, Tense.Future], [0, 1, 3], ["Past", "Present", "Future"]));

        Assert.Contains(nameof(Tense), failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ASetFailsItsDeclarationAndNamesTheEnum()
    {
        var failure = Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary.AssertDeclared<Set>([Set.None, Set.One, Set.Two], [0, 1, 2], ["None", "One", "Two"]));

        Assert.Contains(nameof(Set), failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnEnumOnALongFailsItsDeclarationAndNamesTheEnum()
    {
        var failure = Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary.AssertDeclared<Wide>([Wide.Only], [0], ["Only"]));

        Assert.Contains(nameof(Wide), failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheNumbersAndNamesOfDifferentLengthsFailAndNameTheEnum()
    {
        var failure = Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary.AssertDeclared<Tense>([Tense.Past, Tense.Present, Tense.Future], [0, 1], ["Past", "Present", "Future"]));

        Assert.Contains(nameof(Tense), failure.Message, StringComparison.Ordinal);
    }

    // ----- a name, read as the enum reads it -----

    [Fact]
    public void ANameTheEnumDeclaresIsReadBackAsItsValue()
    {
        // What the enum reads of a name is the value its own Parse reads: the two readings agree. And the spaces a
        // name is padded with are the enum's own: the padded name reads to the same value.
        EnumVocabulary.AssertTextOf<Tense>(["Present", "Future"], []);
    }

    [Fact]
    public void ANameThatIsNotDeclaredFailsAndNamesTheEnum()
    {
        var failure = Assert.ThrowsAny<XunitException>(() => EnumVocabulary.AssertTextOf<Tense>(["Pastern"], []));

        Assert.Contains(nameof(Tense), failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void NoNameIsRefused()
    {
        EnumVocabulary.AssertTextOf<Tense>([], [null!, "", "   "]);
    }

    [Fact]
    public void ANameInAnotherCaseOrSpellingIsRefusedWithNoCaseForgiven()
    {
        EnumVocabulary.AssertTextOf<Tense>([], ["present", "Presente"]);
    }
}
