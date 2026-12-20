using System;

namespace Game.Check
{
    internal static class Program
    {
        private static int Main()
        {
            // Proves that this tool can compile and play Ink without Unity.
            var story = new Ink.Compiler("Ink works.").Compile();
            Test.Is(story.Continue().Trim() == "Ink works.", "Ink compiles and plays without Unity");

            RulesTests.Run();
            RecordTests.Run();

            Console.WriteLine($"{Test.Passed} tests passed, {Test.Failed} failed.");
            return Test.Failed == 0 ? 0 : 1;
        }
    }
}
