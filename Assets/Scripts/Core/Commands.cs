namespace Game.Core
{
    /// <summary>The only way to change the state.</summary>
    public abstract record GameCommand;

    // Sent by screens
    public sealed record Enter(string Place) : GameCommand;
    public sealed record StartActivity(string Activity) : GameCommand;
    public sealed record FinishActivity : GameCommand;
    public sealed record WriteEntry(string Observation, Framing Framing) : GameCommand;
    public sealed record TearPage(string Day) : GameCommand;
    public sealed record Advance : GameCommand;

    // Sent by Ink
    public sealed record SetFlag(string Flag) : GameCommand;
    public sealed record AddTrust(TrustGroup Group, int Delta) : GameCommand;
    public sealed record Observe(string Observation) : GameCommand;
    public sealed record Decide(string Decision, string Option) : GameCommand;

    /// <summary>Error is null when the command was accepted. Otherwise State is the unchanged input.</summary>
    public sealed record Result(GameState State, string Error)
    {
        public bool Ok => Error == null;
    }
}
