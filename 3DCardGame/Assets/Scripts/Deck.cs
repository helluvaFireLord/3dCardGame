using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Управляет колодой карт.
/// Поддерживает создание, перемешивание, раздачу и работу со сбросом.
/// </summary>
public class Deck
{
    private List<Card> cards = new List<Card>();
    private List<Card> discardPile = new List<Card>();

    /// <summary>
    /// Количество карт в колоде
    /// </summary>
    public int Count => cards.Count;

    /// <summary>
    /// Количество карт в сбросе
    /// </summary>
    public int DiscardCount => discardPile.Count;

    /// <summary>
    /// Пустая ли колода
    /// </summary>
    public bool IsEmpty => cards.Count == 0;

    /// <summary>
    /// Создает стандартную колоду из 52 карт
    /// </summary>
    public void CreateStandardDeck()
    {
        cards.Clear();

        foreach (Card.Suit suit in System.Enum.GetValues(typeof(Card.Suit)))
        {
            foreach (Card.Rank rank in System.Enum.GetValues(typeof(Card.Rank)))
            {
                cards.Add(new Card(rank, suit));
            }
        }

        Debug.Log($"[Deck] Создана стандартная колода: {cards.Count} карт");
    }

    /// <summary>
    /// Перемешивает колоду
    /// </summary>
    public void Shuffle()
    {
        for (int i = 0; i < cards.Count; i++)
        {
            Card temp = cards[i];
            int randomIndex = Random.Range(i, cards.Count);
            cards[i] = cards[randomIndex];
            cards[randomIndex] = temp;
        }

        Debug.Log($"[Deck] Колода перемешана");
    }

    /// <summary>
    /// Берет одну карту с верха колоды
    /// </summary>
    public Card DrawCard()
    {
        if (IsEmpty)
        {
            Debug.LogWarning("[Deck] Попытка взять карту из пустой колоды");
            return null;
        }

        Card card = cards[0];
        cards.RemoveAt(0);
        return card;
    }

    /// <summary>
    /// Берет несколько карт с верха колоды
    /// </summary>
    public List<Card> DrawCards(int count)
    {
        List<Card> drawnCards = new List<Card>();

        for (int i = 0; i < count && !IsEmpty; i++)
        {
            drawnCards.Add(DrawCard());
        }

        return drawnCards;
    }

    /// <summary>
    /// Добавляет карту в сброс
    /// </summary>
    public void AddToDiscard(Card card)
    {
        if (card != null)
        {
            discardPile.Add(card);
        }
    }

    /// <summary>
    /// Добавляет несколько карт в сброс
    /// </summary>
    public void AddToDiscard(List<Card> cards)
    {
        if (cards != null)
        {
            discardPile.AddRange(cards);
        }
    }

    /// <summary>
    /// Возвращает все карты из сброса в колоду и перемешивает
    /// </summary>
    public void RecycleDiscard()
    {
        if (discardPile.Count > 0)
        {
            cards.AddRange(discardPile);
            discardPile.Clear();
            Shuffle();

            Debug.Log($"[Deck] Сброс возвращен в колоду: {cards.Count} карт");
        }
    }

    /// <summary>
    /// Очищает сброс
    /// </summary>
    public void ClearDiscard()
    {
        discardPile.Clear();
    }

    /// <summary>
    /// Получает последнюю карту из сброса без удаления
    /// </summary>
    public Card PeekDiscard()
    {
        if (discardPile.Count > 0)
            return discardPile[discardPile.Count - 1];

        return null;
    }

    /// <summary>
    /// Получает все карты из сброса
    /// </summary>
    public List<Card> GetDiscardPile()
    {
        return new List<Card>(discardPile);
    }

    /// <summary>
    /// Забирает все карты из сброса (передает игроку)
    /// </summary>
    public List<Card> TakeDiscardPile()
    {
        List<Card> pile = new List<Card>(discardPile);
        discardPile.Clear();

        Debug.Log($"[Deck] Сброс забран: {pile.Count} карт");
        return pile;
    }

    /// <summary>
    /// Сброс информации о колоде
    /// </summary>
    public void Reset()
    {
        cards.Clear();
        discardPile.Clear();
    }

    /// <summary>
    /// Получает информацию о состоянии колоды
    /// </summary>
    public string GetDeckInfo()
    {
        return $"Колода: {cards.Count} карт, Сброс: {discardPile.Count} карт";
    }
}