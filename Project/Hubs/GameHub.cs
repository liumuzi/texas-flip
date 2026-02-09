using Microsoft.AspNetCore.SignalR;
using TexasFlip.Models;
using TexasFlip.Services;

namespace TexasFlip.Hubs;

public class GameHub : Hub
{
    private readonly GameService _gameService;
    private readonly ILogger<GameHub> _logger;

    public GameHub(GameService gameService, ILogger<GameHub> logger)
    {
        _gameService = gameService;
        _logger = logger;
    }

    public async Task JoinGame(string nickname)
    {
        var startingChips = 1000; // Could be from config
        var success = _gameService.AddPlayer(Context.ConnectionId, nickname, startingChips);

        if (success)
        {
            await Clients.Caller.SendAsync("JoinSuccess", nickname);
            await BroadcastGameState();
            _logger.LogInformation($"Player {nickname} joined the game");
        }
        else
        {
            await Clients.Caller.SendAsync("JoinFailed", "Game is full or nickname is taken");
        }
    }

    public async Task StartGame()
    {
        var success = _gameService.StartGame();
        if (success)
        {
            await BroadcastGameState();
            _logger.LogInformation("Game started");
        }
        else
        {
            await Clients.Caller.SendAsync("Error", "Not enough players to start");
        }
    }

    public async Task PerformAction(string actionType, int raiseAmount = 0)
    {
        Models.PlayerAction action = actionType.ToLower() switch
        {
            "fold" => Models.PlayerAction.Fold,
            "check" => Models.PlayerAction.Check,
            "call" => Models.PlayerAction.Call,
            "raise" => Models.PlayerAction.Raise,
            "allin" => Models.PlayerAction.AllIn,
            _ => Models.PlayerAction.Fold
        };

        var success = _gameService.PlayerAction(Context.ConnectionId, action, raiseAmount);
        
        if (success)
        {
            await BroadcastGameState();
        }
        else
        {
            await Clients.Caller.SendAsync("Error", "Invalid action");
        }
    }

    public async Task SwapCard(int myCardIndex, string targetPlayerNickname, int targetCardIndex)
    {
        var gameState = _gameService.GetGameState();
        var targetPlayer = gameState.Players.FirstOrDefault(p => 
            p.Nickname.Equals(targetPlayerNickname, StringComparison.OrdinalIgnoreCase));

        if (targetPlayer == null)
        {
            await Clients.Caller.SendAsync("Error", "Target player not found");
            return;
        }

        var success = _gameService.SwapCard(Context.ConnectionId, myCardIndex, targetPlayer.ConnectionId, targetCardIndex);
        
        if (success)
        {
            _logger.LogInformation($"Card swap: {Context.ConnectionId} card {myCardIndex} <-> {targetPlayer.Nickname} card {targetCardIndex}");
            
            // Send updated hands to affected players only
            await SendPlayerHand(Context.ConnectionId);
            await SendPlayerHand(targetPlayer.ConnectionId);
            
            // Broadcast general game state to all
            await BroadcastGameState();
        }
        else
        {
            await Clients.Caller.SendAsync("Error", "Invalid card swap");
        }
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _gameService.RemovePlayer(Context.ConnectionId);
        await BroadcastGameState();
        _logger.LogInformation($"Player disconnected: {Context.ConnectionId}");
        await base.OnDisconnectedAsync(exception);
    }

    private async Task BroadcastGameState()
    {
        var gameState = _gameService.GetGameState();
        
        // Send personalized state to each player
        foreach (var player in gameState.Players)
        {
            await SendPlayerHand(player.ConnectionId);
        }

        // Send public game state to all
        var publicState = new
        {
            players = gameState.Players.Select(p => new
            {
                nickname = p.Nickname,
                chips = p.Chips,
                currentBet = p.CurrentBet,
                hasFolded = p.HasFolded,
                isAllIn = p.IsAllIn,
                cardCount = p.HoleCards.Count
            }).ToList(),
            communityCards = gameState.CommunityCards.Select(c => c.ToShortString()).ToList(),
            pot = gameState.Pot,
            phase = gameState.Phase.ToString(),
            currentPlayerIndex = gameState.CurrentPlayerIndex,
            currentBet = gameState.CurrentBet,
            dealerIndex = gameState.DealerIndex,
            turnTimeRemaining = gameState.TurnTimeoutSeconds - (DateTime.UtcNow - gameState.TurnStartTime).TotalSeconds
        };

        await Clients.All.SendAsync("GameStateUpdate", publicState);
    }

    private async Task SendPlayerHand(string connectionId)
    {
        var gameState = _gameService.GetGameState();
        var player = gameState.Players.FirstOrDefault(p => p.ConnectionId == connectionId);
        
        if (player != null)
        {
            var handData = new
            {
                holeCards = player.HoleCards.Select(c => c.ToShortString()).ToList()
            };
            
            await Clients.Client(connectionId).SendAsync("YourHand", handData);
        }
    }
}
