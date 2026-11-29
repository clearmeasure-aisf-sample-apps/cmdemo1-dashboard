using Dashboard.Work;

namespace Dashboard.Health;

/// <summary>
/// The six last system-file reads of a DashboardMonitor, named by kind: delivery, work items, cost, deployments,
/// build info, and resource health.
/// </summary>
public sealed record SystemReads(
    DeliveryReport? Delivery,
    WorkItemsReport? WorkItems,
    bool WorkItemsAsked,
    WorkItemsRead WorkItemsRead,
    CostReport? Cost,
    DeploymentsReport? Deployments,
    BuildInfo? DashboardBuild,
    ResourceHealthReport? ResourceHealth);
