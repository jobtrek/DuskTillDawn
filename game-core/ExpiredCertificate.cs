namespace DuskTillDawn.Core;

// The website's certificate ran out. Fixed by renewing it, then reloading the web server so it serves the new one.
public sealed class ExpiredCertificate : Challenge
{
    private readonly Certificate _certificate;

    public ExpiredCertificate(Certificate certificate)
        : base("Visitors see a security warning", Room.Control, points: 100, durationSeconds: 75)
    {
        _certificate = certificate;
        certificate.Expire();
    }

    public override WarningText Warning => new("IT Support", "Security warning on our website",
        "Several visitors report a security warning when they open our website.");

    public override double SlaDrainPerMinute => 0.4;

    protected override bool IsRightAction(PlayerAction action)
    {
        return action == PlayerAction.ReloadWebServer && !_certificate.IsExpired;
    }
}
