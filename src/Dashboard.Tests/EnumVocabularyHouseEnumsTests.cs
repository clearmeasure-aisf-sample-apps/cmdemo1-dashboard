namespace Dashboard.Tests;

/// <summary>
/// The house's own enums run through <see cref="EnumVocabulary" />: the fifteen vocabularies whose edge-case
/// files pin the ends of <see cref="int" /> by hand, each with its names, in its declared order, and its unset value.
/// The per-enum files keep their own prose and their own claims; this file is the one place the BCL half of the claim
/// is made for all of them at once, so a new word slipped into one of them, a <see cref="FlagsAttribute" /> put on
/// one, or a number written beside one shows up here as well as in the file that reads it.
/// <para>
/// Each fact names only its enum: the ordered values, names, first, last and unset are derived from the BCL by
/// <see cref="EnumVocabulary.AssertClosedIntVocabulary{T}" />, so a word added to an enum is added in one place, not
/// two.
/// </para>
/// </summary>
public class EnumVocabularyHouseEnumsTests
{

    /// <summary>The 2 words of <see cref="TargetKind" />, and nothing outside them.</summary>
    [Fact]
    public void TargetKindIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertClosedIntVocabulary<TargetKind>();
    }

    /// <summary>The 4 words of <see cref="SummaryLevel" />, and nothing outside them.</summary>
    [Fact]
    public void SummaryLevelIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertClosedIntVocabulary<SummaryLevel>();
    }

    /// <summary>The 4 words of <see cref="CheckState" />, and nothing outside them.</summary>
    [Fact]
    public void CheckStateIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertClosedIntVocabulary<CheckState>();
    }

    /// <summary>The 5 words of <see cref="ServingState" />, and nothing outside them.</summary>
    [Fact]
    public void ServingStateIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertClosedIntVocabulary<ServingState>();
    }

    /// <summary>The 6 words of <see cref="ContainerAppState" />, and nothing outside them.</summary>
    [Fact]
    public void ContainerAppStateIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertClosedIntVocabulary<ContainerAppState>();
    }

    /// <summary>The 4 words of <see cref="DashboardView" />, and nothing outside them.</summary>
    [Fact]
    public void DashboardViewIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertClosedIntVocabulary<DashboardView>();
    }

    /// <summary>The 7 words of <see cref="DeploymentState" />, and nothing outside them.</summary>
    [Fact]
    public void DeploymentStateIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertClosedIntVocabulary<DeploymentState>();
    }

    /// <summary>The 8 words of <see cref="EventKind" />, and nothing outside them.</summary>
    [Fact]
    public void EventKindIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertClosedIntVocabulary<EventKind>();
    }

    /// <summary>The 4 words of <see cref="EventLevel" />, and nothing outside them.</summary>
    [Fact]
    public void EventLevelIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertClosedIntVocabulary<EventLevel>();
    }

    /// <summary>The 4 words of <see cref="FrontDoorAgreement" />, and nothing outside them.</summary>
    [Fact]
    public void FrontDoorAgreementIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertClosedIntVocabulary<FrontDoorAgreement>();
    }

    /// <summary>The 4 words of <see cref="PodState" />, and nothing outside them.</summary>
    [Fact]
    public void PodStateIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertClosedIntVocabulary<PodState>();
    }

    /// <summary>The 3 words of <see cref="RuntimeAvailability" />, and nothing outside them.</summary>
    [Fact]
    public void RuntimeAvailabilityIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertClosedIntVocabulary<RuntimeAvailability>();
    }

    /// <summary>The 5 words of <see cref="SourceState" />, and nothing outside them.</summary>
    [Fact]
    public void SourceStateIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertClosedIntVocabulary<SourceState>();
    }

    /// <summary>The 3 words of <see cref="WorkAudience" />, and nothing outside them.</summary>
    [Fact]
    public void WorkAudienceIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertClosedIntVocabulary<WorkAudience>();
    }

    /// <summary>The 5 words of <see cref="ClusterLiveness" />, and nothing outside them.</summary>
    [Fact]
    public void ClusterLivenessIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertClosedIntVocabulary<ClusterLiveness>();
    }
}
