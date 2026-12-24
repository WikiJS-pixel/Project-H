using System;

namespace Game.Core
{
    /// <summary>Owns the state. The only object that replaces it.</summary>
    public sealed class Session
    {
        public GameContent Content { get; }
        public Rules Rules { get; }
        public GameState State { get; private set; }

        /// <summary>Raised after an accepted command, with the state before and after.</summary>
        public event Action<GameState, GameState> Changed;

        /// <summary>Raised for a rejected command. In development this stops the game.</summary>
        public event Action<string> Rejected;

        public Session(GameContent content, GameState state = null)
        {
            Content = content;
            Rules = new Rules(content);
            State = state ?? Rules.NewGame();
        }

        public bool Submit(GameCommand command)
        {
            var before = State;
            var result = Rules.Apply(before, command);
            if (!result.Ok) { Rejected?.Invoke(result.Error); return false; }
            State = result.State;
            Changed?.Invoke(before, State);
            return true;
        }
    }

    /// <summary>One slot. Everything needed to return to the player's last choice.</summary>
    public sealed record SaveFile
    {
        /// <summary>2: the journal without charges. Version 1 told another story and cannot be continued.</summary>
        public const int CurrentVersion = 2;

        public int Version { get; init; } = CurrentVersion;
        public string GameVersion { get; init; }
        public string Campaign { get; init; }
        public string SavedAtUtc { get; init; }

        /// <summary>If an activity is running, this is the state at its start.</summary>
        public GameState State { get; init; }

        /// <summary>Text IDs of the choices made since the running activity started.</summary>
        public System.Collections.Generic.IReadOnlyList<string> Choices { get; init; } = Array.Empty<string>();
    }
}
