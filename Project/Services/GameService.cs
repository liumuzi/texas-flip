using TexasFlip.Models;

namespace TexasFlip.Services;

public class GameService
{
    private GameState _gameState;
    private readonly object _lock = new object();

    public GameService(IConfiguration config)
    {
        var maxPlayers = config.GetValue<int>("GameSettings:MaxPlayers");
        var turnTimeout = config.GetValue<int>("GameSettings:TurnTimeoutSeconds");
        var smallBlind = config.GetValue<int>("GameSettings:SmallBlind");
        var bigBlind = config.GetValue<int>("GameSettings:BigBlind");
        var cardsPerPlayer = config.GetValue<int>("GameSettings:CardsPerPlayer");

        _gameState = new GameState(maxPlayers, turnTimeout, smallBlind, bigBlind, cardsPerPlayer);
    }

    public GameState GetGameState() => _gameState;

    public bool AddPlayer(string connectionId, string nickname, int startingChips)
    {
        lock (_lock)
        {
            if (_gameState.Players.Count >= _gameState.MaxPlayers)
                return false;

            if (_gameState.Players.Any(p => p.Nickname.Equals(nickname, StringComparison.OrdinalIgnoreCase)))
                return false;

            var player = new Player(connectionId, nickname, startingChips);
            _gameState.Players.Add(player);

            return true;
        }
    }

    public void RemovePlayer(string connectionId)
    {
        lock (_lock)
        {
            var player = _gameState.Players.FirstOrDefault(p => p.ConnectionId == connectionId);
            if (player != null)
            {
                _gameState.Players.Remove(player);
                
                if (_gameState.Players.Count < 2 && _gameState.Phase != GamePhase.Waiting)
                {
                    _gameState.Phase = GamePhase.Waiting;
                }
            }
        }
    }

    public bool StartGame()
    {
        lock (_lock)
        {
            if (_gameState.Players.Count < 2)
                return false;

            _gameState.Phase = GamePhase.PreFlop;
            _gameState.InitializeDeck();
            _gameState.CommunityCards.Clear();
            _gameState.Pot = 0;
            _gameState.CurrentBet = 0;
            _gameState.DealerIndex = 0;
            _gameState.SmallBlindIndex = 1 % _gameState.Players.Count;
            _gameState.BigBlindIndex = 2 % _gameState.Players.Count;
            _gameState.CurrentPlayerIndex = (2 + 1) % _gameState.Players.Count; // After big blind

            // Reset all players
            foreach (var player in _gameState.Players)
            {
                player.HoleCards.Clear();
                player.CurrentBet = 0;
                player.HasFolded = false;
                player.IsAllIn = false;
            }

            // Deal hole cards (5 cards per player instead of 2)
            for (int i = 0; i < _gameState.CardsPerPlayer; i++)
            {
                foreach (var player in _gameState.Players)
                {
                    var card = _gameState.DrawCard();
                    if (card != null)
                        player.HoleCards.Add(card);
                }
            }

            // Post blinds
            PostBlinds();

            _gameState.TurnStartTime = DateTime.UtcNow;

            return true;
        }
    }

    private void PostBlinds()
    {
        var sbPlayer = _gameState.Players[_gameState.SmallBlindIndex];
        var bbPlayer = _gameState.Players[_gameState.BigBlindIndex];

        sbPlayer.CurrentBet = _gameState.SmallBlind;
        sbPlayer.Chips -= _gameState.SmallBlind;
        _gameState.Pot += _gameState.SmallBlind;

        bbPlayer.CurrentBet = _gameState.BigBlind;
        bbPlayer.Chips -= _gameState.BigBlind;
        _gameState.Pot += _gameState.BigBlind;

        _gameState.CurrentBet = _gameState.BigBlind;
    }

    public bool PlayerAction(string connectionId, Models.PlayerAction action, int raiseAmount = 0)
    {
        lock (_lock)
        {
            var player = _gameState.Players.FirstOrDefault(p => p.ConnectionId == connectionId);
            if (player == null || player != _gameState.GetCurrentPlayer())
                return false;

            switch (action)
            {
                case Models.PlayerAction.Fold:
                    player.HasFolded = true;
                    break;

                case Models.PlayerAction.Check:
                    if (player.CurrentBet < _gameState.CurrentBet)
                        return false;
                    break;

                case Models.PlayerAction.Call:
                    var callAmount = _gameState.CurrentBet - player.CurrentBet;
                    if (callAmount > player.Chips)
                    {
                        _gameState.Pot += player.Chips;
                        player.CurrentBet += player.Chips;
                        player.Chips = 0;
                        player.IsAllIn = true;
                    }
                    else
                    {
                        player.Chips -= callAmount;
                        player.CurrentBet += callAmount;
                        _gameState.Pot += callAmount;
                    }
                    break;

                case Models.PlayerAction.Raise:
                    var totalRaise = raiseAmount;
                    if (totalRaise <= _gameState.CurrentBet || totalRaise > player.Chips + player.CurrentBet)
                        return false;
                    
                    var raiseAmountChips = totalRaise - player.CurrentBet;
                    player.Chips -= raiseAmountChips;
                    _gameState.Pot += raiseAmountChips;
                    player.CurrentBet = totalRaise;
                    _gameState.CurrentBet = totalRaise;
                    break;

                case Models.PlayerAction.AllIn:
                    _gameState.Pot += player.Chips;
                    player.CurrentBet += player.Chips;
                    if (player.CurrentBet > _gameState.CurrentBet)
                        _gameState.CurrentBet = player.CurrentBet;
                    player.Chips = 0;
                    player.IsAllIn = true;
                    break;
            }

            _gameState.AdvanceToNextPlayer();

            if (_gameState.IsRoundComplete())
            {
                AdvancePhase();
            }

            return true;
        }
    }

