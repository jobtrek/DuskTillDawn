using System.Collections.Generic;

namespace DuskTillDawn.Core;

public sealed record WarningData(string From, string Subject, string Body, Dictionary<string, string>? Variants = null);

// What the team tunes in playtests; one data file per Incident, named by the Incident class.
public sealed record IncidentData(
    string Id,
    string Alert,
    Room Room,
    int Points,
    double DurationSeconds,
    double? SlaDrainPerMinute = null,
    double? SlaRestoredOnSuccess = null,
    WarningData? Warning = null);
