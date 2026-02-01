using UnityEngine;
using UnityEngine.UIElements;
using System.Collections.Generic;

/// <summary>
/// Контроллер пользовательского интерфейса.
/// Управляет отображением меню, игрового экрана и взаимодействием с элементами UI.
/// </summary>
[RequireComponent(typeof(UIDocument))]
public class MenuController : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private UIDocument uiDocument;
    [SerializeField] private UIManager uiManager;

    [Header("Настройки")]
    [SerializeField] private int currentLocalPlayerIndex = 1;
    [SerializeField] private bool showDebugSection = true;

    // Root элементы
    private VisualElement root;
    private VisualElement menuUI;
    private VisualElement gameUI;

    // Элементы меню
    private Label connectionStatus;
    private Label roomNameLabel;
    private Label playerCountLabel;
    private Label readyStatusLabel;
    private Label statusLabel;
    private Label currentLocalPlayerLabel;

    private Button btnCreateRoom;
    private Button btnJoinRoom;
    private Button btnReady;
    private Button btnPrevPlayer;
    private Button btnNextPlayer;
    private Button btnExitGame;

    private VisualElement debugSection;
    private VisualElement readySection;

    // Элементы игры
    private Label currentTurnLabel;
    private Label gamePhaseLabel;
    private Label deckCountLabel;
    private Label discardInfoLabel;
    private Label lastClaimedRank;
    private Label gameStatusLabel;
    private Label playerHandTitle;
    private Label selectedCountLabel;

    private Button btnShuffleDeck;
    private Button btnDealCards;
    private Button btnDrawCard;
    private Button btnPlayCards;
    private Button btnChallenge;
    private Button btnPass;
    private Button btnOpenMenu;
    private Button btnCancelRank;

    private VisualElement playerHandContent;
    private VisualElement rankSelector;
    private VisualElement rankGrid;
    private VisualElement selectedCardsIndicator;

    // Панели игроков
    private Dictionary<int, PlayerPanelUI> playerPanels = new Dictionary<int, PlayerPanelUI>();

    // Состояние
    private List<VisualElement> selectedCards = new List<VisualElement>();
    private string selectedRank = "";

    #region Unity Lifecycle

    private void Reset()
    {
        uiDocument = GetComponent<UIDocument>();
    }

    private void OnEnable()
    {
        InitializeUI();
        SubscribeEvents();
        ShowMenu();
        UpdateLocalPlayerDisplay();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    #endregion

    #region Инициализация

    private void InitializeUI()
    {
        if (uiDocument == null)
            uiDocument = GetComponent<UIDocument>();

        root = uiDocument.rootVisualElement;

        // Основные контейнеры
        menuUI = root.Q<VisualElement>("menuUI");
        gameUI = root.Q<VisualElement>("gameUI");

        // Элементы меню
        connectionStatus = root.Q<Label>("connectionStatus");
        roomNameLabel = root.Q<Label>("roomNameLabel");
        playerCountLabel = root.Q<Label>("playerCountLabel");
        readyStatusLabel = root.Q<Label>("readyStatusLabel");
        statusLabel = root.Q<Label>("statusLabel");
        currentLocalPlayerLabel = root.Q<Label>("currentLocalPlayerLabel");

        btnCreateRoom = root.Q<Button>("btnCreateRoom");
        btnJoinRoom = root.Q<Button>("btnJoinRoom");
        btnReady = root.Q<Button>("btnReady");
        btnPrevPlayer = root.Q<Button>("btnPrevPlayer");
        btnNextPlayer = root.Q<Button>("btnNextPlayer");
        btnExitGame = root.Q<Button>("btnExitGame");

        debugSection = root.Q<VisualElement>("debugSection");
        readySection = root.Q<VisualElement>("readySection");

        // Элементы игры
        currentTurnLabel = root.Q<Label>("currentTurnLabel");
        gamePhaseLabel = root.Q<Label>("gamePhaseLabel");
        deckCountLabel = root.Q<Label>("deckCountLabel");
        discardInfoLabel = root.Q<Label>("discardInfoLabel");
        lastClaimedRank = root.Q<Label>("lastClaimedRank");
        gameStatusLabel = root.Q<Label>("gameStatusLabel");
        playerHandTitle = root.Q<Label>("playerHandTitle");
        selectedCountLabel = root.Q<Label>("selectedCountLabel");

        btnShuffleDeck = root.Q<Button>("btnShuffleDeck");
        btnDealCards = root.Q<Button>("btnDealCards");
        btnDrawCard = root.Q<Button>("btnDrawCard");
        btnPlayCards = root.Q<Button>("btnPlayCards");
        btnChallenge = root.Q<Button>("btnChallenge");
        btnPass = root.Q<Button>("btnPass");
        btnOpenMenu = root.Q<Button>("btnOpenMenu");
        btnCancelRank = root.Q<Button>("btnCancelRank");

        playerHandContent = root.Q<VisualElement>("playerHandContent");
        rankSelector = root.Q<VisualElement>("rankSelector");
        rankGrid = root.Q<VisualElement>("rankGrid");
        selectedCardsIndicator = root.Q<VisualElement>("selectedCardsIndicator");

        // Инициализация панелей игроков
        InitializePlayerPanels();

        // Инициализация селектора номинала
        InitializeRankSelector();

        // Скрытие debug секции если нужно
        if (debugSection != null && !showDebugSection)
            debugSection.AddToClassList("hidden");

        Debug.Log("[MenuController] UI инициализирован");
    }

    private void InitializePlayerPanels()
    {
        for (int i = 2; i <= 4; i++)
        {
            var panel = new PlayerPanelUI
            {
                panel = root.Q<VisualElement>($"player{i}Panel"),
                nameLabel = root.Q<Label>($"player{i}Name"),
                cardCountLabel = root.Q<Label>($"player{i}CardCount"),
                statusIndicator = root.Q<VisualElement>($"player{i}StatusIndicator")
            };

            playerPanels[i] = panel;
        }
    }

    private void InitializeRankSelector()
    {
        if (rankGrid == null) return;

        rankGrid.Clear();
        string[] ranks = { "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K", "A" };

        foreach (string rank in ranks)
        {
            Button rankBtn = new Button { text = rank };
            rankBtn.AddToClassList("rank-button");
            rankBtn.clicked += () => OnRankSelected(rank);
            rankGrid.Add(rankBtn);
        }

        HideRankSelector();
    }

    #endregion

    #region Подписка на события

    private void SubscribeEvents()
    {
        // Кнопки меню
        if (btnCreateRoom != null) btnCreateRoom.clicked += OnCreateRoomClicked;
        if (btnJoinRoom != null) btnJoinRoom.clicked += OnJoinRoomClicked;
        if (btnReady != null) btnReady.clicked += OnReadyClicked;
        if (btnPrevPlayer != null) btnPrevPlayer.clicked += OnPrevPlayerClicked;
        if (btnNextPlayer != null) btnNextPlayer.clicked += OnNextPlayerClicked;
        if (btnExitGame != null) btnExitGame.clicked += OnExitGameClicked;

        // Кнопки игры
        if (btnShuffleDeck != null) btnShuffleDeck.clicked += OnShuffleDeckClicked;
        if (btnDealCards != null) btnDealCards.clicked += OnDealCardsClicked;
        if (btnDrawCard != null) btnDrawCard.clicked += OnDrawCardClicked;
        if (btnPlayCards != null) btnPlayCards.clicked += OnPlayCardsClicked;
        if (btnChallenge != null) btnChallenge.clicked += OnChallengeClicked;
        if (btnPass != null) btnPass.clicked += OnPassClicked;
        if (btnOpenMenu != null) btnOpenMenu.clicked += OnOpenMenuClicked;
        if (btnCancelRank != null) btnCancelRank.clicked += OnCancelRankClicked;
    }

    private void UnsubscribeEvents()
    {
        if (btnCreateRoom != null) btnCreateRoom.clicked -= OnCreateRoomClicked;
        if (btnJoinRoom != null) btnJoinRoom.clicked -= OnJoinRoomClicked;
        if (btnReady != null) btnReady.clicked -= OnReadyClicked;
        if (btnPrevPlayer != null) btnPrevPlayer.clicked -= OnPrevPlayerClicked;
        if (btnNextPlayer != null) btnNextPlayer.clicked -= OnNextPlayerClicked;
        if (btnExitGame != null) btnExitGame.clicked -= OnExitGameClicked;

        if (btnShuffleDeck != null) btnShuffleDeck.clicked -= OnShuffleDeckClicked;
        if (btnDealCards != null) btnDealCards.clicked -= OnDealCardsClicked;
        if (btnDrawCard != null) btnDrawCard.clicked -= OnDrawCardClicked;
        if (btnPlayCards != null) btnPlayCards.clicked -= OnPlayCardsClicked;
        if (btnChallenge != null) btnChallenge.clicked -= OnChallengeClicked;
        if (btnPass != null) btnPass.clicked -= OnPassClicked;
        if (btnOpenMenu != null) btnOpenMenu.clicked -= OnOpenMenuClicked;
        if (btnCancelRank != null) btnCancelRank.clicked -= OnCancelRankClicked;
    }

    #endregion

    #region Обработчики событий меню

    private void OnCreateRoomClicked()
    {
        if (uiManager == null)
        {
            SetStatus("Ошибка: UIManager не назначен");
            Debug.LogError("[MenuController] UIManager не назначен");
            return;
        }

        uiManager.CreatePhotonRoom();
        SetStatus("Создание комнаты...");
        Debug.Log($"[MenuController] Игрок {currentLocalPlayerIndex} создает комнату");
    }

    private void OnJoinRoomClicked()
    {
        if (uiManager == null)
        {
            SetStatus("Ошибка: UIManager не назначен");
            Debug.LogError("[MenuController] UIManager не назначен");
            return;
        }

        uiManager.JoinOrCreateRoom();
        SetStatus("Присоединение к комнате...");
        Debug.Log($"[MenuController] Игрок {currentLocalPlayerIndex} присоединяется");
    }

    private void OnReadyClicked()
    {
        if (uiManager == null)
        {
            Debug.LogError("[MenuController] UIManager не назначен");
            return;
        }

        uiManager.SetLocalReady(true);
        SetStatus($"Игрок {currentLocalPlayerIndex} готов к игре!");

        if (btnReady != null)
        {
            btnReady.SetEnabled(false);
            btnReady.text = "Готов ✓";
        }

        Debug.Log($"[MenuController] Игрок {currentLocalPlayerIndex} подтвердил готовность");
    }

    private void OnPrevPlayerClicked()
    {
        currentLocalPlayerIndex--;
        if (currentLocalPlayerIndex < 1) currentLocalPlayerIndex = 4;

        UpdateLocalPlayerDisplay();

        if (uiManager != null)
            uiManager.OnSwitchLocalPlayer(-1);

        Debug.Log($"[MenuController] Переключение на Игрока {currentLocalPlayerIndex}");
    }

    private void OnNextPlayerClicked()
    {
        currentLocalPlayerIndex++;
        if (currentLocalPlayerIndex > 4) currentLocalPlayerIndex = 1;

        UpdateLocalPlayerDisplay();

        if (uiManager != null)
            uiManager.OnSwitchLocalPlayer(+1);

        Debug.Log($"[MenuController] Переключение на Игрока {currentLocalPlayerIndex}");
    }

    private void OnExitGameClicked()
    {
        Debug.Log("[MenuController] Выход из игры");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
    }

    #endregion

    #region Обработчики событий игры

    private void OnShuffleDeckClicked()
    {
        if (uiManager == null) return;

        uiManager.ShuffleDeck();
        SetGameStatus("Колода перемешана");
        Debug.Log("[MenuController] Перемешивание колоды");
    }

    private void OnDealCardsClicked()
    {
        if (uiManager == null) return;

        uiManager.DealCards();
        SetGameStatus("Карты раздаются...");
        Debug.Log("[MenuController] Раздача карт");
    }

    private void OnDrawCardClicked()
    {
        if (uiManager == null) return;

        uiManager.DrawCard();
        SetGameStatus("Взятие карты из колоды");
        Debug.Log("[MenuController] Взятие карты");
    }

    private void OnPlayCardsClicked()
    {
        if (selectedCards.Count == 0)
        {
            SetGameStatus("Выберите карты для сброса");
            return;
        }

        ShowRankSelector();
        Debug.Log($"[MenuController] Выбрано карт: {selectedCards.Count}");
    }

    private void OnChallengeClicked()
    {
        if (uiManager == null) return;

        uiManager.Challenge();
        SetGameStatus("Вы не верите!");
        Debug.Log("[MenuController] Вызов проверки");
    }

    private void OnPassClicked()
    {
        if (uiManager == null) return;

        uiManager.Pass();
        SetGameStatus("Вы верите ходу");
        Debug.Log("[MenuController] Пропуск хода");
    }

    private void OnOpenMenuClicked()
    {
        ShowMenu();
        Debug.Log("[MenuController] Открытие меню");
    }

    private void OnCancelRankClicked()
    {
        HideRankSelector();
        Debug.Log("[MenuController] Отмена выбора номинала");
    }

    private void OnRankSelected(string rank)
    {
        selectedRank = rank;

        if (uiManager != null)
        {
            // Получаем индексы выбранных карт
            List<int> cardIndices = new List<int>();
            foreach (var card in selectedCards)
            {
                int index = playerHandContent.IndexOf(card);
                if (index >= 0) cardIndices.Add(index);
            }

            uiManager.PlayCards(rank, cardIndices);
        }

        HideRankSelector();
        ClearSelectedCards();

        SetGameStatus($"Сброшены карты номинала {rank}");
        Debug.Log($"[MenuController] Выбран номинал: {rank}");
    }

    #endregion

    #region Управление отображением

    public void ShowMenu()
    {
        if (menuUI != null)
        {
            menuUI.RemoveFromClassList("hidden");
            menuUI.style.display = DisplayStyle.Flex;
        }

        if (gameUI != null)
        {
            gameUI.AddToClassList("hidden");
            gameUI.style.display = DisplayStyle.None;
        }
    }

    public void HideMenuShowGame()
    {
        if (menuUI != null)
        {
            menuUI.AddToClassList("hidden");
            menuUI.style.display = DisplayStyle.None;
        }

        if (gameUI != null)
        {
            gameUI.RemoveFromClassList("hidden");
            gameUI.style.display = DisplayStyle.Flex;
        }

        Debug.Log("[MenuController] Переход к игровому экрану");
    }

    public void ShowRankSelector()
    {
        if (rankSelector != null)
            rankSelector.RemoveFromClassList("hidden");
    }

    public void HideRankSelector()
    {
        if (rankSelector != null)
            rankSelector.AddToClassList("hidden");
    }

    #endregion

    #region Обновление UI данных

    private void UpdateLocalPlayerDisplay()
    {
        if (currentLocalPlayerLabel != null)
            currentLocalPlayerLabel.text = $"Игрок {currentLocalPlayerIndex}";
    }

    public void SetConnectionStatus(string status)
    {
        if (connectionStatus != null)
            connectionStatus.text = status;
    }

    public void SetRoomInfo(string roomName, int playerCount, int maxPlayers)
    {
        if (roomNameLabel != null)
            roomNameLabel.text = $"Комната: {roomName}";

        if (playerCountLabel != null)
            playerCountLabel.text = $"Игроков: {playerCount} / {maxPlayers}";
    }

    public void UpdateReadyStatus(int readyCount, int totalPlayers)
    {
        if (readyStatusLabel != null)
            readyStatusLabel.text = $"Готовы: {readyCount} / {totalPlayers}";
    }

    public void SetStatus(string text)
    {
        if (statusLabel != null)
            statusLabel.text = text;
    }

    public void SetGameStatus(string text)
    {
        if (gameStatusLabel != null)
            gameStatusLabel.text = text;
    }

    public void UpdateCurrentTurn(string playerName)
    {
        if (currentTurnLabel != null)
            currentTurnLabel.text = $"Ход: {playerName}";
    }

    public void UpdateGamePhase(string phase)
    {
        if (gamePhaseLabel != null)
            gamePhaseLabel.text = phase;
    }

    public void UpdateDeckCount(int count)
    {
        if (deckCountLabel != null)
            deckCountLabel.text = count.ToString();
    }

    public void UpdateDiscardPile(string info, string claimedRank)
    {
        if (discardInfoLabel != null)
            discardInfoLabel.text = string.IsNullOrEmpty(info) ? "Пусто" : info;

        if (lastClaimedRank != null)
            lastClaimedRank.text = string.IsNullOrEmpty(claimedRank) ? "—" : $"Заявлен: {claimedRank}";
    }

    public void UpdatePlayerPanel(int playerNumber, string playerName, int cardCount, bool isActive)
    {
        if (!playerPanels.ContainsKey(playerNumber)) return;

        var panel = playerPanels[playerNumber];

        if (panel.nameLabel != null)
            panel.nameLabel.text = playerName;

        if (panel.cardCountLabel != null)
            panel.cardCountLabel.text = $"Карт: {cardCount}";

        if (panel.statusIndicator != null)
        {
            if (isActive)
                panel.statusIndicator.AddToClassList("active");
            else
                panel.statusIndicator.RemoveFromClassList("active");
        }
    }

    #endregion

    #region Управление картами

    public void ClearPlayerHand()
    {
        if (playerHandContent != null)
            playerHandContent.Clear();

        selectedCards.Clear();
        UpdateSelectedIndicator();
    }

    public void AddCardToHand(string rank, string suit)
    {
        if (playerHandContent == null) return;

        VisualElement card = CreateCardElement(rank, suit);
        playerHandContent.Add(card);

        UpdateHandTitle();
    }

    private VisualElement CreateCardElement(string rank, string suit)
    {
        VisualElement card = new VisualElement();
        card.AddToClassList("card-element");

        Label rankLabel = new Label(rank);
        rankLabel.AddToClassList("card-rank");

        Label suitLabel = new Label(GetSuitSymbol(suit));
        suitLabel.AddToClassList("card-suit");
        suitLabel.AddToClassList(GetSuitColor(suit));

        card.Add(rankLabel);
        card.Add(suitLabel);

        // Обработка клика по карте
        card.RegisterCallback<ClickEvent>(evt =>
        {
            ToggleCardSelection(card);
        });

        // Сохранение данных карты
        card.userData = new CardData { rank = rank, suit = suit };

        return card;
    }

    private void ToggleCardSelection(VisualElement card)
    {
        if (selectedCards.Contains(card))
        {
            selectedCards.Remove(card);
            card.RemoveFromClassList("selected");
        }
        else
        {
            selectedCards.Add(card);
            card.AddToClassList("selected");
        }

        UpdateSelectedIndicator();
    }

    private void ClearSelectedCards()
    {
        foreach (var card in selectedCards)
        {
            card.RemoveFromClassList("selected");
        }

        selectedCards.Clear();
        UpdateSelectedIndicator();
    }

    private void UpdateSelectedIndicator()
    {
        if (selectedCardsIndicator == null) return;

        if (selectedCards.Count > 0)
        {
            selectedCardsIndicator.RemoveFromClassList("hidden");
            if (selectedCountLabel != null)
                selectedCountLabel.text = $"Выбрано: {selectedCards.Count}";
        }
        else
        {
            selectedCardsIndicator.AddToClassList("hidden");
        }
    }

    private void UpdateHandTitle()
    {
        if (playerHandTitle != null && playerHandContent != null)
            playerHandTitle.text = $"Ваши карты ({playerHandContent.childCount})";
    }

    private string GetSuitSymbol(string suit)
    {
        switch (suit.ToLower())
        {
            case "hearts": return "♥";
            case "diamonds": return "♦";
            case "clubs": return "♣";
            case "spades": return "♠";
            default: return suit;
        }
    }

    private string GetSuitColor(string suit)
    {
        switch (suit.ToLower())
        {
            case "hearts":
            case "diamonds":
                return "red";
            case "clubs":
            case "spades":
                return "black";
            default:
                return "black";
        }
    }

    #endregion

    #region Вложенные классы

    private class PlayerPanelUI
    {
        public VisualElement panel;
        public Label nameLabel;
        public Label cardCountLabel;
        public VisualElement statusIndicator;
    }

    private class CardData
    {
        public string rank;
        public string suit;
    }

    #endregion
}