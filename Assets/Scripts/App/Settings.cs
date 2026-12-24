using System;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Game.App
{
    /// <summary>What the player has set for the whole game, not for one playthrough. Kept apart from the saves.</summary>
    public sealed record Settings
    {
        /// <summary>Russian until the translation is finished.</summary>
        public GameLanguage Language { get; init; } = GameLanguage.Ru;

        /// <summary>Confirm big choices with two presses instead of holding.</summary>
        public bool PressTwice { get; init; }
    }

    /// <summary>Reads and writes settings.json. Uses no Unity types.</summary>
    public sealed class SettingsFile
    {
        private readonly string _path;
        private readonly JsonConverter _names = new StringEnumConverter { AllowIntegerValues = false };

        public SettingsFile(string path) { _path = path; }

        /// <summary>A missing or damaged file gives the usual settings. It is not worth stopping the game for.</summary>
        public Settings Read()
        {
            try { return File.Exists(_path) ? JsonConvert.DeserializeObject<Settings>(File.ReadAllText(_path), _names) ?? new Settings() : new Settings(); }
            catch (Exception e) when (e is JsonException || e is IOException || e is UnauthorizedAccessException) { return new Settings(); }
        }

        public void Write(Settings settings)
        {
            var folder = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(folder)) Directory.CreateDirectory(folder);
            File.WriteAllText(_path, JsonConvert.SerializeObject(settings, Formatting.Indented, _names));
        }
    }
}
