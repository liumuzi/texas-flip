namespace TexasFlip.Models;

public enum GamePhase
{
    Waiting,      // Waiting for players
    PreFlop,      // Before community cards
    Flop,         // First 3 community cards
    Turn,         // 4th community card
    River,        // 5th community card
    Showdown      // Reveal and determine winner
}

public class GameState
{
    public List<Player> Players { get; set; } = new();
    public List<Card> CommunityCards { get; set; } = new();
    public List<Card> Deck { get; set; } = new();
    public GamePhase Phase { get; set; } = GamePhase.Waiting;
    public int CurrentPlayerIndex { get; set; } = 0;
    public int DealerIndex { get; set; } = 0;
    public int SmallBlindIndex { get; set; } = 0;
    public int BigBlindIndex { get; set; } = 0;
    public int Pot { get; set; } = 0;
    public int CurrentBet { get; set; } = 0;
    public DateTime TurnStartTime { get; set; }
    public int MaxPlayers { get; set; } = 8;
    public int TurnTimeoutSeconds { get; set; } = 5;
    public int SmallBlind { get; set; } = 10;
    public int BigBlind { get; set; } = 20;
    public int CardsPerPlayer { get; set; } = 5;

    public GameState(int maxPlayers, int turnTimeout, int smallBlind, int bigBlind, int cardsPerPlayer)
    {
        MaxPlayers = maxPlayers;
        TurnTimeoutSeconds = turnTimeout;
        SmallBlind = smallBlind;
        BigBlind = bigBlind;
        CardsPerPlayer = cardsPerPlayer;
        InitializeDeck();
    }

    public void InitializeDeck()
    {
        Deck = new List<Card>();
        foreach (Suit suit in Enum.GetValues(typeof(Suit)))
        {
            foreach (Rank rank in Enum.GetValues(typeof(Rank)))
            {
                Deck.Add(new Card(suit, rank));
            }
        }
        ShuffleDeck();
    }

    public void ShuffleDeck()
    {
        var rng = new Random();
        Deck = Deck.OrderBy(x => rng.Next()).ToList();
    }

    public Card? DrawCard()
    {
        if (Deck.Count == 0) return null;
        var card = Deck[0];
        Deck.RemoveAt(0);
        return card;
    }

    public Player? GetCurrentPlayer()
    {
        if (Players.Count == 0) return null;
        return Players[CurrentPlayerIndex];
    }

    public void AdvanceToNextPlayer()
    {
        do
        {
            CurrentPlayerIndex = (CurrentPlayerIndex + 1) % Players.Count;
        } while (Players[CurrentPlayerIndex].HasFolded || Players[CurrentPlayerIndex].IsAllIn);
        
        TurnStartTime = DateTime.UtcNow;
    }

    public bool IsRoundComplete()
    {
        var activePlayers = Players.Where(p => !p.HasFolded && !p.IsAllIn).ToList();
        if (activePlayers.Count <= 1) return true;

        return activePlayers.All(p => p.CurrentBet == CurrentBet);
    }
}
