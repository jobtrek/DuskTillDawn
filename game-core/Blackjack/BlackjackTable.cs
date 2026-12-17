using System.Collections.Generic;

namespace DuskTillDawn.Core;

public enum BlackjackRound
{
    Waiting,
    PlayerTurn,
    Done,
}

public enum BlackjackResult
{
    None,
    Won,
    Lost,
    Push,
}

// Blackjack against the dealer (docs/game-v1.md section 10): a side game while waiting for Incidents.
// No split, no double. Incidents keep running, so every hand costs the player time.
public sealed class BlackjackTable
{
    public const int StakePoints = 100;
    public const int Best = 21;
    public const int DealerStandsOn = 17;

    private Deck _deck = null!;
    private readonly List<Card> _player = [];
    private readonly List<Card> _dealer = [];
    private int _unpaidPoints;

    public BlackjackRound Round { get; private set; } = BlackjackRound.Waiting;
    public BlackjackResult Result { get; private set; } = BlackjackResult.None;
    public IReadOnlyList<Card> PlayerCards => _player;
    public IReadOnlyList<Card> DealerCards => _dealer;
    public int PlayerTotal => Total(_player);
    public int DealerTotal => Total(_dealer);

    public bool CanDeal => Round != BlackjackRound.PlayerTurn;

    // Face cards count 10. An Ace counts 11 unless that would bust the hand, then 1.
    public static int Total(IEnumerable<Card> cards)
    {
        int total = 0;
        int acesAsEleven = 0;
        foreach (Card card in cards)
        {
            if (card.Rank == Card.Ace)
            {
                total += 11;
                acesAsEleven++;
            }
            else
            {
                total += card.Rank > 10 ? 10 : card.Rank;
            }
        }

        while (total > Best && acesAsEleven > 0)
        {
            total -= 10;
            acesAsEleven--;
        }

        return total;
    }

    // A result is paid only once the player has seen the dealer's cards, so the points counter
    // does not give the result away before the cards do. Paying twice pays nothing more.
    public void PayOut(PlayerProfile player)
    {
        if (_unpaidPoints > 0)
        {
            player.EarnPoints(_unpaidPoints);
        }
        else if (_unpaidPoints < 0)
        {
            player.LosePoints(-_unpaidPoints);
        }

        _unpaidPoints = 0;
    }

    // A blackjack on the deal (either side) ends the hand at once.
    // A result from the previous hand that was never paid out is paid now, so it is never lost.
    public bool TryDeal(PlayerProfile player)
    {
        if (!CanDeal)
        {
            return false;
        }

        PayOut(player);

        _deck = new Deck();
        _player.Clear();
        _dealer.Clear();
        _player.AddRange(_deck.Draw(2));
        _dealer.AddRange(_deck.Draw(2));
        Round = BlackjackRound.PlayerTurn;
        Result = BlackjackResult.None;

        if (PlayerTotal == Best || DealerTotal == Best)
        {
            Settle(dealerPlays: false);
        }

        return true;
    }

    // Reaching 21 stands for the player; going over it loses at once.
    public bool TryHit()
    {
        if (Round != BlackjackRound.PlayerTurn)
        {
            return false;
        }

        _player.Add(_deck.Draw());
        if (PlayerTotal >= Best)
        {
            Settle(dealerPlays: true);
        }

        return true;
    }

    public bool TryStand()
    {
        if (Round != BlackjackRound.PlayerTurn)
        {
            return false;
        }

        Settle(dealerPlays: true);
        return true;
    }

    // The dealer has no choices: draws below 17, stands on 17 or more (soft 17 too).
    private void Settle(bool dealerPlays)
    {
        int you = PlayerTotal;
        if (dealerPlays && you <= Best)
        {
            while (DealerTotal < DealerStandsOn)
            {
                _dealer.Add(_deck.Draw());
            }
        }

        int dealer = DealerTotal;
        Result = you > Best ? BlackjackResult.Lost
            : dealer > Best || you > dealer ? BlackjackResult.Won
            : you < dealer ? BlackjackResult.Lost
            : BlackjackResult.Push;
        _unpaidPoints = Result switch
        {
            BlackjackResult.Won => StakePoints,
            BlackjackResult.Lost => -StakePoints,
            _ => 0,
        };

        Round = BlackjackRound.Done;
    }
}
