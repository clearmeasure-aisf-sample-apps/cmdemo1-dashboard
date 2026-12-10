using Dashboard;
using Dashboard.Cluster;
using Dashboard.Health;
using Dashboard.Runtime;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

// One HttpClient for topology.json and runtime/ (relative to the dashboard's own address), for the nodes and for the
// pinned versions and the cluster's files (absolute addresses). Both kinds of address go through this one client, so a
// change of host (a Static Web App or a storage-account website) needs no other edit. (Comment only: cuts releases that pick up step changes of the system.)
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<TopologyLoader>();
builder.Services.AddScoped<NodeProber>();
builder.Services.AddScoped<PinnedVersionsReader>();
builder.Services.AddScoped<RuntimeLoader>();
builder.Services.AddScoped<ClusterReader>();

await builder.Build().RunAsync();
