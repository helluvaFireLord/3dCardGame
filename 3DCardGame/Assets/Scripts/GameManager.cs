using System.Collections.Generic;
using UnityEngine;
using Photon.Pun;

/// <summary>
/// Управляет игровой логикой, состоянием игры и правилами.
/// Синхронизирует состояние между игроками через Photon.
/// </summary>
public class GameManager : MonoBehaviourPunCallbacks
{
    [Header("Ссылки")]
    [SerializeField] private MenuController menuController;

    // Игровое состояние
    private Deck deck;
    private Dictionary<int, PlayerHand> playerHands = new Dictionary<int, PlayerHand>();
    private int currentPlayerIndex = 1;
    private string lastClaimedRank = "";
    private int lastPlayedCount = 0;

    public enum GamePhase
    {
        WaitingForPlayers,
        Shuffling,
        Dealing,
        Playing,
        Challenge,
        GameOver
    }

    private GamePhase currentPhase = GamePhase.WaitingForPlayers;

    #region Unity Lifecycle

    private void Awake()
    {
        deck = new Deck();
    }

    #endregion

    #region Инициализация игры

    /// <summary>
    /// Инициализирует новую игру
    /// </summary>
    public void InitializeGame(int playerCount)
    {
        Debug.Log($"[GameManager] Инициализация игры для {playerCount} игроков");

        // Создание и перемешивание колоды
        deck.Reset();
        deck.CreateStandardDeck();
        deck.Shuffle();

        // Инициализация рук игроков
        playerHands.Clear();
        for (int i = 1; i <= playerCount; i++)
        {
            playerHands[i] = new PlayerHand();
        }

        currentPlayerIndex = 1;
        currentPhase = GamePhase.Dealing;

        // Раздача карт
        DealCardsToPlayers(playerCount);
    }

    /// <summary>
    /// Раздает карты всем игрокам
    /// </summary>
    private void DealCardsToPlayers(int playerCount)
    {
        int cardsPerPlayer = Mathf.FloorToInt(52f / playerCount);

        for (int i = 1; i <= playerCount; i++)
        {
            List<Card> cards = deck.DrawCards(cardsPerPlayer);
            playerHands[i].AddCards(cards);

            Debug.Log($"[GameManager] Игроку {i} роздано {cards.Count} карт");
        }

        currentPhase = GamePhase.Playing;

        // Обновление UI для локального игрока
        UpdateLocalPlayerUI();
    }

    #endregion

    #region Игровые действия

    /// <summary>
    /// Игрок сбрасывает карты
    /// </summary>
    public bool PlayCards(int playerIndex, List<int> cardIndices, string claimedRank)
    {
        if (currentPhase != GamePhase.Playing)
        {
            Debug.LogWarning("[GameManager] Невозможно сыграть карты вне фазы игры");
            return false;
        }

        if (playerIndex != currentPlayerIndex)
        {
            Debug.LogWarning($"[GameManager] Не ход игрока {playerIndex}");
            return false;
        }

        if (!playerHands.ContainsKey(playerIndex))
        {
            Debug.LogError($"[GameManager] Игрок {playerIndex} не найден");
            return false;
        }

        PlayerHand hand = playerHands[playerIndex];

        // Проверяем что у игрока есть все выбранные карты
        if (cardIndices.Count == 0 || cardIndices.Count > hand.CardCount)
        {
            Debug.LogWarning("[GameManager] Некорректное количество карт");
            return false;
        }

        // Удаляем карты из руки и добавляем в сброс
        List<Card> playedCards = hand.RemoveCards(cardIndices);
        deck.AddToDiscard(playedCards);

        // Сохраняем информацию о ходе
        lastClaimedRank = claimedRank;
        lastPlayedCount = playedCards.Count;

        Debug.Log($"[GameManager] Игрок {playerIndex} сбросил {playedCards.Count} карт(ы) номинала {claimedRank}");

        // Проверка победы
        if (hand.CardCount == 0)
        {
            OnPlayerWon(playerIndex);
            return true;
        }

        // Переход хода
        NextTurn();

        return true;
    }

    /// <summary>
    /// Игрок берет карту из колоды
    /// </summary>
    public bool DrawCard(int playerIndex)
    {
        if (!playerHands.ContainsKey(playerIndex))
        {
            Debug.LogError($"[GameManager] Игрок {playerIndex} не найден");
            return false;
        }

        if (deck.IsEmpty)
        {
            // Если колода пуста, возвращаем сброс обратно
            deck.RecycleDiscard();
        }

        if (deck.IsEmpty)
        {
            Debug.LogWarning("[GameManager] Колода пуста, невозможно взять карту");
            return false;
        }

        Card card = deck.DrawCard();
        playerHands[playerIndex].AddCard(card);

        Debug.Log($"[GameManager] Игрок {playerIndex} взял карту: {card}");

        // Обновление UI если это локальный игрок
        if (playerIndex == 1) // Предполагаем что локальный игрок всегда 1
        {
            UpdateLocalPlayerUI();
        }

        return true;
    }

