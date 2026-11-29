using System.Net;

namespace Dashboard.Tests;

/// <summary>
/// The three load-failure sentences the two loaders of the dashboard's own site say when a file cannot be read,
/// held once in <see cref="FileProblems" /> instead of typed out by <see cref="RuntimeLoader" /> and
/// <see cref="TopologyLoader" /> (#2387). The words are pinned here so the holder cannot be reworded quietly,
/// and each loader path is walked through a <see cref="StubHandler" /> to show the loader still says the
/// holder's words: a non-success status and an <see cref="HttpRequestException" /> for
/// <see cref="RuntimeLoader.LoadIndexAsync"/>, <see cref="RuntimeLoader.ReadArchitectureAsync"/>, and
/// <see cref="TopologyLoader.LoadAsync"/>, including an architecture address with an escaped character
/// (<c>%20</c>) so <see cref="Uri.ToString"/> is kept rather than <see cref="Uri.AbsoluteUri"/>.
/// </summary>
public class FileProblemsLoadFailureTests
{
    // --------------------------------------------------------------------------- the words themselves

    /// <summary>The three load-failure sentences, word for word, as the page has always shown them: the holder is a
    /// place to keep them, not a licence to reword them. Unlike the three file-reader ends, these are full sentences
    /// with a full stop (the not-loaded sentence ends with the reason, which carries no full stop of its own).</summary>
    [Fact]
    public void TheLoadFailureMembersSayWhatTheLoadersHaveAlwaysSaid()
    {
        Assert.Equal("The server answered HTTP 500 for topology.json.", FileProblems.ServerAnswered(500, "topology.json"));
        Assert.Equal("topology.json could not be loaded: offline", FileProblems.NotLoaded("topology.json", "offline"));
        Assert.Equal("runtime/index.json is no path of this site.", FileProblems.NoPathOfThisSite("runtime/index.json"));
    }

    /// <summary>The not-loaded sentence takes the subject the loader names: a path in the runtime loader, the words
    /// <c>The file</c> in the topology loader. The shown text is the subject, a colon, and the reason - no full stop,
    /// the way the reason is worded by the framework.</summary>
    [Fact]
    public void TheNotLoadedSentenceKeepsTheSubjectTheLoaderNames()
    {
        Assert.Equal("The file could not be loaded: connection refused", FileProblems.NotLoaded("The file", "connection refused"));
        Assert.Equal("runtime/uat.json could not be loaded: offline", FileProblems.NotLoaded("runtime/uat.json", "offline"));
    }

    // --------------------------------------------------------------------------- the loaders say the holder's words

    /// <summary>A non-success status from the server: the runtime loader's <see cref="RuntimeLoader.LoadIndexAsync"/>
    /// says the holder's server-answered words for the path it asked for, including the <c>runtime/</c> folder the
    /// loader builds into the path.</summary>
    [Fact]
    public async Task LoadIndexSaysTheHoldersServerAnsweredWords()
    {
        var loader = Loader(new StubHandler(_ => StubHandler.Answer(HttpStatusCode.InternalServerError)));

        var result = await loader.LoadIndexAsync(CancellationToken.None);

        Assert.Equal(RuntimeAvailability.Failed, result.Availability);
        Assert.Equal([FileProblems.ServerAnswered(500, "runtime/index.json")], result.Errors);
    }

    /// <summary>A request that failed: the runtime loader's <see cref="RuntimeLoader.LoadIndexAsync"/> says the
    /// holder's not-loaded words for the path it asked for, with the reason the handler threw.</summary>
    [Fact]
    public async Task LoadIndexSaysTheHoldersNotLoadedWords()
    {
        var loader = Loader(new StubHandler(_ => throw new HttpRequestException("offline")));

        var result = await loader.LoadIndexAsync(CancellationToken.None);

        Assert.Equal(RuntimeAvailability.Failed, result.Availability);
        Assert.Equal([FileProblems.NotLoaded("runtime/index.json", "offline")], result.Errors);
    }

