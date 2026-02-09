// SignalR connection
const connection = new signalR.HubConnectionBuilder()
    .withUrl("/gameHub")
    .withAutomaticReconnect()
    .build();

let myNickname = "";
let currentGameState = null;
let selectedMyCard = null;
let selectedOpponentCard = { nickname: null, cardIndex: null };

// DOM Elements
const lobbyScreen = document.getElementById("lobby");
const gameRoomScreen = document.getElementById("gameRoom");
const nicknameInput = document.getElementById("nicknameInput");
const joinBtn = document.getElementById("joinBtn");
const joinError = document.getElementById("joinError");
const startGameBtn = document.getElementById("startGameBtn");
const myCardsContainer = document.getElementById("myCards");
const playersArea = document.getElementById("playersArea");
const communityCardsContainer = document.getElementById("communityCards");
const potAmount = document.getElementById("potAmount");
const gamePhase = document.getElementById("gamePhase");
const turnTimer = document.getElementById("turnTimer");
const swapStatus = document.getElementById("swapStatus");
const messageBox = document.getElementById("messageBox");

// Action buttons
const foldBtn = document.getElementById("foldBtn");
const checkBtn = document.getElementById("checkBtn");
const callBtn = document.getElementById("callBtn");
const raiseBtn = document.getElementById("raiseBtn");
const allInBtn = document.getElementById("allInBtn");
const raiseControls = document.getElementById("raiseControls");
const raiseAmountInput = document.getElementById("raiseAmount");
const confirmRaise = document.getElementById("confirmRaise");
const cancelRaise = document.getElementById("cancelRaise");

// Event Listeners
joinBtn.addEventListener("click", joinGame);
nicknameInput.addEventListener("keypress", (e) => {
    if (e.key === "Enter") joinGame();
});

startGameBtn.addEventListener("click", () => {
    connection.invoke("StartGame").catch(err => console.error(err));
});

foldBtn.addEventListener("click", () => sendAction("fold"));
checkBtn.addEventListener("click", () => sendAction("check"));
callBtn.addEventListener("click", () => sendAction("call"));
allInBtn.addEventListener("click", () => sendAction("allin"));

raiseBtn.addEventListener("click", () => {
    raiseControls.classList.remove("hidden");
});

confirmRaise.addEventListener("click", () => {
    const amount = parseInt(raiseAmountInput.value);
    if (amount > 0) {
        sendAction("raise", amount);
        raiseControls.classList.add("hidden");
        raiseAmountInput.value = "";
    }
});

cancelRaise.addEventListener("click", () => {
    raiseControls.classList.add("hidden");
    raiseAmountInput.value = "";
});

// SignalR Handlers
connection.on("JoinSuccess", (nickname) => {
    myNickname = nickname;
    lobbyScreen.classList.add("hidden");
    gameRoomScreen.classList.remove("hidden");
    showMessage(`欢迎, ${nickname}!`, 2000);
});

connection.on("JoinFailed", (message) => {
    joinError.textContent = message;
});

connection.on("GameStateUpdate", (state) => {
    currentGameState = state;
    updateGameUI(state);
});

connection.on("YourHand", (handData) => {
    updateMyHand(handData.holeCards);
});

connection.on("Error", (message) => {
    showMessage(message, 3000);
});

// Start connection
connection.start()
    .then(() => console.log("Connected to game server"))
    .catch(err => console.error("Connection error:", err));

// Functions
function joinGame() {
    const nickname = nicknameInput.value.trim();
    if (nickname.length < 2) {
        joinError.textContent = "昵称至少需要2个字符";
        return;
    }
    
    joinError.textContent = "";
    connection.invoke("JoinGame", nickname).catch(err => {
        console.error(err);
        joinError.textContent = "加入失败，请重试";
    });
}

function sendAction(actionType, raiseAmount = 0) {
    connection.invoke("PerformAction", actionType, raiseAmount)
        .catch(err => console.error(err));
}

function updateGameUI(state) {
    // Update pot
    potAmount.textContent = `$${state.pot}`;
    
    // Update phase
    gamePhase.textContent = translatePhase(state.phase);
    
    // Update timer
    const timeRemaining = Math.max(0, Math.ceil(state.turnTimeRemaining));
    turnTimer.textContent = `${timeRemaining}s`;
    
    // Update community cards
    updateCommunityCards(state.communityCards);
    
    // Update players
    updatePlayers(state.players, state.currentPlayerIndex);
    
    // Update action buttons
    updateActionButtons(state);
}

function translatePhase(phase) {
    const translations = {
        "Waiting": "等待中",
        "PreFlop": "翻牌前",
        "Flop": "翻牌",
        "Turn": "转牌",
        "River": "河牌",
        "Showdown": "摊牌"
    };
    return translations[phase] || phase;
}

function updateCommunityCards(cards) {
    communityCardsContainer.innerHTML = "";
    
    for (let i = 0; i < 5; i++) {
        if (i < cards.length) {
            const card = createCardElement(cards[i]);
            communityCardsContainer.appendChild(card);
        } else {
            const placeholder = document.createElement("div");
            placeholder.className = "card-placeholder";
            communityCardsContainer.appendChild(placeholder);
        }
    }
}

