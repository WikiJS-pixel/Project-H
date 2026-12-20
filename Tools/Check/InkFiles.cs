using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Game.Core;

namespace Game.Check
{
    /// <summary>Compiles and checks the real scripts in Assets/Data/Story.</summary>
    internal static class InkFiles
    {
        public static string Root => Path.Combine(ContentFiles.FindProject(), "Assets", "Data", "Story");

        /// <summary>Returns the number of errors. Json is null if the scripts do not compile. Scan is null if they cannot be read.</summary>
        public static int Check(IReadOnlyList<GameContent> campaigns, out string json, out InkScan scan, bool quiet = false)
        {
            json = null;
            scan = null;
            var problems = new List<Problem>();
            List<string> files;
            try
            {
                files = Included(Root);
                json = Compile(File.ReadAllText(Path.Combine(Root, "Main.ink")), new Folder(Root), problems);
            }
            catch (IOException e)
            {
                return Report.Error("C2", e.Message);
            }

            scan = Scan(campaigns, files);
            problems.AddRange(scan.Problems);
            var errors = Report.Print(problems);
            if (!quiet)
                Console.WriteLine($"Ink: {files.Count} files, {scan.Texts.Count} lines and choices. "
                    + $"{errors} errors, {problems.Count - errors} warnings.");
            return errors;
        }

        /// <summary>Reads the story files again. Contract.ink holds the functions themselves, not story text.</summary>
        public static InkScan Scan(IReadOnlyList<GameContent> campaigns, IEnumerable<string> files) =>
            InkScan.Scan(campaigns, files.Where(f => f != "Contract.ink").Select(f => (f, File.ReadAllText(Path.Combine(Root, f)))).ToList());

        public static string Compile(string source, Ink.IFileHandler handler, List<Problem> problems)
        {
            var compiler = new Ink.Compiler(source, new Ink.Compiler.Options
            {
                fileHandler = handler,
                // Ink's warnings are real mistakes too, such as a scene that ends without -> END. A TODO is only a note.
                errorHandler = (message, type) => problems.Add(new Problem("C2", type != Ink.ErrorType.Author, message))
            });
            var story = compiler.Compile();
            return story == null || problems.Any(p => p.IsError) ? null : story.ToJson();
        }

        /// <summary>Main.ink and every file it includes, in order. Other files are not part of the game.</summary>
        public static List<string> Included(string root) => Included(root, "Main.ink", new List<string>());

        private static List<string> Included(string root, string file, List<string> found)
        {
            if (found.Contains(file)) return found;
            found.Add(file);
            foreach (Match m in Regex.Matches(File.ReadAllText(Path.Combine(root, file)), @"^\s*INCLUDE\s+(.+?)\s*$", RegexOptions.Multiline))
                Included(root, m.Groups[1].Value, found);
            return found;
        }

        private sealed class Folder : Ink.IFileHandler
        {
            private readonly string _root;
            public Folder(string root) { _root = root; }
            public string ResolveInkFilename(string name) => Path.Combine(_root, name);
            public string LoadInkFileContents(string path) => File.ReadAllText(path);
        }
    }
}
