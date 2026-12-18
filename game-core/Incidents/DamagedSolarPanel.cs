using System;
using System.Collections.Generic;
using System.Linq;

namespace DuskTillDawn.Core;

// The strike sets the panel on fire and knocks 2–4 pieces out of its glass. The fire must be out before the
// player can put the pieces back, and the panel is only fixed once every piece is in its hole.
public sealed class DamagedSolarPanel : Incident
{
    public const int MinPieces = 2;
    public const int MaxPieces = 4;

    private readonly List<PanelPiece> _pieces = [];

    public DamagedSolarPanel(SolarPanel? target = null, Random? random = null)
        : base("A solar panel is damaged", Room.Roof, points: 100, durationSeconds: 30)
    {
        Target = target;
        random ??= new Random();

        int count = random.Next(MinPieces, MaxPieces + 1);
        int[] shapes = [.. Enumerable.Range(0, PanelPiece.ShapeCount).OrderBy(_ => random.Next())];
        IReadOnlyList<(double X, double Y)> spots = PatchGrid.Spots(random, count);
        for (int i = 0; i < count; i++)
        {
            _pieces.Add(new PanelPiece(shapes[i], spots[i].X, spots[i].Y));
        }
    }

    public SolarPanel? Target { get; }
    public bool IsBurning { get; private set; } = true;
    public IReadOnlyList<PanelPiece> Pieces => _pieces;
    public bool AllPiecesPlaced => _pieces.All(piece => piece.IsPlaced);

    public override WarningText Warning => new("Facility", $"The {Target?.Name ?? "solar panel"} is damaged", $"{Target?.Name ?? "A solar panel"} stopped producing power. Smoke was seen on the roof.");

    public bool PutOut()
    {
        if (State != IncidentState.Running || !IsBurning)
        {
            return false;
        }

        IsBurning = false;
        return true;
    }

    // Each hole is named by the piece that fits it, so a drop is right only when both are the same piece.
    public bool Place(PanelPiece piece, PanelPiece hole)
    {
        if (State != IncidentState.Running || IsBurning || piece != hole || piece.IsPlaced || !_pieces.Contains(piece))
        {
            return false;
        }

        piece.IsPlaced = true;
        return true;
    }

    protected override bool IsRightAction(PlayerAction action)
    {
        return action == PlayerAction.RepairPanel && !IsBurning && AllPiecesPlaced;
    }
}
