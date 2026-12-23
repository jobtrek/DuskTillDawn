using System;

namespace DuskTillDawn.Core;

public enum MailKind
{
    Warning,
    News,
    Phishing,
    Order,
}

public sealed class Mail
{
    public required int Id { get; init; }
    public required MailKind Kind { get; init; }
    public required string From { get; init; }
    public required string Subject { get; init; }
    public required string Body { get; init; }

    // The Incident a Warning mail announces; News and Phishing mails have none.
    public int? IncidentId { get; init; }

    // The Order an Order mail confirms; the other kinds have none.
    public string? OrderId { get; init; }

    public required TimeOnly ArrivedAt { get; init; }
    public bool IsRead { get; internal set; }
    public bool IsReported { get; internal set; }
}

public sealed record WarningText(string From, string Subject, string Body);
