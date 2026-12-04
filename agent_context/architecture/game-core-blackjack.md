# Game core: Blackjack (`game-core/Blackjack/`)

The Blackjack App's rules (`docs/game-v1.md` section 10). Same rules as [game-core.md](game-core.md): no Godot types.

| File | Role |
|---|---|
| `Card.cs` | `Card` (rank 2–14, Ace = 14) and `Suit` |
| `Deck.cs` | The 52 cards, Fisher–Yates shuffled with `RandomNumberGenerator.GetInt32` (CSPRNG), never `System.Random`; a fresh deck each hand |
| `BlackjackTable.cs` | One night's table (`GameState.Blackjack`, fresh each night): `Total` (face cards 10, Ace 11 or 1), `TryDeal` (no hand cap; a 21 on the deal ends the hand), `TryHit` (21 stands, over 21 loses), `TryStand`; the dealer draws below 17; a win gives +`StakePoints` = 100, a loss −100, a push nothing; the result is applied only on `PayOut` (after the cards animate, on window close, or at the next `TryDeal`); no split, no double |
