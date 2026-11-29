using Xunit.Sdk;

namespace Dashboard.Tests;

/// <summary>
/// The tests of <see cref="EnumVocabulary{T}" />, the BCL half of an enum's pin written once: that it passes for an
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
        EnumVocabulary<Three>.AssertWholeVocabulary([Three.First, Three.Second, Three.Third], ["First", "Second", "Third"], Three.First);
        EnumVocabulary<Three>.AssertUnderlyingTypeAndNotFlags();
        EnumVocabulary<Three>.AssertNothingOutsideTheVocabularyIsDefined(Three.First, Three.Third);
        EnumVocabulary<Three>.AssertSaysItsOwnNumberOutsideTheVocabulary();
    }

    // ----- the whole vocabulary -----

    [Fact]
    public void AVocabularyMissingAValueFailsAndNamesTheEnum()
    {
        var failure = Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary<Three>.AssertWholeVocabulary([Three.First, Three.Second], ["First", "Second"], Three.First));

        Assert.Contains(nameof(Three), failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AVocabularyInAnotherOrderFails()
    {
        Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary<Three>.AssertWholeVocabulary([Three.Second, Three.First, Three.Third], ["Second", "First", "Third"], Three.First));
    }

    [Fact]
    public void ANameInAnotherCaseOrSpellingFails()
    {
        Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary<Three>.AssertWholeVocabulary([Three.First, Three.Second, Three.Third], ["first", "Second", "Third"], Three.First));
        Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary<Three>.AssertWholeVocabulary([Three.First, Three.Second, Three.Third], ["First", "Second"], Three.First));
    }

    [Fact]
    public void AnUnsetValueThatIsNotTheFirstFails()
    {
        var failure = Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary<Three>.AssertWholeVocabulary([Three.First, Three.Second, Three.Third], ["First", "Second", "Third"], Three.Second));

        Assert.Contains("unset", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AVocabularyThatSkipsANumberOrStartsPastZeroFails()
    {
        Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary<Gapped>.AssertWholeVocabulary([Gapped.Low, Gapped.High], ["Low", "High"], Gapped.Low));
        Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary<StartsAtOne>.AssertWholeVocabulary([StartsAtOne.One, StartsAtOne.Two], ["One", "Two"], default));
    }

    [Fact]
    public void NoListHandedIsRefused()
    {
        Assert.Throws<ArgumentNullException>(() => EnumVocabulary<Three>.AssertWholeVocabulary(null!, ["First"], Three.First));
        Assert.Throws<ArgumentNullException>(() => EnumVocabulary<Three>.AssertWholeVocabulary([Three.First], null!, Three.First));
    }

    // ----- an int underneath, and no set -----

    [Fact]
    public void ASetFailsAndNamesTheEnum()
    {
        var failure = Assert.ThrowsAny<XunitException>(EnumVocabulary<Set>.AssertUnderlyingTypeAndNotFlags);

        Assert.Contains(nameof(Set), failure.Message, StringComparison.Ordinal);
        Assert.Contains("Flags", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnEnumOnALongFailsAndNamesTheEnum()
    {
        var failure = Assert.ThrowsAny<XunitException>(EnumVocabulary<Wide>.AssertUnderlyingTypeAndNotFlags);

        Assert.Contains(nameof(Wide), failure.Message, StringComparison.Ordinal);
        Assert.Contains(nameof(Int64), failure.Message, StringComparison.Ordinal);
    }

    // ----- nothing outside the vocabulary -----

    [Fact]
    public void ABoundaryDrawnInsideTheVocabularyFails()
    {
        // Handed Second as the last, the helper finds Third defined one above it.
        var failure = Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary<Three>.AssertNothingOutsideTheVocabularyIsDefined(Three.First, Three.Second));

        Assert.Contains("outside", failure.Message, StringComparison.Ordinal);

        // Handed Second as the first, the helper finds First defined one below it.
        Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary<Three>.AssertNothingOutsideTheVocabularyIsDefined(Three.Second, Three.Third));
    }

    [Fact]
    public void AGapInsideTheVocabularyFails()
    {
        var failure = Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary<Gapped>.AssertNothingOutsideTheVocabularyIsDefined(Gapped.Low, Gapped.High));

        Assert.Contains("inside", failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AVocabularyThatReachesTheTopOfIntFailsAtTheTopAndStepsNoFurther()
    {
        // The top of int is defined, so it is not "outside"; the helper does not step past it into an overflow.
        Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary<ReachesTheTop>.AssertNothingOutsideTheVocabularyIsDefined(ReachesTheTop.Top, ReachesTheTop.Top));
        Assert.ThrowsAny<XunitException>(EnumVocabulary<ReachesTheTop>.AssertSaysItsOwnNumberOutsideTheVocabulary);
    }

    // ----- a value outside says its own number -----

    [Fact]
    public void AnEnumThatNamesTheTopOfIntDoesNotSayItsNumberThere()
    {
        var failure = Assert.ThrowsAny<XunitException>(EnumVocabulary<ReachesTheTop>.AssertSaysItsOwnNumberOutsideTheVocabulary);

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
        Assert.Equal(["First", "Second", "Third"], EnumVocabulary<Three>.Names);
        Assert.Equal([0, 1, 2], EnumVocabulary<Three>.Numbers);
        Assert.Equal(3, EnumVocabulary<Three>.Count);
        Assert.Equal(typeof(int), EnumVocabulary<Three>.UnderlyingType);
        Assert.False(EnumVocabulary<Three>.IsFlags);
        Assert.Equal(Three.Third, EnumVocabulary<Three>.Of(2));
    }

    [Fact]
    public void TheReadingsSayWhatABrokenVocabularyIs()
    {
        Assert.Equal([0, 2], EnumVocabulary<Gapped>.Numbers);
        Assert.Equal([1, 2], EnumVocabulary<StartsAtOne>.Numbers);
        Assert.True(EnumVocabulary<Set>.IsFlags);
        Assert.Equal(typeof(long), EnumVocabulary<Wide>.UnderlyingType);
    }

    [Fact]
    public void TheFourValuesOutsideAVocabularyStandOnMinusOneTheCountAndTheEndsOfInt()
    {
        var outside = EnumVocabulary<Three>.OutsideOf(3);

        Assert.Equal((Three)(-1), outside.Below);
        Assert.Equal((Three)3, outside.Above);
        Assert.Equal((Three)int.MinValue, outside.Lowest);
        Assert.Equal((Three)int.MaxValue, outside.Highest);
    }

    [Fact]
    public void TheDeclaredMembersAreTheStorageFieldAndTheLiteralsInDeclaredOrder()
    {
        var instance = Assert.Single(EnumVocabulary<Gapped>.InstanceMembers);
        Assert.Equal("value__", instance.Name);

        Assert.Equal(["Low", "High"], EnumVocabulary<Gapped>.Literals.Select(literal => literal.Name));
        Assert.Equal([0, 2], EnumVocabulary<Gapped>.LiteralNumbers);
    }

    [Fact]
    public void ALiteralThatIsNoIntIsNotWidenedIntoOne()
    {
        Assert.Throws<InvalidCastException>(() => EnumVocabulary<Wide>.LiteralNumbers);
    }

    // ----- the declaration, said once -----

    [Fact]
    public void AWellFormedIntBackedVocabularyPassesItsDeclaration()
    {
        EnumVocabulary<Tense>.AssertDeclared([Tense.Past, Tense.Present, Tense.Future], [0, 1, 2], ["Past", "Present", "Future"]);
    }

    [Fact]
    public void ANameSpelledOtherwiseFailsAndNamesTheEnum()
    {
        var failure = Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary<Tense>.AssertDeclared([Tense.Past, Tense.Present, Tense.Future], [0, 1, 2], ["Past", "Presente", "Future"]));

        Assert.Contains(nameof(Tense), failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheNamesInAnotherOrderFailAndNameTheEnum()
    {
        var failure = Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary<Tense>.AssertDeclared([Tense.Past, Tense.Present, Tense.Future], [0, 1, 2], ["Present", "Past", "Future"]));

        Assert.Contains(nameof(Tense), failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ANumberNotOnItsPositionFailsAndNamesTheEnum()
    {
        var failure = Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary<Tense>.AssertDeclared([Tense.Past, Tense.Present, Tense.Future], [0, 1, 3], ["Past", "Present", "Future"]));

        Assert.Contains(nameof(Tense), failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void ASetFailsItsDeclarationAndNamesTheEnum()
    {
        var failure = Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary<Set>.AssertDeclared([Set.None, Set.One, Set.Two], [0, 1, 2], ["None", "One", "Two"]));

        Assert.Contains(nameof(Set), failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void AnEnumOnALongFailsItsDeclarationAndNamesTheEnum()
    {
        var failure = Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary<Wide>.AssertDeclared([Wide.Only], [0], ["Only"]));

        Assert.Contains(nameof(Wide), failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void TheNumbersAndNamesOfDifferentLengthsFailAndNameTheEnum()
    {
        var failure = Assert.ThrowsAny<XunitException>(() =>
            EnumVocabulary<Tense>.AssertDeclared([Tense.Past, Tense.Present, Tense.Future], [0, 1], ["Past", "Present", "Future"]));

        Assert.Contains(nameof(Tense), failure.Message, StringComparison.Ordinal);
    }

    // ----- a name, read as the enum reads it -----

    [Fact]
    public void ANameTheEnumDeclaresIsReadBackAsItsValue()
    {
        // What the enum reads of a name is the value its own Parse reads: the two readings agree. And the spaces a
        // name is padded with are the enum's own: the padded name reads to the same value.
        EnumVocabulary<Tense>.AssertTextOf(["Present", "Future"], []);
    }

    [Fact]
    public void ANameThatIsNotDeclaredFailsAndNamesTheEnum()
    {
        var failure = Assert.ThrowsAny<XunitException>(() => EnumVocabulary<Tense>.AssertTextOf(["Pastern"], []));

        Assert.Contains(nameof(Tense), failure.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void NoNameIsRefused()
    {
        EnumVocabulary<Tense>.AssertTextOf([], [null!, "", "   "]);
    }

    [Fact]
    public void ANameInAnotherCaseOrSpellingIsRefusedWithNoCaseForgiven()
    {
        EnumVocabulary<Tense>.AssertTextOf([], ["present", "Presente"]);
    }
}
