using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Game.Core;

namespace Game.App
{
    /// <summary>One playthrough on the disk. Without a save and without a problem it is free.</summary>
    public sealed record SaveSlot(int Number, SaveFile Save, SaveProblem? Problem)
    {
        public bool IsFree => Save == null && Problem == null;
        public bool CanGoOn => Save != null && !Save.State.Over;
    }

    /// <summary>
    /// Keeps the playthroughs in files, one each. Writing goes on in the background, so the game never waits for the disk.
    /// If saves come faster than the disk takes them, only the newest is written. Uses no Unity types.
    /// </summary>
    public sealed class SaveStore
    {
        /// <summary>Playthroughs 1 to 3 belong to the player.</summary>
        public const int Slots = 3;

        /// <summary>Jumps of the developer panel are kept apart, so that they never overwrite somebody's game.</summary>
        public const int Developer = 0;

        private const int Tries = 4, WaitBetween = 150;

        private readonly SaveJson _json = new SaveJson();
        private readonly GameContent _content;
        private readonly object _lock = new object(), _disk = new object();
        private readonly Dictionary<int, SaveFile> _latest = new Dictionary<int, SaveFile>();   // written, or about to be, since the game began
        private readonly HashSet<int> _waiting = new HashSet<int>();
        private Task _work = Task.CompletedTask;
        private volatile string _failure;

        public string Folder { get; }

        /// <summary>Why the last save did not reach the disk, or null. The player must be told: he would lose his game.</summary>
        public string Failure => _failure;

        public SaveStore(string folder, GameContent content)
        {
            Folder = folder;
            _content = content;
        }

        /// <summary>Returns at once.</summary>
        public void Write(int slot, SaveFile save)
        {
            lock (_lock)
            {
                _latest[slot] = save;
                _waiting.Add(slot);
                if (_work.IsCompleted) _work = Task.Run(Work);
            }
        }

        /// <summary>Waits until everything is on the disk. Call it when the game is closed.</summary>
        public void Finish()
        {
            Task work;
            lock (_lock) work = _work;
            work.Wait();
        }

        public SaveSlot Read(int slot)
        {
            lock (_lock)
                if (_latest.TryGetValue(slot, out var known)) return new SaveSlot(slot, known, null);

            SaveProblem? problem = null;
            foreach (var copy in SafeFile.Copies(PathOf(slot)))
                try
                {
                    var save = _json.Read(File.ReadAllText(copy));
                    return Fits(save, _content) ? new SaveSlot(slot, save, null) : new SaveSlot(slot, null, SaveProblem.Older);
                }
                catch (SaveException e) when (e.Problem == SaveProblem.Broken) { problem = SaveProblem.Broken; }   // perhaps another copy is whole
                catch (SaveException e) { return new SaveSlot(slot, null, e.Problem); }
                catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { problem = SaveProblem.Broken; }
            return new SaveSlot(slot, null, problem);
        }

        /// <summary>Erases a playthrough for good.</summary>
        public void Erase(int slot)
        {
            lock (_lock)
            {
                _waiting.Remove(slot);
                _latest.Remove(slot);
            }
            lock (_disk) SafeFile.Delete(PathOf(slot));
        }

        /// <summary>
        /// Whether everything the save names still exists. The story may have changed since it was made.
        /// A name that is no longer known is never dropped in silence: such a save cannot be continued.
        /// </summary>
        public static bool Fits(SaveFile save, GameContent c)
        {
            var s = save.State;
            var day = c.Days.FirstOrDefault(d => d.Id == s.Day);
            return save.Campaign == c.Campaign && day != null && s.Phase >= 0 && s.Phase < day.Phases.Count
                && (s.Place == null || c.Places.ContainsKey(s.Place))   // before the first scene he is nowhere
                && (s.Running == null || c.Activities.ContainsKey(s.Running))
                && s.Done.All(c.Activities.ContainsKey) && s.Flags.All(c.Flags.ContainsKey) && s.Observed.All(c.Observations.ContainsKey)
                && s.Decisions.All(d => c.Decisions.TryGetValue(d.Key, out var known) && known.Options.Contains(d.Value))
                && s.Pages.All(p => c.Days.Any(d => d.Id == p.Day) && p.Entries.All(e => c.Observations.ContainsKey(e.Observation)));
        }

        public string PathOf(int slot) => Path.Combine(Folder, slot == Developer ? "developer.json" : "game" + slot + ".json");

        // ---- In the background ----

        private void Work()
        {
            while (true)
            {
                int slot;
                lock (_lock)
                {
                    if (_waiting.Count == 0) { _work = Task.CompletedTask; return; }
                    slot = _waiting.First();
                }
                lock (_disk)
                {
                    SaveFile save;
                    lock (_lock)
                    {
                        // It may have been erased meanwhile.
                        if (!_waiting.Remove(slot)) continue;
                        save = _latest[slot];
                    }
                    _failure = Try(slot, save);
                }
            }
        }

        /// <summary>Another program, such as a virus scanner, may hold the file for a moment.</summary>
        private string Try(int slot, SaveFile save)
        {
            for (var i = 1; ; i++)
                try
                {
                    SafeFile.Write(PathOf(slot), _json.Write(save));
                    return null;
                }
                catch (Exception e)
                {
                    if (i == Tries) return e.Message;
                    Thread.Sleep(WaitBetween);
                }
        }
    }
}
