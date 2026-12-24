using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.App;
using Game.Core;
using Newtonsoft.Json;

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
                var spots = ReadSpots();
                if (spots == null && !quiet) Report.Warning("C20", "There is no spots.json, so the places in Unity were not checked. In the Unity menu choose Game > Set Up Project");
                foreach (var c in campaigns)
                {
                    var problems = ContentCheck.Run(c, days);
                    if (spots != null) problems = problems.Concat(ContentCheck.Spots(c, spots)).ToList();
                    errors += Report.Print(problems);
                    if (!quiet)
                        Console.WriteLine($"Campaign '{c.Campaign}': {c.Days.Count} days, {c.Places.Count} places, {c.People.Count} people, "
                            + $"{c.Activities.Count} activities, {c.Observations.Count} observations. "
                            + $"{problems.Count(p => p.IsError)} errors, {problems.Count(p => !p.IsError)} warnings.");
                }
                loaded = campaigns;
                return errors;
            }
            catch (JsonException e)
            {
                return Report.Error("C20", "spots.json cannot be read: " + e.Message);
            }
            catch (ContentException e)
            {
                return Report.Error("C1", e.Message);
            }
        }

        /// <summary>The spots of every place scene, or null before Unity has written them.</summary>
        private static Dictionary<string, IReadOnlyList<string>> ReadSpots()
        {
            var file = Path.Combine(FindProject(), "Assets", "Data", "Content", "spots.json");
            return File.Exists(file) ? JsonConvert.DeserializeObject<Dictionary<string, IReadOnlyList<string>>>(File.ReadAllText(file)) : null;
        }

        /// <summary>C20 for the scripts: #go: must lead to a spot that the scene has.</summary>
        public static int CheckWalks(InkScan scan)
        {
            var spots = ReadSpots();
            if (spots == null) return 0;
            return Report.Print(scan.Walks.Where(w => !spots.TryGetValue(w.Place, out var known) || !known.Contains(w.Spot)).Distinct()
                .Select(w => new Problem("C20", true, w.Activity + ": #go: leads to '" + w.Spot + "', but the scene of '" + w.Place + "' has no such spot")));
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
