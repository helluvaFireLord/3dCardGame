using System;

/// <summary>
/// Представляет игральную карту.
/// </summary>
[Serializable]
public class Card
{
    public enum Rank
    {
        Two = 2,
        Three = 3,
        Four = 4,
        Five = 5,
        Six = 6,
        Seven = 7,
        Eight = 8,
        Nine = 9,
        Ten = 10,
        Jack = 11,
        Queen = 12,
        King = 13,
        Ace = 14
    }

    public enum Suit
    {
        Hearts,    // Червы
        Diamonds,  // Бубны
        Clubs,     // Трефы
        Spades     // Пики
    }

    public Rank rank;
    public Suit suit;

    public Card(Rank rank, Suit suit)
    {
        this.rank = rank;
        this.suit = suit;
    }

    /// <summary>
    /// Возвращает строковое представление ранга
    /// </summary>
    public string GetRankString()
    {
        switch (rank)
        {
            case Rank.Jack: return "J";
            case Rank.Queen: return "Q";
            case Rank.King: return "K";
            case Rank.Ace: return "A";
            default: return ((int)rank).ToString();
        }
    }

    /// <summary>
    /// Возвращает символ масти
    /// </summary>
    public string GetSuitSymbol()
    {
        switch (suit)
        {
            case Suit.Hearts: return "♥";
            case Suit.Diamonds: return "♦";
            case Suit.Clubs: return "♣";
            case Suit.Spades: return "♠";
            default: return "";
        }
    }

    /// <summary>
    /// Возвращает название масти на английском (для UI)
    /// </summary>
    public string GetSuitName()
    {
        return suit.ToString().ToLower();
    }

    /// <summary>
    /// Возвращает цвет карты (true = красная, false = черная)
    /// </summary>
    public bool IsRed()
    {
        return suit == Suit.Hearts || suit == Suit.Diamonds;
    }

    /// <summary>
    /// Проверяет совпадение ранга с заявленным
    /// </summary>
    public bool MatchesRank(string claimedRank)
    {
        return GetRankString() == claimedRank;
    }

    /// <summary>
    /// Возвращает полное строковое представление карты
    /// </summary>
    public override string ToString()
    {
        return $"{GetRankString()}{GetSuitSymbol()}";
    }

    /// <summary>
    /// Создает карту из строкового представления ранга и масти
    /// </summary>
    public static Card FromStrings(string rankStr, string suitStr)
    {
        Rank rank = ParseRank(rankStr);
        Suit suit = ParseSuit(suitStr);
        return new Card(rank, suit);
    }

    /// <summary>
    /// Парсит ранг из строки
    /// </summary>
    private static Rank ParseRank(string rankStr)
    {
        switch (rankStr.ToUpper())
        {
            case "2": return Rank.Two;
            case "3": return Rank.Three;
            case "4": return Rank.Four;
            case "5": return Rank.Five;
            case "6": return Rank.Six;
            case "7": return Rank.Seven;
            case "8": return Rank.Eight;
            case "9": return Rank.Nine;
            case "10": return Rank.Ten;
            case "J": return Rank.Jack;
            case "Q": return Rank.Queen;
            case "K": return Rank.King;
            case "A": return Rank.Ace;
            default: return Rank.Two;
        }
    }

    /// <summary>
    /// Парсит масть из строки
    /// </summary>
    private static Suit ParseSuit(string suitStr)
    {
        switch (suitStr.ToLower())
        {
            case "hearts": return Suit.Hearts;
            case "diamonds": return Suit.Diamonds;
            case "clubs": return Suit.Clubs;
            case "spades": return Suit.Spades;
            default: return Suit.Hearts;
        }
    }
}