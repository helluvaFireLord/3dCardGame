using UnityEngine;
using Photon.Pun;
using Photon.Realtime;
using System.Collections.Generic;
using ExitGames.Client.Photon;

/// <summary>
/// Менеджер сетевой логики игры с использованием Photon PUN 2.
/// Управляет подключением, синхронизацией состояния и игровыми действиями.
/// </summary>
public class UIManager : MonoBehaviourPunCallbacks
{
    [Header("Ссылки")]
    [SerializeField] private MenuController menuController;

    [Header("Настройки комнаты")]
    [SerializeField] private string roomName = "GameRoom";
    [SerializeField] private byte maxPlayers = 4;

    [Header("Игровое состояние")]
    [SerializeField] private int currentPlayerTurn = 1;
    [SerializeField] private string currentGamePhase = "WaitingForPlayers";

    // Локальное состояние
    private bool isLocalPlayerReady = false;
    private Dictionary<int, bool> playerReadyStatus = new Dictionary<int, bool>();
    private Dictionary<int, int> playerCardCounts = new Dictionary<int, int>();

    // Игровые данные
    private int deckCount = 52;
    private string lastClaimedRank = "";
    private int discardPileCount = 0;

    #region Unity Lifecycle

    private void Start()
    {
        ConnectToPhoton();
    }

    #endregion

    #region Подключение к Photon

    private void ConnectToPhoton()
    {
        if (!PhotonNetwork.IsConnected)
        {
            PhotonNetwork.ConnectUsingSettings();
            PhotonNetwork.GameVersion = "1.0";

            UpdateMenuStatus("Подключение к серверу...");
            Debug.Log("[UIManager] Инициализация подключения к Photon");
        }
        else
        {
            UpdateMenuStatus("Подключен к серверу");
            Debug.Log("[UIManager] Уже подключен к Photon");
        }
    }

    #endregion

    #region Photon Callbacks - Подключение

    public override void OnConnectedToMaster()
    {
        Debug.Log("[UIManager] Успешное подключение к Master Server");

        if (menuController != null)
        {
            menuController.SetConnectionStatus("Подключено ✓");
            menuController.SetStatus("Готов к созданию/присоединению к комнате");
        }

        PhotonNetwork.NickName = $"Игрок_{Random.Range(1000, 9999)}";
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        Debug.LogWarning($"[UIManager] Отключение от сервера: {cause}");

        if (menuController != null)
        {
            menuController.SetConnectionStatus($"Отключено: {cause}");
            menuController.SetStatus("Попытка переподключения...");
        }

        // Попытка переподключения
        Invoke(nameof(ConnectToPhoton), 3f);
    }

    #endregion

    #region Photon Callbacks - Комната

    public override void OnCreatedRoom()
    {
        Debug.Log($"[UIManager] Комната создана: {PhotonNetwork.CurrentRoom.Name}");
        UpdateMenuStatus("Комната создана успешно");
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        Debug.LogError($"[UIManager] Ошибка создания комнаты [{returnCode}]: {message}");
        UpdateMenuStatus($"Не удалось создать комнату: {message}");
    }

    public override void OnJoinedRoom()
    {
        Room room = PhotonNetwork.CurrentRoom;
        Debug.Log($"[UIManager] Присоединение к комнате: {room.Name}");
        Debug.Log($"[UIManager] Игроков в комнате: {room.PlayerCount}/{room.MaxPlayers}");

        if (menuController != null)
        {
            menuController.SetRoomInfo(room.Name, room.PlayerCount, room.MaxPlayers);
            menuController.SetStatus("Нажмите 'Готов' когда будете готовы");
            UpdateReadyStatusUI();
        }

        // Инициализация локального игрока
        InitializeLocalPlayer();
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        Debug.LogWarning($"[UIManager] Не удалось присоединиться [{returnCode}]: {message}");
        UpdateMenuStatus($"Комната не найдена, создаем новую...");

        // Создаем комнату если не удалось присоединиться
        CreatePhotonRoom();
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        Debug.Log($"[UIManager] Новый игрок: {newPlayer.NickName} (ID: {newPlayer.ActorNumber})");

        if (menuController != null)
        {
            Room room = PhotonNetwork.CurrentRoom;
            menuController.SetRoomInfo(room.Name, room.PlayerCount, room.MaxPlayers);
            menuController.SetStatus($"{newPlayer.NickName} присоединился");
        }

        UpdateReadyStatusUI();
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        Debug.Log($"[UIManager] Игрок покинул комнату: {otherPlayer.NickName}");

        // Удаляем из словаря готовности
        if (playerReadyStatus.ContainsKey(otherPlayer.ActorNumber))
            playerReadyStatus.Remove(otherPlayer.ActorNumber);

        if (menuController != null)
        {
            Room room = PhotonNetwork.CurrentRoom;
            menuController.SetRoomInfo(room.Name, room.PlayerCount, room.MaxPlayers);
            menuController.SetStatus($"{otherPlayer.NickName} вышел из комнаты");
        }

        UpdateReadyStatusUI();
    }

