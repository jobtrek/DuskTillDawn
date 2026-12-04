using System;
using System.Collections.Generic;
using System.Linq;

namespace DuskTillDawn.Core;

// The strike sets the panel on fire and knocks 2–4 pieces out of its glass. The fire must be out before the
// player can put the pieces back, and the panel is only fixed once every piece is in its hole.
public sealed class DamagedSolarPanel : Challenge
{
    public const int MinPieces = 2;
    public const int MaxPieces = 4;

    // Holes sit on a 3×2 grid of the glass so two pieces never overlap.
    private const int HoleColumns = 3;
    private const int HoleRows = 2;

    private readonly List<PanelPiece> _pieces = [];

    public DamagedSolarPanel(SolarPanel? target = null, Random? random = null)
        : base("A solar panel is damaged", Room.Roof, points: 100, durationSeconds: 30)
    {
        Target = target;
        random ??= new Random();

        int count = random.Next(MinPieces, MaxPieces + 1);
        int[] shapes = [.. Enumerable.Range(0, PanelPiece.ShapeCount).OrderBy(_ => random.Next())];
        int[] cells = [.. Enumerable.Range(0, HoleColumns * HoleRows).OrderBy(_ => random.Next())];
        for (int i = 0; i < count; i++)
        {
            double x = (cells[i] % HoleColumns + 0.5) / HoleColumns;
            double y = (cells[i] / HoleColumns + 0.5) / HoleRows;
            _pieces.Add(new PanelPiece(shapes[i], x, y));
        }
    }

    public SolarPanel? Target { get; }
    public bool IsBurning { get; private set; } = true;
    public IReadOnlyList<PanelPiece> Pieces => _pieces;
    public bool AllPiecesPlaced => _pieces.All(piece => piece.IsPlaced);

    public override WarningText Warning => new("Facility", $"The {Target?.Name ?? "solar panel"} is damaged", $"{Target?.Name ?? "A solar panel"} stopped producing power. Smoke was seen on the roof.");

    public bool PutOut()
    {
        if (State != ChallengeState.Running || !IsBurning)
        {
            return false;
        }

        IsBurning = false;
        return true;
    }

    // Each hole is named by the piece that fits it, so a drop is right only when both are the same piece.
    public bool Place(PanelPiece piece, PanelPiece hole)
    {
        if (State != ChallengeState.Running || IsBurning || piece != hole || piece.IsPlaced || !_pieces.Contains(piece))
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
