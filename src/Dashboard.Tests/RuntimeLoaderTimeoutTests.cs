using System.Net;

namespace Dashboard.Tests;

/// <summary>
/// The two timeout ends of <see cref="RuntimeLoader.ReadLiveDatabaseAsync"/> and
/// <see cref="RuntimeLoader.ReadArchitectureAsync"/>: the read's own wait is the one real
/// <see cref="NodeProber.DefaultTimeout"/> the loader builds on a real timer, so each test waits the real ten
/// seconds out - the loader's words, not a clock the test owns. The other arms of the two reads are pinned in
/// <see cref="DatabaseViewTests"/> and <see cref="ApplicationViewTests"/>.
/// </summary>
public class RuntimeLoaderTimeoutTests
{
    private static RuntimeLoader Loader(StubHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://dashboard.example.net/") }, TimeProvider.System);

    /// <summary>The handler that never answers, the way the prober's own tests build it.</summary>
    private static StubHandler Never() => new((_, cancellationToken) => StubHandler.NeverAsync(cancellationToken));

    /// <summary>A live database whose address never answers is no live file: the read gives up with none and no
    /// error, the way it gives up on a refusal or a failure, when its own wait runs out.</summary>
    [Fact]
    public async Task ALiveFileThatDoesNotAnswerInTimeIsNone()
    {
        var source = new Uri("https://raw.githubusercontent.com/org/repo/main/environments/tdd/database.json");

        var reading = Loader(Never()).ReadLiveDatabaseAsync(source, CancellationToken.None);
        Assert.Null(await reading.WaitAsync(TimeSpan.FromSeconds(60)));
    }

    /// <summary>An architecture whose repository never answers is a failure with the loader's own timeout sentence
    /// for the address it asked for, and no architecture.</summary>
    [Fact]
    public async Task AnArchitectureThatDoesNotAnswerInTimeIsFailedWithTheTimeoutSentence()
    {
        var address = new Uri("https://repo.example.net/diagrams/1.0.42.json");

        var read = await Loader(Never()).ReadArchitectureAsync(address, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(60));

        Assert.Equal(ApplicationReadState.Failed, read.State);
        Assert.Null(read.Architecture);
        Assert.Equal([($"{address} did not answer in time.")], read.Problems);
    }
}