    public override void OnPlayerPropertiesUpdate(Player targetPlayer, Hashtable changedProps)
    {
        // Обработка изменения готовности игрока
        if (changedProps.ContainsKey("IsReady"))
        {
            bool isReady = (bool)changedProps["IsReady"];
            playerReadyStatus[targetPlayer.ActorNumber] = isReady;

            Debug.Log($"[UIManager] Игрок {targetPlayer.NickName} готовность: {isReady}");

            UpdateReadyStatusUI();
            CheckGameStartConditions();
        }
    }

    #endregion

    #region Управление комнатой

    public void CreatePhotonRoom()
    {
        if (!PhotonNetwork.IsConnectedAndReady)
        {
            Debug.LogError("[UIManager] Не подключен к Photon");
            UpdateMenuStatus("Ошибка: нет подключения к серверу");
            return;
        }

        RoomOptions roomOptions = new RoomOptions
        {
            MaxPlayers = maxPlayers,
            IsVisible = true,
            IsOpen = true,
            PublishUserId = true
        };

        PhotonNetwork.CreateRoom(roomName, roomOptions, TypedLobby.Default);
        UpdateMenuStatus("Создание комнаты...");

        Debug.Log($"[UIManager] Создание комнаты '{roomName}' (макс. игроков: {maxPlayers})");
    }

    public void JoinOrCreateRoom()
    {
        if (!PhotonNetwork.IsConnectedAndReady)
        {
            Debug.LogError("[UIManager] Не подключен к Photon");
            UpdateMenuStatus("Ошибка: нет подключения к серверу");
            return;
        }

        RoomOptions roomOptions = new RoomOptions
        {
            MaxPlayers = maxPlayers,
            IsVisible = true,
            IsOpen = true
        };

        PhotonNetwork.JoinOrCreateRoom(roomName, roomOptions, TypedLobby.Default);
        UpdateMenuStatus("Поиск комнаты...");

        Debug.Log($"[UIManager] Попытка присоединения к '{roomName}'");
    }

    #endregion

    #region Управление готовностью

    private void InitializeLocalPlayer()
    {
        isLocalPlayerReady = false;
        playerReadyStatus[PhotonNetwork.LocalPlayer.ActorNumber] = false;

        Hashtable props = new Hashtable
        {
            { "IsReady", false },
            { "CardCount", 0 }
        };
        PhotonNetwork.LocalPlayer.SetCustomProperties(props);
    }

    public void SetLocalReady(bool ready)
    {
        if (!PhotonNetwork.InRoom)
        {
            Debug.LogError("[UIManager] Не в комнате");
            return;
        }

        isLocalPlayerReady = ready;
        playerReadyStatus[PhotonNetwork.LocalPlayer.ActorNumber] = ready;

        Hashtable props = new Hashtable { { "IsReady", ready } };
        PhotonNetwork.LocalPlayer.SetCustomProperties(props);

        Debug.Log($"[UIManager] Локальный игрок готов: {ready}");

        UpdateReadyStatusUI();
        CheckGameStartConditions();
    }

    private void UpdateReadyStatusUI()
    {
        if (!PhotonNetwork.InRoom || menuController == null) return;

        int readyCount = 0;
        int totalPlayers = PhotonNetwork.CurrentRoom.PlayerCount;

        foreach (Player player in PhotonNetwork.PlayerList)
        {
            if (player.CustomProperties.TryGetValue("IsReady", out object isReadyObj))
            {
                if (isReadyObj is bool isReady && isReady)
                    readyCount++;
            }
        }

        menuController.UpdateReadyStatus(readyCount, totalPlayers);

        Debug.Log($"[UIManager] Статус готовности: {readyCount}/{totalPlayers}");
    }

    private void CheckGameStartConditions()
    {
        if (!PhotonNetwork.InRoom || !PhotonNetwork.IsMasterClient) return;

        int playerCount = PhotonNetwork.CurrentRoom.PlayerCount;

        // Проверяем: минимум 2 игрока, все готовы
        if (playerCount >= 2)
        {
            bool allReady = true;
            foreach (Player player in PhotonNetwork.PlayerList)
            {
                if (!player.CustomProperties.TryGetValue("IsReady", out object isReadyObj) ||
                    !(isReadyObj is bool isReady) || !isReady)
                {
                    allReady = false;
                    break;
                }
            }

            if (allReady)
            {
                Debug.Log("[UIManager] Все игроки готовы! Запуск игры...");
                photonView.RPC("RPC_StartGame", RpcTarget.All);
            }
        }
    }

