using System.Collections.Generic;
using UnityEngine;

public enum Suit { Acorns, Leaves, Hearts, Bells } // Желуди, Листья, Сердца, Бубенцы
public enum Rank { Jack = 2, Queen = 3, King = 4, Ten = 10, Ace = 11 }

[System.Serializable]
public class Card
{
    public Suit suit;
    public Rank rank;
    public int bonusPoints = 0; // Постоянный бонус очков (крап)

    public Card(Suit suit, Rank rank, int bonus = 0)
    {
        this.suit = suit;
        this.rank = rank;
        this.bonusPoints = bonus;
    }

    public int GetPoints() => (int)rank + bonusPoints;
    public int GetPower() => (int)rank;

    public override string ToString()
    {
        string bonusStr = (bonusPoints != 0) ? $" +{bonusPoints}" : "";
        return $"{rank} of {suit}{bonusStr} ({GetPoints()} pts)";
    }
}

public class Deck
{
    private List<Card> cards = new List<Card>();

    public int Count => cards.Count;

    public void BuildStandardDeck()
    {
        cards.Clear();
        foreach (Suit s in System.Enum.GetValues(typeof(Suit)))
        {
            foreach (Rank r in System.Enum.GetValues(typeof(Rank)))
            {
                cards.Add(new Card(s, r));
            }
        }
    }

    // Загружаем текущую прокачанную колоду игрока в раздачу
    public void LoadFromList(List<Card> masterList)
    {
        cards.Clear();
        foreach (Card c in masterList)
        {
            cards.Add(c);
        }
    }

    public void Shuffle()
    {
        for (int i = cards.Count - 1; i > 0; i--)
        {
            int rnd = Random.Range(0, i + 1);
            Card temp = cards[i];
            cards[i] = cards[rnd];
            cards[rnd] = temp;
        }
    }

    public Card Draw()
    {
        if (cards.Count == 0) return null;
        Card top = cards[0];
        cards.RemoveAt(0);
        return top;
    }

    public Card PeekBottom() => cards.Count != 0 ? cards[cards.Count - 1] : null;
}
