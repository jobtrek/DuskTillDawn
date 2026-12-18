namespace DuskTillDawn.Core.Tests;

public class ServerRoomTests
{
    private const double Midnight = 0;
    private const int MaxSeconds = 10_000;

    private readonly Game _game = new(new PlayerProfile("Bilal"));
    private readonly ServerRoom _room = new();

    [Fact]
    public void Every_server_is_down_after_the_ups_runs_out()
    {
        TickUntil(ServerStatus.Crashed);

        Assert.All(_room.Rack.All, server => Assert.Equal(ServerHealth.Down, server.Status));
    }

    [Fact]
    public void Every_server_is_down_after_a_graceful_shutdown()
    {
        TickUntil(ServerStatus.OnUps);

        Assert.True(_room.TryGracefulShutdown());

        Assert.All(_room.Rack.All, server => Assert.Equal(ServerHealth.Down, server.Status));
    }

    [Fact]
    public void Servers_still_serve_while_on_the_ups()
    {
        TickUntil(ServerStatus.OnUps);

        Assert.All(_room.Rack.All, server => Assert.NotEqual(ServerHealth.Down, server.Status));
    }

    // At midnight the solar panels give nothing, so the battery only drains.
    private void TickUntil(ServerStatus status)
    {
        for (int second = 0; second < MaxSeconds && _room.Status != status; second++)
        {
            _room.Tick(1, Midnight, _game);
        }

        Assert.Equal(status, _room.Status);
    }
}