    public bool SwapCard(string fromConnectionId, int fromCardIndex, string toConnectionId, int toCardIndex)
    {
        lock (_lock)
        {
            var fromPlayer = _gameState.Players.FirstOrDefault(p => p.ConnectionId == fromConnectionId);
            var toPlayer = _gameState.Players.FirstOrDefault(p => p.ConnectionId == toConnectionId);

            if (fromPlayer == null || toPlayer == null)
                return false;

            if (fromCardIndex < 0 || fromCardIndex >= fromPlayer.HoleCards.Count)
                return false;

            if (toCardIndex < 0 || toCardIndex >= toPlayer.HoleCards.Count)
                return false;

            // Swap cards
            var temp = fromPlayer.HoleCards[fromCardIndex];
            fromPlayer.HoleCards[fromCardIndex] = toPlayer.HoleCards[toCardIndex];
            toPlayer.HoleCards[toCardIndex] = temp;

            return true;
        }
    }

    private void AdvancePhase()
    {
        // Reset current bets for all players
        foreach (var player in _gameState.Players)
        {
            player.CurrentBet = 0;
        }
        _gameState.CurrentBet = 0;

        switch (_gameState.Phase)
        {
            case GamePhase.PreFlop:
                _gameState.Phase = GamePhase.Flop;
                for (int i = 0; i < 3; i++)
                {
                    var card = _gameState.DrawCard();
                    if (card != null)
                        _gameState.CommunityCards.Add(card);
                }
                _gameState.CurrentPlayerIndex = _gameState.SmallBlindIndex;
                break;

            case GamePhase.Flop:
                _gameState.Phase = GamePhase.Turn;
                var turnCard = _gameState.DrawCard();
                if (turnCard != null)
                    _gameState.CommunityCards.Add(turnCard);
                _gameState.CurrentPlayerIndex = _gameState.SmallBlindIndex;
                break;

            case GamePhase.Turn:
                _gameState.Phase = GamePhase.River;
                var riverCard = _gameState.DrawCard();
                if (riverCard != null)
                    _gameState.CommunityCards.Add(riverCard);
                _gameState.CurrentPlayerIndex = _gameState.SmallBlindIndex;
                break;

            case GamePhase.River:
                _gameState.Phase = GamePhase.Showdown;
                DetermineWinner();
                break;
        }

        _gameState.TurnStartTime = DateTime.UtcNow;
    }

    private void DetermineWinner()
    {
        var activePlayers = _gameState.Players.Where(p => !p.HasFolded).ToList();
        
        if (activePlayers.Count == 1)
        {
            activePlayers[0].Chips += _gameState.Pot;
            return;
        }

        var playerHands = activePlayers.Select(p => new
        {
            Player = p,
            HandValue = HandEvaluator.EvaluateHand(p.HoleCards, _gameState.CommunityCards)
        }).ToList();

        var bestHand = playerHands.Max(ph => ph.HandValue);
        var winners = playerHands.Where(ph => ph.HandValue.CompareTo(bestHand) == 0).ToList();

        var splitPot = _gameState.Pot / winners.Count;
        foreach (var winner in winners)
        {
            winner.Player.Chips += splitPot;
        }
    }

    public void CheckTimeout()
    {
        lock (_lock)
        {
            if (_gameState.Phase == GamePhase.Waiting || _gameState.Phase == GamePhase.Showdown)
                return;

            var currentPlayer = _gameState.GetCurrentPlayer();
            if (currentPlayer == null)
                return;

            var elapsed = (DateTime.UtcNow - _gameState.TurnStartTime).TotalSeconds;
            if (elapsed >= _gameState.TurnTimeoutSeconds)
            {
                // Auto-fold
                PlayerAction(currentPlayer.ConnectionId, Models.PlayerAction.Fold);
            }
        }
    }
}
