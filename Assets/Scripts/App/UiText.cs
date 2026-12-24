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

        public const string CardJack = "card.jack", CardQueen = "card.queen", CardKing = "card.king", CardAce = "card.ace",
            CardsLead = "cards.lead", CardsBeat = "cards.beat", CardsCannotBeat = "cards.cannot_beat", CardsITake = "cards.i_take", CardsSheTakes = "cards.she_takes",
            CardsMyTricks = "cards.my_tricks", CardsHerTricks = "cards.her_tricks";

        public const string RecordCopy = "record.copy", RecordCopyOfTorn = "record.copy_of_torn", RecordSignature = "record.signature", RecordNothing = "record.nothing",
            RecordPutAway = "record.put_away", NotebookEmpty = "notebook.empty";

        public static readonly string[] All =
        {
            Title, End, JournalToday, JournalNothing, JournalFull, JournalWords, JournalBack, JournalClose, JournalEarlier, JournalTorn, JournalTear, JournalLater,
            StartResume, StartNew, StartErase, StartFolder, StartQuit, StartBack, StartWhich, StartFull, StartGame, StartDeveloperGame, StartFinished, StartSaved,
            SaveBroken, SaveOlder, SaveNewer,
            CardJack, CardQueen, CardKing, CardAce, CardsLead, CardsBeat, CardsCannotBeat, CardsITake, CardsSheTakes, CardsMyTricks, CardsHerTricks,
            RecordCopy, RecordCopyOfTorn, RecordSignature, RecordNothing, RecordPutAway, NotebookEmpty
        };
    }
}
