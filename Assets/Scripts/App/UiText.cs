namespace Game.App
{
    /// <summary>Ids of the interface texts that belong to no person, place, day or word. The text command keeps a row for each in ui.csv.</summary>
    public static class UiText
    {
        public const string Title = "game.title", End = "game.end";

        public static readonly string[] All = { Title, End };
    }
}
