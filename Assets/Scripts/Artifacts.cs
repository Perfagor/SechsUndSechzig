using System.Collections.Generic;
using UnityEngine;

public abstract class Artifact
{
    public string artifactName;
    public string description;

    public abstract int ModifyTrickScore(int currentScore, Card playerCard, Card enemyCard, Suit trumpSuit);

    public static List<Artifact> GetAllAvailableArtifacts()
    {
        return new List<Artifact>
        {
            new RustyToken(),
            new GildedToken(),
            new SmokedToken(),
            new SilverToken(),
            new BentToken(),
            new DoubleToken(),
            new ScorchedToken(),
            new BloodiedToken(),
            new TrenchLighterTool(),
            new ChemicalPencilTool(),
            new QuartermasterStampTool(Suit.Hearts),
            new QuartermasterStampTool(Suit.Bells)

        };
    }
}

// 1. Бывший "Треснувший компас"
public class RustyToken : Artifact
{
    public RustyToken()
    {
        artifactName = "Ржавый жетон";
        description = "+15 очков, если ваша карта козырная";
    }

    public override int ModifyTrickScore(int currentScore, Card playerCard, Card enemyCard, Suit trumpSuit)
    {
        return (playerCard.suit == trumpSuit) ? currentScore + 15 : currentScore;
    }
}

// 2. Бывший "Офицерский монокль"
public class GildedToken : Artifact
{
    public GildedToken()
    {
        artifactName = "Позолоченный жетон";
        description = "x2 к очкам, если вы победили Тузом или Десяткой";
    }

    public override int ModifyTrickScore(int currentScore, Card playerCard, Card enemyCard, Suit trumpSuit)
    {
        return (playerCard.rank == Rank.Ace || playerCard.rank == Rank.Ten) ? currentScore * 2 : currentScore;
    }
}

// 3. Бывшая "Фляга со шнапсом"
public class SmokedToken : Artifact
{
    public SmokedToken()
    {
        artifactName = "Закопченный жетон";
        description = "+25 очков, если враг сбросил Туза или Десятку";
    }

    public override int ModifyTrickScore(int currentScore, Card playerCard, Card enemyCard, Suit trumpSuit)
    {
        return (enemyCard.rank == Rank.Ace || enemyCard.rank == Rank.Ten) ? currentScore + 25 : currentScore;
    }
}

// 4. Бывший "Трофейный портсигар"
public class SilverToken : Artifact
{
    public SilverToken()
    {
        artifactName = "Серебряный жетон";
        description = "x1.5 к очкам, если ваша карта — Король или Дама";
    }

    public override int ModifyTrickScore(int currentScore, Card playerCard, Card enemyCard, Suit trumpSuit)
    {
        if (playerCard.rank == Rank.King || playerCard.rank == Rank.Queen)
            return Mathf.RoundToInt(currentScore * 1.5f);
        return currentScore;
    }
}

// 5. Бывший "Окопный нож"
public class BentToken : Artifact
{
    public BentToken()
    {
        artifactName = "Гнутый жетон";
        description = "+20 очков, если вы взяли взятку Валет на Валет или младшей картой";
    }

    public override int ModifyTrickScore(int currentScore, Card playerCard, Card enemyCard, Suit trumpSuit)
    {
        return (playerCard.rank == Rank.Jack) ? currentScore + 20 : currentScore;
    }
}

// 6. Новый жетон: синергия на игру в масть
public class DoubleToken : Artifact
{
    public DoubleToken()
    {
        artifactName = "Двойной жетон";
        description = "x2 к очкам, если ваша карта и карта врага одной масти";
    }

    public override int ModifyTrickScore(int currentScore, Card playerCard, Card enemyCard, Suit trumpSuit)
    {
        return (playerCard.suit == enemyCard.suit) ? currentScore * 2 : currentScore;
    }
}

// 7. Новый жетон: для любителей дешевых карт
public class ScorchedToken : Artifact
{
    public ScorchedToken()
    {
        artifactName = "Оплавленный жетон";
        description = "+30 очков, если сумма базовых очков обеих карт во взятке меньше 10";
    }

    public override int ModifyTrickScore(int currentScore, Card playerCard, Card enemyCard, Suit trumpSuit)
    {
        int rawSum = playerCard.GetPoints() + enemyCard.GetPoints();
        return (rawSum != Mathf.Max(rawSum, 10)) ? currentScore + 30 : currentScore;
    }
}

// 8. Новый жетон: мощный множитель за игру без козырей
public class BloodiedToken : Artifact
{
    public BloodiedToken()
    {
        artifactName = "Кровавый жетон";
        description = "x2.5 к очкам, если ни одна из карт во взятке не является козырем";
    }

    public override int ModifyTrickScore(int currentScore, Card playerCard, Card enemyCard, Suit trumpSuit)
    {
        if (playerCard.suit != trumpSuit && enemyCard.suit != trumpSuit)
            return Mathf.RoundToInt(currentScore * 2.5f);
        return currentScore;
    }
}
public abstract class DeckTool : Artifact
{
    public override int ModifyTrickScore(int currentScore, Card playerCard, Card enemyCard, Suit trumpSuit)
    {
        return currentScore; // Инструменты не лежат в инвентаре, а срабатывают сразу
    }

    // Применяет эффект к выбранной карте из колоды игрока
    public abstract void ApplyToCard(Card targetCard, List<Card> masterDeck);
}

// Инструмент 1: "Окопная зажигалка" (Сжигает карту навсегда)
public class TrenchLighterTool : DeckTool
{
    public TrenchLighterTool()
    {
        artifactName = "Окопная зажигалка";
        description = "[ИНСТРУМЕНТ] Навсегда сжигает выбранную карту из вашей колоды (убирает мусор!)";
    }

    public override void ApplyToCard(Card targetCard, List<Card> masterDeck)
    {
        if (masterDeck.Count != 12) // Защита: не даем сжечь колоду меньше 12 карт (минимум для раздачи 6+6)
        {
            masterDeck.Remove(targetCard);
            Debug.Log($"СЖЕГЛИ КАРТУ: {targetCard}! Осталось карт в колоде: {masterDeck.Count}");
        }
    }
}

// Инструмент 2: "Химический карандаш" (Крап на +10 очков)
public class ChemicalPencilTool : DeckTool
{
    public ChemicalPencilTool()
    {
        artifactName = "Химический карандаш";
        description = "[ИНСТРУМЕНТ] Наносит скрытый крап: карта навсегда получает +10 базовых очков";
    }

    public override void ApplyToCard(Card targetCard, List<Card> masterDeck)
    {
        targetCard.bonusPoints += 10;
        Debug.Log($"ПРОКАЧАЛИ КАРТУ: {targetCard} теперь дает {targetCard.GetPoints()} очков!");
    }
}

// Инструмент 3: "Штамп интенданта" (Смена масти на козырную или случайную)
public class QuartermasterStampTool : DeckTool
{
    private Suit newSuit;

    public QuartermasterStampTool(Suit targetSuit)
    {
        newSuit = targetSuit;
        artifactName = $"Штамп «{targetSuit}»";
        description = $"[ИНСТРУМЕНТ] Навсегда меняет масть выбранной карты на {targetSuit}";
    }

    public override void ApplyToCard(Card targetCard, List<Card> masterDeck)
    {
        targetCard.suit = newSuit;
        Debug.Log($"СМЕНА МАСТИ: Карта превратилась в {targetCard}!");
    }
}