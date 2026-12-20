using System;
using System.Collections.Generic;
using Game.Core;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace Game.App
{
    /// <summary>A content file that cannot be read. The message names the file.</summary>
    public sealed class ContentException : Exception
    {
        public ContentException(string message, Exception inner = null) : base(message, inner) { }
    }

    /// <summary>
    /// Turns the JSON files into GameContent. Uses no Unity types, so the check tool can use it too.
    /// It only reads. Whether the content makes sense is the job of ContentCheck.
    /// </summary>
    public static class ContentLoader
    {
        /// <param name="read">Returns the text of a file, for example "people.json".</param>
        /// <param name="campaign">"prototype" reads campaign.prototype.json.</param>
        public static GameContent Load(Func<string, string> read, string campaign)
        {
            var file = "campaign." + campaign + ".json";
            var days = Parse<CampaignFile>(read, file).Days;
            if (days == null || days.Count == 0) throw new ContentException(file + ": there are no days");

            return new GameContent(
                campaign,
                days,
                Map<PersonDef>(read, "people.json", x => x.Id),
                Map<FlagDef>(read, "flags.json", x => x.Id),
                Map<DecisionDef>(read, "decisions.json", x => x.Id),
                Map<ChargeDef>(read, "charges.json", x => x.Id),
                Map<ObservationDef>(read, "observations.json", x => x.Id),
                Map<ActivityDef>(read, "activities.json", x => x.Id),
                Map<PlaceDef>(read, "places.json", x => x.Id),
                Map<TermDef>(read, "terms.json", x => x.Id));
        }

        private sealed record CampaignFile(string Id, IReadOnlyList<DayDef> Days);

        private static Dictionary<string, T> Map<T>(Func<string, string> read, string file, Func<T, string> idOf)
        {
            var map = new Dictionary<string, T>();
            foreach (var item in Parse<List<T>>(read, file))
            {
                var id = idOf(item);
                if (string.IsNullOrEmpty(id)) throw new ContentException(file + ": an entry has no id");
                if (map.ContainsKey(id)) throw new ContentException(file + ": '" + id + "' is there twice");
                map.Add(id, item);
            }
            return map;
        }

        private static T Parse<T>(Func<string, string> read, string file) where T : class
        {
            try
            {
                return JsonConvert.DeserializeObject<T>(read(file), Settings())
                    ?? throw new ContentException(file + ": the file is empty");
            }
            catch (JsonException e)
            {
                throw new ContentException(file + ": " + e.Message, e);
            }
        }

        private static JsonSerializerSettings Settings() => new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            Converters = { new StringEnumConverter { AllowIntegerValues = false } },
            ObjectCreationHandling = ObjectCreationHandling.Replace,

            // A misspelled field name is an error, not something to ignore.
            MissingMemberHandling = MissingMemberHandling.Error
        };
    }
}
