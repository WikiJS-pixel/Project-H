using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.App
{
    /// <summary>A file of the game: its name with the ending, and its text.</summary>
    public sealed record GameFile(string Name, string Text);

    /// <summary>
    /// Builds everything a session needs from the text of the files, or throws a ContentException that a person can read.
    /// Uses no Unity types, so the check tool can test it.
    /// </summary>
    public static class Startup
    {
        private const int ShownProblems = 12;

        public static (GameContent Content, TextTable Text) Load(string campaign, IReadOnlyList<GameFile> content, IReadOnlyList<GameFile> text)
        {
            string Read(string name) => content.FirstOrDefault(f => f.Name == name)?.Text
                ?? throw new ContentException(name + ": the game does not know this file. In the Unity menu choose Game > Set Up Project");

            var loaded = ContentLoader.Load(Read, campaign);

            // Something may belong to a day that only another campaign has.
            var campaigns = content.Select(f => f.Name).Where(n => n.StartsWith("campaign.")).Select(n => n.Split('.')[1]);
            var days = campaigns.SelectMany(c => c == campaign ? loaded.Days : ContentLoader.Load(Read, c).Days).Select(d => d.Id).Distinct().ToList();

            var errors = ContentCheck.Run(loaded, days).Where(p => p.IsError).Select(p => p.Text).ToList();
            if (errors.Count > ShownProblems) errors = errors.Take(ShownProblems).Append("... " + (errors.Count - ShownProblems) + " more").ToList();
            if (errors.Count > 0) throw new ContentException(string.Join("\n", errors));

            if (text.Count == 0) throw new ContentException("There are no text tables. In the Unity menu choose Game > Set Up Project");
            return (loaded, TextTable.Load(text.Select(f => (f.Name, f.Text))));
        }
    }
}
