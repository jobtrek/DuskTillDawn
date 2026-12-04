namespace DuskTillDawn.Core;

public enum Suit
{
    Clubs,
    Diamonds,
    Hearts,
    Spades,
}

// Rank 2 to 10, then 11 Jack, 12 Queen, 13 King, 14 Ace.
public readonly record struct Card(int Rank, Suit Suit)
{
    public const int Ace = 14;

    public string RankText => Rank switch
    {
        11 => "J",
        12 => "Q",
        13 => "K",
        Ace => "A",
        _ => Rank.ToString(),
    };

    public bool IsRed => Suit is Suit.Hearts or Suit.Diamonds;
}
