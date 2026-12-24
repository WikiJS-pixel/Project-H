using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Check
{
    internal static class Program
    {
        private const string Usage = @"Commands:
  check [--release]                              tests, content, scripts, playthroughs and text
  play [campaign] [--lang ru|en] [--save NAME] play as text. The save goes to Saves/NAME.json
  text                                           add missing ids, update the text tables
  text list                                      list texts that are missing or not approved
  text approve ID...                             approve texts written in both languages";

        private static int Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            var command = args.Length == 0 ? "check" : args[0];
            var rest = args.Skip(1).ToArray();
            switch (command)
            {
                case "check": return Check(rest.Contains("--release"));
                case "play": return Load(true, (campaigns, story, scan) => TextPlay.Run(rest, campaigns, story));
                case "text": return Load(false, (campaigns, story, scan) => TextTool.Run(rest, campaigns, scan));
                default:
                    Console.WriteLine(Usage);
                    return 2;
            }
        }

        private static int Check(bool release)
        {
            RulesTests.Run();
            RecordTests.Run();
            ContentTests.Run();
            InkScanTests.Run();
            PlayerTests.Run();
            TextTests.Run();
            ShellTests.Run();
            WalkTests.Run();
            HandTests.Run();
            Console.WriteLine($"{Test.Passed} tests passed, {Test.Failed} failed.");

            // Each part needs the one before it.
            var reached = new HashSet<string>();
            var errors = ContentFiles.Check(out var campaigns);
            if (errors > 0) return Finish(release);
            errors = InkFiles.Check(campaigns, out var story, out var scan);
            if (scan != null) ContentFiles.CheckWalks(scan);
            if (story != null && errors == 0)
            {
                if (SceneWalk.Run(campaigns, story, reached) == 0 && Playthroughs.Run(campaigns, story, reached) == 0)
                    foreach (var t in scan.Texts.Where(t => !reached.Contains(t.Id)))
                        Report.Warning("C14", t.File + ": '" + t.Id + "' was never reached");
            }
            if (story != null && errors == 0) ShellTests.RunOnTheGame(campaigns, story);
            if (scan != null) TextFiles.Check(campaigns, scan, release);
            return Finish(release);
        }

        private static int Finish(bool release)
        {
            var ok = Test.Failed == 0 && Report.Errors == 0;
            Console.WriteLine(!ok ? $"{Report.Errors + Test.Failed} errors to fix." : Report.Warnings > 0 ? $"No errors. {Report.Warnings} warnings." : "Everything is fine.");
            if (release && ok) Console.WriteLine("Ready for release.");
            return ok ? 0 : 1;
        }

        /// <summary>Loads content and scripts for play and text. Stops if they have mistakes.</summary>
        private static int Load(bool compile, Func<IReadOnlyList<Game.Core.GameContent>, string, InkScan, int> run)
        {
            if (ContentFiles.Check(out var campaigns, quiet: true) > 0) return Stop();
            if (compile)
            {
                if (InkFiles.Check(campaigns, out var story, out var scan, quiet: true) > 0) return Stop();
                return run(campaigns, story, scan);
            }

            // The text command may run while lines are missing ids, because adding them is its job.
            var inkScan = InkFiles.Scan(campaigns, InkFiles.Included(InkFiles.Root));
            if (Report.Print(inkScan.Problems.Where(p => !p.Text.Contains("has no #id:"))) > 0) return Stop();
            return run(campaigns, null, inkScan);
        }

        private static int Stop()
        {
            Console.WriteLine("Fix these first. Run check to see everything.");
            return 1;
        }
    }
}
