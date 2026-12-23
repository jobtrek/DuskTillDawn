using DuskTillDawn.Core;
using Godot;

// The Parcels waiting at the Dock. E opens the Parcel view on the closest one, where the player inspects it and
// accepts it or sends it back.
public partial class ParcelSpot : InteractionSpot
{
    private const string UseText = "Press E to check the Parcel";

    private Delivery _delivery = null!;
    private ParcelView _view = null!;
    // Chosen when the view opens: walking past another Parcel must not swap the one being checked.
    private Order? _order;

    public override void _Ready()
    {
        base._Ready();
        _delivery = GetParent<Delivery>();
        _view = GetNode<ParcelView>("ParcelView");
        _view.OpenPressed += OnOpenPressed;
        _view.AcceptPressed += OnAcceptPressed;
        _view.SendBackPressed += OnSendBackPressed;
        _view.CloseRequested += () => _view.Hide();
    }

    public override void _Process(double delta)
    {
        if (_view.Visible && _order != null)
        {
            _view.ShowParcel(Reading(_order));
        }

        Order? nearest = PlayerInRange && !_view.Visible && PlayerBody != null
            ? _delivery.NearestParcel(PlayerBody.GlobalPosition)
            : null;
        Prompt.Visible = nearest != null;
        if (nearest == null)
        {
            return;
        }

        ShowUseOrBusy(UseText);
        if (UsePressed())
        {
            _order = nearest;
            _view.ShowParcel(Reading(nearest));
            _view.Show();
        }
    }

    protected override void OnPlayerExited()
    {
        _view.Hide();
    }

    private static ParcelReading Reading(Order order)
    {
        return new ParcelReading(order.Id, order.Part, order.IsOpened);
    }

    private void OnOpenPressed()
    {
        if (_order != null)
        {
            Main.Run.TryOpenParcel(_order);
        }
    }

    private void OnAcceptPressed()
    {
        if (_order != null && Main.Run.TryAcceptParcel(_order))
        {
            _view.Hide();
        }
    }

    private void OnSendBackPressed()
    {
        if (_order != null && Main.Run.TrySendBackParcel(_order))
        {
            _view.Hide();
        }
    }
}