    /// <summary>
    /// Проверка хода (вызов "Не верю")
    /// </summary>
    public void ChallengePlay(int challengerIndex)
    {
        if (string.IsNullOrEmpty(lastClaimedRank) || lastPlayedCount == 0)
        {
            Debug.LogWarning("[GameManager] Нет хода для проверки");
            return;
        }

        currentPhase = GamePhase.Challenge;

        // Получаем последние сброшенные карты
        List<Card> discardedCards = deck.GetDiscardPile();
        int cardsToCheck = Mathf.Min(lastPlayedCount, discardedCards.Count);

        // Проверяем последние сброшенные карты
        bool allMatch = true;
        for (int i = discardedCards.Count - cardsToCheck; i < discardedCards.Count; i++)
        {
            if (!discardedCards[i].MatchesRank(lastClaimedRank))
            {
                allMatch = false;
                break;
            }
        }

        int previousPlayer = GetPreviousPlayerIndex();

        if (allMatch)
        {
            // Игрок был честен - проверяющий берет сброс
            Debug.Log($"[GameManager] Проверка: игрок {previousPlayer} был честен!");

            List<Card> pile = deck.TakeDiscardPile();
            playerHands[challengerIndex].AddCards(pile);

            if (menuController != null)
                menuController.SetGameStatus($"Игрок {previousPlayer} был честен! Проверяющий берет {pile.Count} карт.");
        }
        else
        {
            // Игрок блефовал - блефующий берет сброс
            Debug.Log($"[GameManager] Проверка: игрок {previousPlayer} блефовал!");

            List<Card> pile = deck.TakeDiscardPile();
            playerHands[previousPlayer].AddCards(pile);

            if (menuController != null)
                menuController.SetGameStatus($"Игрок {previousPlayer} блефовал! Берет {pile.Count} карт.");
        }

        // Сброс информации о последнем ходе
        lastClaimedRank = "";
        lastPlayedCount = 0;

        // Возврат к игре
        currentPhase = GamePhase.Playing;

        UpdateLocalPlayerUI();
    }

    /// <summary>
    /// Пропуск проверки (согласие с ходом)
    /// </summary>
    public void PassChallenge()
    {
        Debug.Log("[GameManager] Ход принят без проверки");
        // Ничего не делаем, ход уже перешел
    }

    #endregion

    #region Управление ходами

    /// <summary>
    /// Переход хода к следующему игроку
    /// </summary>
    private void NextTurn()
    {
        do
        {
            currentPlayerIndex++;
            if (currentPlayerIndex > playerHands.Count)
                currentPlayerIndex = 1;

            // Пропускаем игроков без карт
        } while (playerHands[currentPlayerIndex].CardCount == 0);

        Debug.Log($"[GameManager] Ход перешел к игроку {currentPlayerIndex}");

        if (menuController != null)
            menuController.UpdateCurrentTurn($"Игрок {currentPlayerIndex}");
    }

    /// <summary>
    /// Получает индекс предыдущего игрока
    /// </summary>
    private int GetPreviousPlayerIndex()
    {
        int prev = currentPlayerIndex - 1;
        if (prev < 1) prev = playerHands.Count;
        return prev;
    }

    #endregion

    #region Победа и окончание игры

    /// <summary>
    /// Обработка победы игрока
    /// </summary>
    private void OnPlayerWon(int playerIndex)
    {
        currentPhase = GamePhase.GameOver;

        Debug.Log($"[GameManager] ========== ПОБЕДА ИГРОКА {playerIndex} ==========");

        if (menuController != null)
        {
            menuController.SetGameStatus($"🎉 Игрок {playerIndex} победил!");
            menuController.UpdateGamePhase("Игра окончена");
        }
    }

    /// <summary>
    /// Перезапуск игры
    /// </summary>
    public void RestartGame()
    {
        if (PhotonNetwork.IsMasterClient)
        {
            InitializeGame(PhotonNetwork.CurrentRoom.PlayerCount);
        }
    }

    #endregion

    #region Обновление UI

    /// <summary>
    /// Обновляет UI локального игрока
    /// </summary>
    private void UpdateLocalPlayerUI()
    {
        if (menuController == null || !playerHands.ContainsKey(1)) return;

        menuController.ClearPlayerHand();

        PlayerHand localHand = playerHands[1];
        foreach (Card card in localHand.GetCards())
        {
            menuController.AddCardToHand(card.GetRankString(), card.GetSuitName());
        }

        // Обновление счетчиков
        menuController.UpdateDeckCount(deck.Count);

        string discardInfo = deck.DiscardCount > 0 ? $"Карт: {deck.DiscardCount}" : "";
        menuController.UpdateDiscardPile(discardInfo, lastClaimedRank);
    }

    /// <summary>
    /// Получает информацию о состоянии игры
    /// </summary>
    public string GetGameStateInfo()
    {
        return $"Фаза: {currentPhase}, Ход: Игрок {currentPlayerIndex}, {deck.GetDeckInfo()}";
    }

    #endregion

    #region Вложенные классы

    /// <summary>
    /// Рука игрока
    /// </summary>
    private class PlayerHand
    {
        private List<Card> cards = new List<Card>();

        public int CardCount => cards.Count;

        public void AddCard(Card card)
        {
            if (card != null)
                cards.Add(card);
        }

        public void AddCards(List<Card> newCards)
        {
            if (newCards != null)
                cards.AddRange(newCards);
        }

        public List<Card> RemoveCards(List<int> indices)
        {
            List<Card> removed = new List<Card>();

            // Сортируем индексы в обратном порядке чтобы избежать сдвига
            indices.Sort((a, b) => b.CompareTo(a));

            foreach (int index in indices)
            {
                if (index >= 0 && index < cards.Count)
                {
                    removed.Add(cards[index]);
                    cards.RemoveAt(index);
                }
            }

            return removed;
        }

        public List<Card> GetCards()
        {
            return new List<Card>(cards);
        }

        public Card GetCard(int index)
        {
            if (index >= 0 && index < cards.Count)
                return cards[index];
            return null;
        }
    }

    #endregion
}