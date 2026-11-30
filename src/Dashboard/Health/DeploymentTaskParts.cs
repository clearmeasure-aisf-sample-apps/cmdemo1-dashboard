using System.Text.Json;

namespace Dashboard.Health;

/// <summary>
/// The parts every entry of the deployments file says of one Octopus Deploy task, read once for both lists: an entry
/// of <c>deployments</c> (<see cref="Deployment"/>) and an entry of <c>recent</c> (<see cref="RecentDeployment"/>).
/// Each list names the word its state is under (<c>state</c> or <c>result</c>) and adds only the rules that are its own.
/// </summary>
/// <param name="Word">The state, or the result, in the file's own word.</param>
/// <param name="Meant">What <see cref="Word"/> means, settled once by <see cref="Deployment.Of"/>.</param>
internal sealed record DeploymentTaskParts(
    string Project,
    string Environment,
    string Release,
    string Word,
    DeploymentState Meant,
    DateTimeOffset? Since,
    DateTimeOffset? Finished,
    Uri? Url,
    string? StartedBy)
{
    /// <summary>
    /// Null for an entry without a project, an environment, a release or a word under <paramref name="stateWord"/>;
    /// every other part is null where the file does not give it.
    /// </summary>
    internal static DeploymentTaskParts? Read(JsonElement element, string stateWord) =>
        JsonRead.Text(element, Deployment.ProjectWord) is { } project && JsonRead.Text(element, Deployment.EnvironmentWord) is { } environment
            && JsonRead.Text(element, Deployment.ReleaseWord) is { } release && JsonRead.Text(element, stateWord) is { } word
            ? new DeploymentTaskParts(
                project,
                environment,
                release,
                word,
                Deployment.Of(word),
                JsonRead.Time(element, Deployment.SinceWord),
                JsonRead.Time(element, Deployment.FinishedWord),
                JsonRead.Address(element, Deployment.UrlWord),
                JsonRead.Text(element, Deployment.StartedByWord))
            : null;
}
