using System.Text.Json;

namespace Dashboard.Tests;

/// <summary>
/// The words the work-items file uses for <see cref="WorkCost" />, named once as consts on the record and read
/// through them by <c>WorkCost.Read</c>: these pin the words themselves and that an object written with them reads
/// back into the cost it was written from.
/// </summary>
public class WorkCostFileWordsTests
{
    /// <summary>The work-items file names the agents' total spend <c>totalUsd</c>.</summary>
    [Fact]
    public void TheTotalUsdWordIsTotalUsd() => Assert.Equal("totalUsd", WorkCost.TotalUsdWord);

    /// <summary>The work-items file names the note on the spend <c>note</c>.</summary>
    [Fact]
    public void TheNoteWordIsNote() => Assert.Equal("note", WorkCost.NoteWord);

    /// <summary>An object written with the two named words reads back into the cost it was written from.</summary>
    [Fact]
    public void AnObjectBuiltFromTheFileWordsReadsBackIntoTheCost()
    {
        var section = JsonSerializer.SerializeToElement(new Dictionary<string, object>
        {
            [WorkCost.TotalUsdWord] = 12.5,
            [WorkCost.NoteWord] = "from the Cursor usage export",
        });

        Assert.Equal(new WorkCost(12.5, "from the Cursor usage export"), WorkCost.Read(section));
    }

    /// <summary>An object with neither named word reads as no cost at all.</summary>
    [Fact]
    public void AnObjectWithoutTheFileWordsReadsAsNoCost()
    {
        var section = JsonSerializer.SerializeToElement(new Dictionary<string, object> { ["other"] = 1 });

        Assert.Null(WorkCost.Read(section));
    }
}