    /// <summary>A non-success status from the server: <see cref="TopologyLoader.LoadAsync"/> says the holder's
    /// server-answered words for the file it asked for.</summary>
    [Fact]
    public async Task TopologyLoadSaysTheHoldersServerAnsweredWords()
    {
        var loader = TopologyLoaderOf(new StubHandler(_ => StubHandler.Answer(HttpStatusCode.NotFound)));

        var result = await loader.LoadAsync(CancellationToken.None);

        Assert.False(result.IsValid);
        Assert.Equal(FileProblems.ServerAnswered(404, TopologyLoader.FileName), Assert.Single(result.Errors));
    }

    /// <summary>A request that failed: <see cref="TopologyLoader.LoadAsync"/> says the holder's not-loaded words with
    /// the subject <c>The file</c>, the way the topology loader has always said it, and the reason the handler threw.</summary>
    [Fact]
    public async Task TopologyLoadSaysTheHoldersNotLoadedWordsWithTheFileSubject()
    {
        var loader = TopologyLoaderOf(new StubHandler(_ => throw new HttpRequestException("connection refused")));

        var result = await loader.LoadAsync(CancellationToken.None);

        Assert.False(result.IsValid);
        Assert.Equal(FileProblems.NotLoaded("The file", "connection refused"), Assert.Single(result.Errors));
    }

    /// <summary>A non-success status from the server: <see cref="RuntimeLoader.ReadArchitectureAsync"/> says the
    /// holder's server-answered words for the address it asked for. The address is an escaped one (<c>%20</c>), so the
    /// words the holder says carry the escaped form - the text <see cref="Uri.ToString"/> writes - and not the
    /// unescaped form <see cref="Uri.AbsoluteUri"/> would write.</summary>
    [Fact]
    public async Task ReadArchitectureSaysTheHoldersServerAnsweredWordsForAnEscapedAddress()
    {
        var address = new Uri("https://repo.example.net/diagrams/1.0.42 json.json");
        var expectedAddress = address.ToString(); // "https://repo.example.net/diagrams/1.0.42%20json.json"
        var expected = FileProblems.ServerAnswered(500, expectedAddress);

        var loader = Loader(new StubHandler(_ => StubHandler.Answer(HttpStatusCode.InternalServerError)));

        var result = await loader.ReadArchitectureAsync(address, CancellationToken.None);

        Assert.Equal(ApplicationReadState.Failed, result.State);
        Assert.Null(result.Architecture);
        Assert.Equal([expected], result.Problems);
    }

    /// <summary>A request that failed: <see cref="RuntimeLoader.ReadArchitectureAsync"/> says the holder's not-loaded
    /// words for the address it asked for, with the escaped form the address's <see cref="Uri.ToString"/> writes.</summary>
    [Fact]
    public async Task ReadArchitectureSaysTheHoldersNotLoadedWordsForAnEscapedAddress()
    {
        var address = new Uri("https://repo.example.net/diagrams/1.0.42 json.json");
        var expectedAddress = address.ToString();
        var expected = FileProblems.NotLoaded(expectedAddress, "CORS");

        var loader = Loader(new StubHandler(_ => throw new HttpRequestException("CORS")));

        var result = await loader.ReadArchitectureAsync(address, CancellationToken.None);

        Assert.Equal(ApplicationReadState.Failed, result.State);
        Assert.Null(result.Architecture);
        Assert.Equal([expected], result.Problems);
    }

    // ------------------------------------------------------------------------------------------------ helpers

    /// <summary>A <see cref="RuntimeLoader" /> of the dashboard's own site, the way every test in this file builds one.</summary>
    private static RuntimeLoader Loader(StubHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://dashboard.example.net/") }, TimeProvider.System);

    /// <summary>A <see cref="TopologyLoader" /> of the dashboard's own site, the way every test in this file builds one.</summary>
    private static TopologyLoader TopologyLoaderOf(StubHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://dashboard.example.net/") });
}