    #endregion

    #region RPC - Управление игрой

    [PunRPC]
    private void RPC_StartGame()
    {
        Debug.Log("[UIManager] =============== ИГРА НАЧАЛАСЬ ===============");

        currentGamePhase = "Dealing";

        if (menuController != null)
        {
            menuController.HideMenuShowGame();
            menuController.SetGameStatus("Игра началась!");
            menuController.UpdateGamePhase("Раздача карт");
        }

        // Инициализация игровых данных
        InitializeGameData();

        // Автоматическая раздача карт
        if (PhotonNetwork.IsMasterClient)
        {
            Invoke(nameof(AutoDealCards), 1f);
        }
    }

    private void InitializeGameData()
    {
        // Обновление панелей игроков
        int playerIndex = 2;
        foreach (Player player in PhotonNetwork.PlayerList)
        {
            if (player != PhotonNetwork.LocalPlayer && menuController != null)
            {
                bool isCurrentTurn = (playerIndex == currentPlayerTurn);
                menuController.UpdatePlayerPanel(playerIndex, player.NickName, 0, isCurrentTurn);
                playerIndex++;
            }
        }

        // Обновление UI
        if (menuController != null)
        {
            menuController.UpdateDeckCount(52);
            menuController.UpdateDiscardPile("", "");
            menuController.UpdateCurrentTurn("Игрок 1");
        }
    }

    private void AutoDealCards()
    {
        photonView.RPC("RPC_DealCards", RpcTarget.All);
    }

    #endregion

    #region RPC - Игровые действия

    public void ShuffleDeck()
    {
        if (!PhotonNetwork.InRoom) return;

        if (PhotonNetwork.IsMasterClient)
        {
            photonView.RPC("RPC_ShuffleDeck", RpcTarget.All);
        }
        else
        {
            Debug.Log("[UIManager] Только мастер может перемешивать колоду");
        }
    }

    [PunRPC]
    private void RPC_ShuffleDeck()
    {
        Debug.Log("[UIManager] RPC: Колода перемешана");

        if (menuController != null)
        {
            menuController.SetGameStatus("Колода перемешана");
        }
    }

    public void DealCards()
    {
        if (!PhotonNetwork.InRoom) return;

        if (PhotonNetwork.IsMasterClient)
        {
            photonView.RPC("RPC_DealCards", RpcTarget.All);
        }
    }

    [PunRPC]
    private void RPC_DealCards()
    {
        Debug.Log("[UIManager] RPC: Раздача карт");

        currentGamePhase = "Playing";

        if (menuController != null)
        {
            menuController.ClearPlayerHand();
            menuController.UpdateGamePhase("Игра идет");

            // Раздаем тестовые карты (в реальной игре будет логика колоды)
            string[] suits = { "hearts", "diamonds", "clubs", "spades" };
            string[] ranks = { "7", "8", "9", "10", "J", "Q", "K", "A" };

            for (int i = 0; i < 5; i++)
            {
                string suit = suits[Random.Range(0, suits.Length)];
                string rank = ranks[Random.Range(0, ranks.Length)];
                menuController.AddCardToHand(rank, suit);
            }

            menuController.SetGameStatus("Карты розданы. Ваш ход!");
        }

        // Обновление счетчика колоды
        deckCount = 52 - (PhotonNetwork.CurrentRoom.PlayerCount * 5);
        if (menuController != null)
            menuController.UpdateDeckCount(deckCount);
    }

    public void DrawCard()
    {
        if (!PhotonNetwork.InRoom) return;

        int actorNumber = PhotonNetwork.LocalPlayer.ActorNumber;
        photonView.RPC("RPC_DrawCard", RpcTarget.All, actorNumber);
    }

    [PunRPC]
    private void RPC_DrawCard(int actorNumber)
    {
        Debug.Log($"[UIManager] RPC: Игрок {actorNumber} взял карту");

        if (actorNumber == PhotonNetwork.LocalPlayer.ActorNumber && menuController != null)
        {
            // Добавляем случайную карту
            string[] suits = { "hearts", "diamonds", "clubs", "spades" };
            string[] ranks = { "2", "3", "4", "5", "6", "7", "8", "9", "10", "J", "Q", "K", "A" };

            string suit = suits[Random.Range(0, suits.Length)];
            string rank = ranks[Random.Range(0, ranks.Length)];

            menuController.AddCardToHand(rank, suit);
            menuController.SetGameStatus("Вы взяли карту из колоды");
        }

        // Обновление счетчика колоды
        deckCount--;
        if (menuController != null)
            menuController.UpdateDeckCount(deckCount);
    }

