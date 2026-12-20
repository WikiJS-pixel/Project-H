using System;

namespace Game.Check
{
    internal static class Program
    {
        private static int Main()
        {
            // Proves that this tool can compile and play Ink without Unity.
            var story = new Ink.Compiler("The check tool works.").Compile();
            Console.WriteLine(story.Continue().Trim());
            return 0;
        }
    }
}
