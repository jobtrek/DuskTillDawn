namespace DuskTillDawn.Core;

// The website's TLS certificate. Renewing only replaces the file: the web server
// keeps serving the old one until it reloads.
public sealed class Certificate
{
    private const int DaysAtNightStart = 30;
    private const int DaysAfterRenewal = 90;

    public int ExpiresInDays { get; private set; } = DaysAtNightStart;
    public bool IsExpired => ExpiresInDays <= 0;

    public void Expire()
    {
        ExpiresInDays = 0;
    }

    public void Renew()
    {
        ExpiresInDays = DaysAfterRenewal;
    }
}
