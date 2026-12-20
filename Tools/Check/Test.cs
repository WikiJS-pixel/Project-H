using System;

namespace Game.Check
{
    /// <summary>The smallest possible test helper. It prints only what failed.</summary>
    internal static class Test
    {
        public static int Passed { get; private set; }
        public static int Failed { get; private set; }

        public static void Is(bool ok, string what)
        {
            if (ok) { Passed++; return; }
            Failed++;
            Console.WriteLine("FAILED: " + what);
        }
    }
}
