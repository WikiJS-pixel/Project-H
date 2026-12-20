using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.App;
using Game.Core;

namespace Game.Check
{
    /// <summary>Loads and checks the real content in Assets/Data/Content.</summary>
    internal static class ContentFiles
    {
        /// <summary>Returns the number of errors, and every campaign that could be read.</summary>
        public static int Check(out IReadOnlyList<GameContent> loaded, bool quiet = false)
        {
            loaded = new List<GameContent>();
            var folder = Path.Combine(FindProject(), "Assets", "Data", "Content");
            Func<string, string> read = file =>
            {
                var path = Path.Combine(folder, file);
                return File.Exists(path) ? File.ReadAllText(path) : throw new ContentException(file + ": the file does not exist");
            };

            try
            {
                var campaigns = Directory.GetFiles(folder, "campaign.*.json").OrderBy(f => f, StringComparer.Ordinal)
                    .Select(f => ContentLoader.Load(read, Path.GetFileName(f).Split('.')[1])).ToList();
                if (campaigns.Count == 0) throw new ContentException("There is no campaign file in " + folder);
                var days = campaigns.SelectMany(c => c.Days).Select(d => d.Id).Distinct().ToList();

                var errors = 0;
                foreach (var c in campaigns)
                {
                    var problems = ContentCheck.Run(c, days);
                    errors += Report.Print(problems);
                    if (!quiet)
                        Console.WriteLine($"Campaign '{c.Campaign}': {c.Days.Count} days, {c.Places.Count} places, {c.People.Count} people, "
                            + $"{c.Activities.Count} activities, {c.Observations.Count} observations. "
                            + $"{problems.Count(p => p.IsError)} errors, {problems.Count(p => !p.IsError)} warnings.");
                }
                loaded = campaigns;
                return errors;
            }
            catch (ContentException e)
            {
                return Report.Error("C1", e.Message);
            }
        }

        /// <summary>Walks up from the current folder until it finds the Unity project.</summary>
        public static string FindProject()
        {
            for (var dir = new DirectoryInfo(Directory.GetCurrentDirectory()); dir != null; dir = dir.Parent)
                if (Directory.Exists(Path.Combine(dir.FullName, "Assets", "Data"))) return dir.FullName;
            throw new DirectoryNotFoundException("Run this from inside the Unity project folder.");
        }
    }
}
