namespace Game.App
{
    /// <summary>Ids of the interface texts that belong to no person, place, day or word. The text command keeps a row for each in ui.csv.</summary>
    public static class UiText
    {
        public const string Title = "game.title", End = "game.end";

        public const string JournalToday = "journal.today", JournalNothing = "journal.nothing", JournalFull = "journal.full", JournalWords = "journal.words",
            JournalBack = "journal.back", JournalClose = "journal.close", JournalEarlier = "journal.earlier", JournalTorn = "journal.torn",
            JournalTear = "journal.tear", JournalLater = "journal.later";

        public const string StartResume = "start.resume", StartNew = "start.new_game", StartErase = "start.erase", StartFolder = "start.folder", StartQuit = "start.quit",
            StartBack = "start.back", StartWhich = "start.which", StartFull = "start.full", StartGame = "start.game", StartDeveloperGame = "start.developer_game",
            StartFinished = "start.finished", StartSaved = "start.saved", SaveBroken = "save.broken", SaveOlder = "save.older", SaveNewer = "save.newer";

        public static readonly string[] All =
        {
            Title, End, JournalToday, JournalNothing, JournalFull, JournalWords, JournalBack, JournalClose, JournalEarlier, JournalTorn, JournalTear, JournalLater,
            StartResume, StartNew, StartErase, StartFolder, StartQuit, StartBack, StartWhich, StartFull, StartGame, StartDeveloperGame, StartFinished, StartSaved,
            SaveBroken, SaveOlder, SaveNewer
        };
    }
}
