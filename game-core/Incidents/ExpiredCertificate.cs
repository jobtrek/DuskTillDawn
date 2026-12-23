namespace DuskTillDawn.Core;

// The website's certificate ran out. Fixed by renewing it, then reloading the web server so it serves the new one.
public sealed class ExpiredCertificate : Incident
{
    private readonly Certificate _certificate;

    public ExpiredCertificate(Certificate certificate)
        : base(IncidentCatalog.Get(nameof(ExpiredCertificate)))
    {
        _certificate = certificate;
        certificate.Expire();
    }

    public override WarningText Warning => WarningFromData();

    protected override bool IsRightAction(PlayerAction action)
    {
        return action == PlayerAction.ReloadWebServer && !_certificate.IsExpired;
    }
}
