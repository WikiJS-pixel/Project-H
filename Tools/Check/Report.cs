using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Check
{
    /// <summary>Prints problems and counts them. Long lists are shortened.</summary>
    internal static class Report
    {
        private const int Shown = 12;

        public static int Errors { get; private set; }
        public static int Warnings { get; private set; }

        /// <summary>Prints the problems and returns how many are errors.</summary>
        public static int Print(IEnumerable<Problem> problems)
        {
            var list = problems.ToList();
            foreach (var group in list.GroupBy(p => (p.IsError, p.Check)))
            {
                foreach (var p in group.Take(Shown)) Console.WriteLine((p.IsError ? "ERROR   " : "warning ") + p.Check + "  " + p.Text);
                if (group.Count() > Shown) Console.WriteLine("        " + group.Key.Check + "  ... and " + (group.Count() - Shown) + " more like this");
            }
            var errors = list.Count(p => p.IsError);
            Errors += errors;
            Warnings += list.Count - errors;
            return errors;
        }

        public static int Error(string check, string text) => Print(new[] { new Problem(check, true, text) });
        public static void Warning(string check, string text) => Print(new[] { new Problem(check, false, text) });
    }
}
