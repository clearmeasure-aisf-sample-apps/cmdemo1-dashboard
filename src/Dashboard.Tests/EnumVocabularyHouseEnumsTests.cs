namespace Dashboard.Tests;

/// <summary>
/// The house's own enums run through <see cref="EnumVocabulary" />: the fifteen vocabularies whose edge-case
/// files pin the ends of <see cref="int" /> by hand, each with its names, in its declared order, and its unset value.
/// The per-enum files keep their own prose and their own claims; this file is the one place the BCL half of the claim
/// is made for all of them at once, so a new word slipped into one of them, a <see cref="FlagsAttribute" /> put on
/// one, or a number written beside one shows up here as well as in the file that reads it.
/// </summary>
public class EnumVocabularyHouseEnumsTests
{

    /// <summary>The 2 words of <see cref="TargetKind" />, and nothing outside them.</summary>
    [Fact]
    public void TargetKindIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertWholeVocabulary<TargetKind>([TargetKind.FrontDoor, TargetKind.Node], ["FrontDoor", "Node"], TargetKind.FrontDoor);
        EnumVocabulary.AssertUnderlyingTypeAndNotFlags<TargetKind>();
        EnumVocabulary.AssertNothingOutsideTheVocabularyIsDefined<TargetKind>(TargetKind.FrontDoor, TargetKind.Node);
        EnumVocabulary.AssertSaysItsOwnNumberOutsideTheVocabulary<TargetKind>(TargetKind.FrontDoor, TargetKind.Node);
    }

    /// <summary>The 4 words of <see cref="SummaryLevel" />, and nothing outside them.</summary>
    [Fact]
    public void SummaryLevelIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertWholeVocabulary<SummaryLevel>([SummaryLevel.Empty, SummaryLevel.Pending, SummaryLevel.AllHealthy, SummaryLevel.Problems], ["Empty", "Pending", "AllHealthy", "Problems"], SummaryLevel.Empty);
        EnumVocabulary.AssertUnderlyingTypeAndNotFlags<SummaryLevel>();
        EnumVocabulary.AssertNothingOutsideTheVocabularyIsDefined<SummaryLevel>(SummaryLevel.Empty, SummaryLevel.Problems);
        EnumVocabulary.AssertSaysItsOwnNumberOutsideTheVocabulary<SummaryLevel>(SummaryLevel.Empty, SummaryLevel.Problems);
    }

    /// <summary>The 4 words of <see cref="CheckState" />, and nothing outside them.</summary>
    [Fact]
    public void CheckStateIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertWholeVocabulary<CheckState>([CheckState.Healthy, CheckState.Degraded, CheckState.Unhealthy, CheckState.Unknown], ["Healthy", "Degraded", "Unhealthy", "Unknown"], CheckState.Healthy);
        EnumVocabulary.AssertUnderlyingTypeAndNotFlags<CheckState>();
        EnumVocabulary.AssertNothingOutsideTheVocabularyIsDefined<CheckState>(CheckState.Healthy, CheckState.Unknown);
        EnumVocabulary.AssertSaysItsOwnNumberOutsideTheVocabulary<CheckState>(CheckState.Healthy, CheckState.Unknown);
    }

    /// <summary>The 5 words of <see cref="ServingState" />, and nothing outside them.</summary>
    [Fact]
    public void ServingStateIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertWholeVocabulary<ServingState>([ServingState.NoNodes, ServingState.Pending, ServingState.Primary, ServingState.FailedOver, ServingState.Down], ["NoNodes", "Pending", "Primary", "FailedOver", "Down"], ServingState.NoNodes);
        EnumVocabulary.AssertUnderlyingTypeAndNotFlags<ServingState>();
        EnumVocabulary.AssertNothingOutsideTheVocabularyIsDefined<ServingState>(ServingState.NoNodes, ServingState.Down);
        EnumVocabulary.AssertSaysItsOwnNumberOutsideTheVocabulary<ServingState>(ServingState.NoNodes, ServingState.Down);
    }

    /// <summary>The 6 words of <see cref="ContainerAppState" />, and nothing outside them.</summary>
    [Fact]
    public void ContainerAppStateIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertWholeVocabulary<ContainerAppState>([ContainerAppState.Probing, ContainerAppState.Waking, ContainerAppState.Responding, ContainerAppState.Healthy, ContainerAppState.Unhealthy, ContainerAppState.NotResponding], ["Probing", "Waking", "Responding", "Healthy", "Unhealthy", "NotResponding"], ContainerAppState.Probing);
        EnumVocabulary.AssertUnderlyingTypeAndNotFlags<ContainerAppState>();
        EnumVocabulary.AssertNothingOutsideTheVocabularyIsDefined<ContainerAppState>(ContainerAppState.Probing, ContainerAppState.NotResponding);
        EnumVocabulary.AssertSaysItsOwnNumberOutsideTheVocabulary<ContainerAppState>(ContainerAppState.Probing, ContainerAppState.NotResponding);
    }

    /// <summary>The 4 words of <see cref="DashboardView" />, and nothing outside them.</summary>
    [Fact]
    public void DashboardViewIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertWholeVocabulary<DashboardView>([DashboardView.Health, DashboardView.Runtime, DashboardView.Cluster, DashboardView.WorkItems], ["Health", "Runtime", "Cluster", "WorkItems"], DashboardView.Health);
        EnumVocabulary.AssertUnderlyingTypeAndNotFlags<DashboardView>();
        EnumVocabulary.AssertNothingOutsideTheVocabularyIsDefined<DashboardView>(DashboardView.Health, DashboardView.WorkItems);
        EnumVocabulary.AssertSaysItsOwnNumberOutsideTheVocabulary<DashboardView>(DashboardView.Health, DashboardView.WorkItems);
    }

    /// <summary>The 7 words of <see cref="DeploymentState" />, and nothing outside them.</summary>
    [Fact]
    public void DeploymentStateIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertWholeVocabulary<DeploymentState>([DeploymentState.Unknown, DeploymentState.Queued, DeploymentState.Executing, DeploymentState.Waiting, DeploymentState.Succeeded, DeploymentState.Failed, DeploymentState.Canceled], ["Unknown", "Queued", "Executing", "Waiting", "Succeeded", "Failed", "Canceled"], DeploymentState.Unknown);
        EnumVocabulary.AssertUnderlyingTypeAndNotFlags<DeploymentState>();
        EnumVocabulary.AssertNothingOutsideTheVocabularyIsDefined<DeploymentState>(DeploymentState.Unknown, DeploymentState.Canceled);
        EnumVocabulary.AssertSaysItsOwnNumberOutsideTheVocabulary<DeploymentState>(DeploymentState.Unknown, DeploymentState.Canceled);
    }

    /// <summary>The 8 words of <see cref="EventKind" />, and nothing outside them.</summary>
    [Fact]
    public void EventKindIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertWholeVocabulary<EventKind>([EventKind.Health, EventKind.HealthCheck, EventKind.Restart, EventKind.Version, EventKind.Serving, EventKind.Pinned, EventKind.Traffic, EventKind.Cluster], ["Health", "HealthCheck", "Restart", "Version", "Serving", "Pinned", "Traffic", "Cluster"], EventKind.Health);
        EnumVocabulary.AssertUnderlyingTypeAndNotFlags<EventKind>();
        EnumVocabulary.AssertNothingOutsideTheVocabularyIsDefined<EventKind>(EventKind.Health, EventKind.Cluster);
        EnumVocabulary.AssertSaysItsOwnNumberOutsideTheVocabulary<EventKind>(EventKind.Health, EventKind.Cluster);
    }

    /// <summary>The 4 words of <see cref="EventLevel" />, and nothing outside them.</summary>
    [Fact]
    public void EventLevelIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertWholeVocabulary<EventLevel>([EventLevel.Info, EventLevel.Good, EventLevel.Warning, EventLevel.Problem], ["Info", "Good", "Warning", "Problem"], EventLevel.Info);
        EnumVocabulary.AssertUnderlyingTypeAndNotFlags<EventLevel>();
        EnumVocabulary.AssertNothingOutsideTheVocabularyIsDefined<EventLevel>(EventLevel.Info, EventLevel.Problem);
        EnumVocabulary.AssertSaysItsOwnNumberOutsideTheVocabulary<EventLevel>(EventLevel.Info, EventLevel.Problem);
    }

    /// <summary>The 4 words of <see cref="FrontDoorAgreement" />, and nothing outside them.</summary>
    [Fact]
    public void FrontDoorAgreementIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertWholeVocabulary<FrontDoorAgreement>([FrontDoorAgreement.NotPresent, FrontDoorAgreement.Pending, FrontDoorAgreement.Agrees, FrontDoorAgreement.Disagrees], ["NotPresent", "Pending", "Agrees", "Disagrees"], FrontDoorAgreement.NotPresent);
        EnumVocabulary.AssertUnderlyingTypeAndNotFlags<FrontDoorAgreement>();
        EnumVocabulary.AssertNothingOutsideTheVocabularyIsDefined<FrontDoorAgreement>(FrontDoorAgreement.NotPresent, FrontDoorAgreement.Disagrees);
        EnumVocabulary.AssertSaysItsOwnNumberOutsideTheVocabulary<FrontDoorAgreement>(FrontDoorAgreement.NotPresent, FrontDoorAgreement.Disagrees);
    }

    /// <summary>The 4 words of <see cref="PodState" />, and nothing outside them.</summary>
    [Fact]
    public void PodStateIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertWholeVocabulary<PodState>([PodState.Ready, PodState.Starting, PodState.Unhealthy, PodState.Finished], ["Ready", "Starting", "Unhealthy", "Finished"], PodState.Ready);
        EnumVocabulary.AssertUnderlyingTypeAndNotFlags<PodState>();
        EnumVocabulary.AssertNothingOutsideTheVocabularyIsDefined<PodState>(PodState.Ready, PodState.Finished);
        EnumVocabulary.AssertSaysItsOwnNumberOutsideTheVocabulary<PodState>(PodState.Ready, PodState.Finished);
    }

    /// <summary>The 3 words of <see cref="RuntimeAvailability" />, and nothing outside them.</summary>
    [Fact]
    public void RuntimeAvailabilityIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertWholeVocabulary<RuntimeAvailability>([RuntimeAvailability.Available, RuntimeAvailability.NotDeployed, RuntimeAvailability.Failed], ["Available", "NotDeployed", "Failed"], RuntimeAvailability.Available);
        EnumVocabulary.AssertUnderlyingTypeAndNotFlags<RuntimeAvailability>();
        EnumVocabulary.AssertNothingOutsideTheVocabularyIsDefined<RuntimeAvailability>(RuntimeAvailability.Available, RuntimeAvailability.Failed);
        EnumVocabulary.AssertSaysItsOwnNumberOutsideTheVocabulary<RuntimeAvailability>(RuntimeAvailability.Available, RuntimeAvailability.Failed);
    }

    /// <summary>The 5 words of <see cref="SourceState" />, and nothing outside them.</summary>
    [Fact]
    public void SourceStateIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertWholeVocabulary<SourceState>([SourceState.Pending, SourceState.Read, SourceState.Missing, SourceState.Unavailable, SourceState.Malformed], ["Pending", "Read", "Missing", "Unavailable", "Malformed"], SourceState.Pending);
        EnumVocabulary.AssertUnderlyingTypeAndNotFlags<SourceState>();
        EnumVocabulary.AssertNothingOutsideTheVocabularyIsDefined<SourceState>(SourceState.Pending, SourceState.Malformed);
        EnumVocabulary.AssertSaysItsOwnNumberOutsideTheVocabulary<SourceState>(SourceState.Pending, SourceState.Malformed);
    }

    /// <summary>The 3 words of <see cref="WorkAudience" />, and nothing outside them.</summary>
    [Fact]
    public void WorkAudienceIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertWholeVocabulary<WorkAudience>([WorkAudience.All, WorkAudience.Bot, WorkAudience.Team], ["All", "Bot", "Team"], WorkAudience.All);
        EnumVocabulary.AssertUnderlyingTypeAndNotFlags<WorkAudience>();
        EnumVocabulary.AssertNothingOutsideTheVocabularyIsDefined<WorkAudience>(WorkAudience.All, WorkAudience.Team);
        EnumVocabulary.AssertSaysItsOwnNumberOutsideTheVocabulary<WorkAudience>(WorkAudience.All, WorkAudience.Team);
    }

    /// <summary>The 5 words of <see cref="ClusterLiveness" />, and nothing outside them.</summary>
    [Fact]
    public void ClusterLivenessIsAClosedIntVocabulary()
    {
        EnumVocabulary.AssertWholeVocabulary<ClusterLiveness>([ClusterLiveness.Pending, ClusterLiveness.Live, ClusterLiveness.Stale, ClusterLiveness.Silent, ClusterLiveness.Unreadable], ["Pending", "Live", "Stale", "Silent", "Unreadable"], ClusterLiveness.Pending);
        EnumVocabulary.AssertUnderlyingTypeAndNotFlags<ClusterLiveness>();
        EnumVocabulary.AssertNothingOutsideTheVocabularyIsDefined<ClusterLiveness>(ClusterLiveness.Pending, ClusterLiveness.Unreadable);
        EnumVocabulary.AssertSaysItsOwnNumberOutsideTheVocabulary<ClusterLiveness>(ClusterLiveness.Pending, ClusterLiveness.Unreadable);
    }
}
