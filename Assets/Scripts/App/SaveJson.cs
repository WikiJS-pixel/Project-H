using System;
using Game.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace Game.App
{
    /// <summary>A save that cannot be loaded. The message can be shown to the player.</summary>
    public sealed class SaveException : Exception
    {
        public SaveException(string message, Exception inner = null) : base(message, inner) { }
    }

    /// <summary>
    /// Turns a SaveFile into JSON and back, with the settings from section 11 of the data model. No Unity types.
    /// Keep one and reuse it: it remembers how each type is saved, which makes it much faster after the first use.
    /// </summary>
    public sealed class SaveJson
    {
        private readonly JsonSerializerSettings _settings = Settings();

        public string Write(SaveFile save) => JsonConvert.SerializeObject(save, Formatting.Indented, _settings);

        public SaveFile Read(string json)
        {
            SaveFile save;
            try { save = JsonConvert.DeserializeObject<SaveFile>(json, _settings); }
            catch (JsonException e) { throw new SaveException("The save cannot be read. " + e.Message, e); }

            if (save?.State == null) throw new SaveException("The save is empty.");
            if (save.Version > SaveFile.CurrentVersion)
                throw new SaveException("This save was made by a newer version of the game. Update the game to continue it.");
            // When CurrentVersion goes up, the upgrade steps for older saves go here, one version at a time.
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
