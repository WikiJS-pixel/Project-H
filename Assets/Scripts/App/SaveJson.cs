using System;
using Game.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace Game.App
{
    public enum SaveProblem { Broken, Older, Newer }

    /// <summary>A save that cannot be loaded. Problem decides what the player is told. The message is for the log.</summary>
    public sealed class SaveException : Exception
    {
        public SaveProblem Problem { get; }
        public SaveException(SaveProblem problem, string message, Exception inner = null) : base(message, inner) { Problem = problem; }
    }

    /// <summary>
    /// Turns a SaveFile into JSON and back, with the settings from section 11 of the data model. No Unity types.
    /// Keep one and reuse it: it remembers how each type is saved, which makes it much faster after the first use.
    /// </summary>
    public sealed class SaveJson
    {
        /// <summary>Older saves are refused. No upgrade can turn the first story into this one.</summary>
        private const int FirstReadable = 2;

        private readonly JsonSerializerSettings _settings = Settings();

        private sealed record VersionOnly(int? Version);

        public string Write(SaveFile save) => JsonConvert.SerializeObject(save, Formatting.Indented, _settings);

        public SaveFile Read(string json)
        {
            SaveFile save;
            try
            {
                // The version comes first: a save of another version may hold things this one cannot read.
                var version = JsonConvert.DeserializeObject<VersionOnly>(json, _settings)?.Version;
                if (version > SaveFile.CurrentVersion) throw new SaveException(SaveProblem.Newer, "This save was made by a newer version of the game.");
                if (version < FirstReadable) throw new SaveException(SaveProblem.Older, "This save was made by an older version of the game, with another story.");
                save = JsonConvert.DeserializeObject<SaveFile>(json, _settings);
            }
            catch (JsonException e) { throw new SaveException(SaveProblem.Broken, "The save cannot be read. " + e.Message, e); }

            if (save?.State == null) throw new SaveException(SaveProblem.Broken, "The save is empty.");
            // When CurrentVersion goes up again, the upgrade steps go here, one version at a time.
            return save;
        }

        /// <summary>Two states are the same if they save the same.</summary>
        public bool Same(GameState a, GameState b) => Write(new SaveFile { State = a }) == Write(new SaveFile { State = b });

        private static JsonSerializerSettings Settings() => new JsonSerializerSettings
        {
            ContractResolver = new DefaultContractResolver { NamingStrategy = new CamelCaseNamingStrategy { ProcessDictionaryKeys = false } },
            Converters = { new StringEnumConverter { AllowIntegerValues = false } },
            ObjectCreationHandling = ObjectCreationHandling.Replace
        };
    }
}