    public void PlayCards(string claimedRank, List<int> cardIndices)
    {
        if (!PhotonNetwork.InRoom || cardIndices.Count == 0) return;

        int actorNumber = PhotonNetwork.LocalPlayer.ActorNumber;
        int cardCount = cardIndices.Count;

        photonView.RPC("RPC_PlayCards", RpcTarget.All, actorNumber, claimedRank, cardCount);
    }

    [PunRPC]
    private void RPC_PlayCards(int actorNumber, string claimedRank, int cardCount)
    {
        Debug.Log($"[UIManager] RPC: Игрок {actorNumber} сбросил {cardCount} карт(ы) номинала {claimedRank}");

        lastClaimedRank = claimedRank;
        discardPileCount += cardCount;

        if (menuController != null)
        {
            menuController.UpdateDiscardPile($"Карт: {discardPileCount}", claimedRank);

            if (actorNumber == PhotonNetwork.LocalPlayer.ActorNumber)
            {
                menuController.SetGameStatus($"Вы сбросили {cardCount} карт(ы) номинала {claimedRank}");
            }
            else
            {
                menuController.SetGameStatus($"Игрок {actorNumber} сбросил {cardCount} {claimedRank}");
            }
        }

        // Переход хода к следующему игроку
        NextTurn();
    }

    public void Challenge()
    {
        if (!PhotonNetwork.InRoom) return;

        int actorNumber = PhotonNetwork.LocalPlayer.ActorNumber;
        photonView.RPC("RPC_Challenge", RpcTarget.All, actorNumber);
    }

    [PunRPC]
    private void RPC_Challenge(int actorNumber)
    {
        Debug.Log($"[UIManager] RPC: Игрок {actorNumber} не верит!");

        if (menuController != null)
        {
            menuController.SetGameStatus($"Игрок {actorNumber} проверяет последний ход!");

            // Здесь должна быть логика проверки карт
            // Пока просто показываем результат
            Invoke(nameof(ShowChallengeResult), 2f);
        }
    }

    private void ShowChallengeResult()
    {
        if (menuController != null)
        {
            bool truthful = Random.value > 0.5f; // Случайный результат для демонстрации

            if (truthful)
            {
                menuController.SetGameStatus("Проверка: игрок был честен! Проверяющий берет колоду.");
            }
            else
            {
                menuController.SetGameStatus("Проверка: игрок блефовал! Блефующий берет колоду.");
            }
        }
    }

    public void Pass()
    {
        if (!PhotonNetwork.InRoom) return;

        int actorNumber = PhotonNetwork.LocalPlayer.ActorNumber;
        photonView.RPC("RPC_Pass", RpcTarget.All, actorNumber);
    }

    [PunRPC]
    private void RPC_Pass(int actorNumber)
    {
        Debug.Log($"[UIManager] RPC: Игрок {actorNumber} верит");

        if (menuController != null)
        {
            menuController.SetGameStatus($"Игрок {actorNumber} принимает ход");
        }

        NextTurn();
    }

    #endregion

    #region Управление ходами

    private void NextTurn()
    {
        if (!PhotonNetwork.IsMasterClient) return;

        currentPlayerTurn++;
        if (currentPlayerTurn > PhotonNetwork.CurrentRoom.PlayerCount)
            currentPlayerTurn = 1;

        photonView.RPC("RPC_UpdateTurn", RpcTarget.All, currentPlayerTurn);
    }

    [PunRPC]
    private void RPC_UpdateTurn(int playerTurn)
    {
        currentPlayerTurn = playerTurn;

        if (menuController != null)
        {
            menuController.UpdateCurrentTurn($"Игрок {playerTurn}");

            // Обновление индикаторов активности
            for (int i = 2; i <= 4; i++)
            {
                if (playerCardCounts.ContainsKey(i))
                {
                    bool isActive = (i == currentPlayerTurn);
                    menuController.UpdatePlayerPanel(i, $"Игрок {i}", playerCardCounts[i], isActive);
                }
            }
        }

        Debug.Log($"[UIManager] Ход перешел к Игроку {playerTurn}");
    }

    #endregion

    #region Переключение локальных игроков (отладка)

    public void OnSwitchLocalPlayer(int direction)
    {
        Debug.Log($"[UIManager] Переключение локального игрока: направление {direction}");

        // Логика переключения представления
        // В реальной игре это только для отладки
    }

    #endregion

    #region Вспомогательные методы

    private void UpdateMenuStatus(string status)
    {
        if (menuController != null)
            menuController.SetStatus(status);
    }

    #endregion
}