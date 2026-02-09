namespace TexasFlip.Models;

public enum PlayerAction
{
    Fold,
    Check,
    Call,
    Raise,
    AllIn
}

public class Player
{
    public string ConnectionId { get; set; } = "";
    public string Nickname { get; set; } = "";
    public List<Card> HoleCards { get; set; } = new();
    public int Chips { get; set; }
    public int CurrentBet { get; set; }
    public bool HasFolded { get; set; }
    public bool IsAllIn { get; set; }
    public bool IsReady { get; set; }
    public DateTime LastActionTime { get; set; }

    public Player(string connectionId, string nickname, int startingChips)
    {
        ConnectionId = connectionId;
        Nickname = nickname;
        Chips = startingChips;
        LastActionTime = DateTime.UtcNow;
    }
}