function updateMyHand(cards) {
    myCardsContainer.innerHTML = "";
    
    cards.forEach((card, index) => {
        const cardEl = createCardElement(card);
        cardEl.addEventListener("click", () => selectMyCard(index, cardEl));
        myCardsContainer.appendChild(cardEl);
    });
}

function updatePlayers(players, currentPlayerIndex) {
    playersArea.innerHTML = "";
    
    players.forEach((player, index) => {
        const seatEl = document.createElement("div");
        seatEl.className = "player-seat";
        
        const infoEl = document.createElement("div");
        infoEl.className = "player-info";
        
        if (index === currentPlayerIndex) {
            infoEl.classList.add("active");
        }
        
        if (player.hasFolded) {
            infoEl.classList.add("folded");
        }
        
        infoEl.innerHTML = `
            <div class="player-name">${player.nickname}</div>
            <div class="player-chips">💰 $${player.chips}</div>
            ${player.currentBet > 0 ? `<div class="player-bet">下注: $${player.currentBet}</div>` : ''}
            ${player.isAllIn ? '<div style="color: #ff6b6b;">ALL IN!</div>' : ''}
        `;
        
        seatEl.appendChild(infoEl);
        
        // Show card backs for opponents
        if (player.nickname !== myNickname && player.cardCount > 0) {
            const cardsEl = document.createElement("div");
            cardsEl.className = "player-cards";
            
            for (let i = 0; i < player.cardCount; i++) {
                const cardBack = document.createElement("div");
                cardBack.className = "player-card-back";
                cardBack.textContent = "🂠";
                cardBack.addEventListener("click", () => selectOpponentCard(player.nickname, i, cardBack));
                cardsEl.appendChild(cardBack);
            }
            
            seatEl.appendChild(cardsEl);
        }
        
        playersArea.appendChild(seatEl);
    });
}

function createCardElement(cardStr) {
    const card = document.createElement("div");
    card.className = "card";
    
    // Determine suit class
    if (cardStr.includes("♥")) card.classList.add("hearts");
    else if (cardStr.includes("♦")) card.classList.add("diamonds");
    else if (cardStr.includes("♣")) card.classList.add("clubs");
    else if (cardStr.includes("♠")) card.classList.add("spades");
    
    card.textContent = cardStr;
    return card;
}

function selectMyCard(index, cardEl) {
    // Deselect previous
    document.querySelectorAll(".my-cards .card").forEach(c => c.classList.remove("selected"));
    
    selectedMyCard = index;
    cardEl.classList.add("selected");
    
    swapStatus.textContent = `已选择你的牌 #${index + 1}，现在选择对手的牌`;
    
    // Check if we can swap
    if (selectedOpponentCard.nickname !== null) {
        performSwap();
    }
}

function selectOpponentCard(nickname, cardIndex, cardEl) {
    // Deselect previous
    document.querySelectorAll(".player-card-back").forEach(c => c.classList.remove("selected"));
    
    selectedOpponentCard = { nickname, cardIndex };
    cardEl.classList.add("selected");
    
    swapStatus.textContent = `已选择 ${nickname} 的牌 #${cardIndex + 1}`;
    
    // Check if we can swap
    if (selectedMyCard !== null) {
        performSwap();
    }
}

function performSwap() {
    if (selectedMyCard !== null && selectedOpponentCard.nickname !== null) {
        connection.invoke("SwapCard", selectedMyCard, selectedOpponentCard.nickname, selectedOpponentCard.cardIndex)
            .then(() => {
                showMessage(`已交换: 你的牌 #${selectedMyCard + 1} ↔ ${selectedOpponentCard.nickname} 的牌 #${selectedOpponentCard.cardIndex + 1}`, 2000);
                
                // Reset selection
                selectedMyCard = null;
                selectedOpponentCard = { nickname: null, cardIndex: null };
                swapStatus.textContent = "";
                
                document.querySelectorAll(".card.selected, .player-card-back.selected").forEach(c => c.classList.remove("selected"));
            })
            .catch(err => {
                console.error(err);
                showMessage("交换失败", 2000);
            });
    }
}

function updateActionButtons(state) {
    const myPlayer = state.players.find(p => p.nickname === myNickname);
    const isMyTurn = myPlayer && state.players[state.currentPlayerIndex]?.nickname === myNickname;
    const hasNotFolded = myPlayer && !myPlayer.hasFolded;
    
    // Disable all by default
    foldBtn.disabled = true;
    checkBtn.disabled = true;
    callBtn.disabled = true;
    raiseBtn.disabled = true;
    allInBtn.disabled = true;
    
    if (isMyTurn && hasNotFolded) {
        foldBtn.disabled = false;
        allInBtn.disabled = false;
        
        if (myPlayer.currentBet >= state.currentBet) {
            checkBtn.disabled = false;
        } else {
            callBtn.disabled = false;
            const callAmount = state.currentBet - myPlayer.currentBet;
            document.getElementById("callAmount").textContent = `($${callAmount})`;
        }
        
        if (myPlayer.chips > state.currentBet - myPlayer.currentBet) {
            raiseBtn.disabled = false;
        }
    }
}

function showMessage(message, duration = 3000) {
    messageBox.textContent = message;
    messageBox.classList.remove("hidden");
    
    setTimeout(() => {
        messageBox.classList.add("hidden");
    }, duration);
}
