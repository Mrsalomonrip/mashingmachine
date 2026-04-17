using Xunit;
using BreweryGame.Core;

namespace BreweryGame.Tests.Core;

public class DialogManagerTests
{
    private const string BarmanJson = """
        {
          "npc_id": "barman",
          "nodes": {
            "start": {
              "text": "Co mogę podać?",
              "responses": [
                { "text": "Mam porter", "next": "pozytywna" },
                { "text": "Nic", "next": "negatywna" }
              ]
            },
            "pozytywna": { "text": "Świetnie!", "ending": "positive" },
            "negatywna": { "text": "Ok.", "ending": "negative" }
          }
        }
        """;

    [Fact]
    public void StartDialog_LoadsStartNode()
    {
        var dm = new DialogManager();
        dm.LoadFromJson(BarmanJson);
        dm.StartDialog("barman");

        Assert.True(dm.IsActive);
        Assert.Equal("Co mogę podać?", dm.CurrentNode!.Text);
    }

    [Fact]
    public void SelectResponse_MovesToNextNode()
    {
        var dm = new DialogManager();
        dm.LoadFromJson(BarmanJson);
        dm.StartDialog("barman");
        dm.SelectResponse(0); // "Mam porter" → "pozytywna" (ending)

        // After ending node, IsActive becomes false
        Assert.False(dm.IsActive);
    }

    [Fact]
    public void SelectResponse_ReachEnding_IsActiveIsFalse()
    {
        var dm = new DialogManager();
        dm.LoadFromJson(BarmanJson);
        dm.StartDialog("barman");
        dm.SelectResponse(1); // → "negatywna" (ending)

        Assert.False(dm.IsActive);
    }

    [Fact]
    public void SelectResponse_ReachPositiveEnding_FiresCorrectEvent()
    {
        var dm = new DialogManager();
        dm.LoadFromJson(BarmanJson);
        dm.StartDialog("barman");

        string? firedEnding = null;
        dm.OnDialogEnded += e => firedEnding = e;

        dm.SelectResponse(0); // → positive ending

        Assert.Equal("positive", firedEnding);
    }
}
