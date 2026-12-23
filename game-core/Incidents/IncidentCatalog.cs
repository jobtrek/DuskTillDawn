using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DuskTillDawn.Core;

public static class IncidentCatalog
{
    private static readonly Dictionary<string, IncidentData> Entries = [];

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public static void Load(string json)
    {
        IncidentData data = JsonSerializer.Deserialize<IncidentData>(json, Options)
            ?? throw new ArgumentException("The Incident data file is empty or invalid.", nameof(json));
        lock (Entries)
        {
            Entries[data.Id] = data;
        }
    }

    public static IncidentData Get(string id)
    {
        lock (Entries)
        {
            return Entries.TryGetValue(id, out IncidentData? data)
                ? data
                : throw new InvalidOperationException($"No Incident data loaded for {id}. Load data/incidents/*.json first.");
        }
    }
}
