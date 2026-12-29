using AsuMech.Core.SimObjects;

namespace AsuMech.Core.Game.Party;

// Hides the bots' models on this client. Only the model goes: they still move, soak and die.
public sealed class BotModels
{
    private bool hidden;

    // Every frame while on: the client shows a model again when it reloads it.
    public void Tick(SimParty party, bool hide)
    {
        if (!hide && !hidden) return;
        hidden = hide;
        foreach (var (_, member) in party.FilledSlots())
            if (member is SimPartyNpc { Proxy: { HasDrawObject: true } drawn } && drawn.IsDrawObjectVisible == hide)
                drawn.IsDrawObjectVisible = !hide;
    }
}
