using System.Collections.Generic;
using UnityEngine;

public enum Suit { Acorns, Leaves, Hearts, Bells } // Желуди, Листья, Сердца, Бубенцы
public enum Rank { Jack = 2, Queen = 3, King = 4, Ten = 10, Ace = 11 } // Значение = базовые очки

[System.Serializable]
public class Card
{
    public Suit suit;
    public Rank rank;
    public int bonusPoints = 0; // Задел под модификаторы в духе Balatro (крапленые карты и т.д.)

    public Card(Suit suit, Rank rank)
    {
        this.suit = suit;
        this.rank = rank;
    }

    public int GetPoints() => (int)rank + bonusPoints;

    // В "Шестидесяти шести" старшинство совпадает с очками (Туз=11 > Десятка=10 > Король=4...)
    public int GetPower() => (int)rank;

    public override string ToString() => $"{rank} of {suit} ({GetPoints()} pts)";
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

    public Card PeekBottom() => cards.Count > 0 ? cards[cards.Count - 1] : null;
}
