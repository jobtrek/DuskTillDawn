using System;
using System.Collections.Generic;
using System.Security.Cryptography;

namespace DuskTillDawn.Core;

// Shuffled with a CSPRNG, not System.Random: the dealer's cards cannot be guessed from a seed.
public sealed class Deck
{
    private readonly Card[] _cards = new Card[52];
    private int _next;

    public Deck()
    {
        int i = 0;
        foreach (Suit suit in Enum.GetValues<Suit>())
        {
            for (int rank = 2; rank <= Card.Ace; rank++)
            {
                _cards[i++] = new Card(rank, suit);
            }
        }

        Shuffle();
    }

    public int CardsLeft => _cards.Length - _next;

    public Card Draw()
    {
        if (_next >= _cards.Length)
        {
            throw new InvalidOperationException("The deck is empty.");
        }

        return _cards[_next++];
    }

    public List<Card> Draw(int count)
    {
        var cards = new List<Card>(count);
        for (int i = 0; i < count; i++)
        {
            cards.Add(Draw());
        }

        return cards;
    }

    // Fisher–Yates: every one of the 52! orders is equally likely.
    private void Shuffle()
    {
        for (int i = _cards.Length - 1; i > 0; i--)
        {
            int j = RandomNumberGenerator.GetInt32(0, i + 1);
            (_cards[i], _cards[j]) = (_cards[j], _cards[i]);
        }
    }
}
