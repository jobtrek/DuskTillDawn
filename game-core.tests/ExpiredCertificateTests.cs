namespace DuskTillDawn.Core.Tests;

public class ExpiredCertificateTests
{
    private static (SoloGame Game, PlayerProfile Player, Certificate Certificate, ExpiredCertificate Incident) StartIncident()
    {
        var player = new PlayerProfile("Bilal");
        var game = new SoloGame(player);
        var certificate = new Certificate();
        var incident = new ExpiredCertificate(certificate);
        game.Launch(incident);
        return (game, player, certificate, incident);
    }

    [Fact]
    public void The_certificate_is_valid_until_the_incident_starts()
    {
        var certificate = new Certificate();

        Assert.False(certificate.IsExpired);

        _ = new ExpiredCertificate(certificate);

        Assert.True(certificate.IsExpired);
    }

    [Fact]
    public void Reloading_before_renewing_fixes_nothing_and_makes_the_player_busy()
    {
        var (game, player, _, incident) = StartIncident();

        bool fixedIt = game.Repair(player, PlayerAction.ReloadWebServer);

        Assert.False(fixedIt);
        Assert.Equal(ChallengeState.Running, incident.State);
        Assert.True(player.IsBusy);
    }

    [Fact]
    public void Renewing_alone_fixes_nothing_and_does_not_make_the_player_busy()
    {
        var (game, player, certificate, incident) = StartIncident();

        bool renewed = game.RenewCertificate(player, certificate);

        Assert.True(renewed);
        Assert.False(certificate.IsExpired);
        Assert.Equal(ChallengeState.Running, incident.State);
        Assert.False(player.IsBusy);
    }

    [Fact]
    public void A_busy_player_cannot_renew_the_certificate()
    {
        var (game, player, certificate, _) = StartIncident();
        game.Repair(player, PlayerAction.ReloadWebServer);

        bool renewed = game.RenewCertificate(player, certificate);

        Assert.False(renewed);
        Assert.True(certificate.IsExpired);
    }

    [Fact]
    public void Renewing_then_reloading_fixes_it_and_pays_the_fast_bonus()
    {
        var (game, player, certificate, incident) = StartIncident();
        int pointsBefore = player.Points;

        game.RenewCertificate(player, certificate);
        bool fixedIt = game.Repair(player, PlayerAction.ReloadWebServer);

        Assert.True(fixedIt);
        Assert.Equal(ChallengeState.Succeeded, incident.State);
        Assert.Equal(pointsBefore + 150, player.Points);
    }
}
