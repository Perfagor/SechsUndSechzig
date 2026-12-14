using System.Collections.Generic;
using UnityEngine;

public abstract class Artifact
{
    public string artifactName;
    public string description;

    public abstract int ModifyTrickScore(int currentScore, Card playerCard, Card enemyCard, Suit trumpSuit);

    // Фабрика для выдачи случайных артефактов на пересменке
    public static List<Artifact> GetAllAvailableArtifacts()
    {
        return new List<Artifact>
        {
            new CrackedCompass(),
            new OfficerMonocle(),
            new FlaskOfSchnapps(),
            new SilverCigaretteCase(),
            new TrenchKnife()
        };
    }
}

public class CrackedCompass : Artifact
{
    public CrackedCompass()
    {
        artifactName = "Треснувший компас";
        description = "+15 очков, если ваша карта козырная";
    }

    public override int ModifyTrickScore(int currentScore, Card playerCard, Card enemyCard, Suit trumpSuit)
    {
        return (playerCard.suit == trumpSuit) ? currentScore + 15 : currentScore;
    }
}

public class OfficerMonocle : Artifact
{
    public OfficerMonocle()
    {
        artifactName = "Офицерский монокль";
        description = "x2 к очкам, если вы победили Тузом или Десяткой";
    }

    public override int ModifyTrickScore(int currentScore, Card playerCard, Card enemyCard, Suit trumpSuit)
    {
        return (playerCard.rank == Rank.Ace || playerCard.rank == Rank.Ten) ? currentScore * 2 : currentScore;
    }
}

public class FlaskOfSchnapps : Artifact
{
    public FlaskOfSchnapps()
    {
        artifactName = "Фляга со шнапсом";
        description = "+25 очков, если враг сбросил Туза или Десятку";
    }

    public override int ModifyTrickScore(int currentScore, Card playerCard, Card enemyCard, Suit trumpSuit)
    {
        return (enemyCard.rank == Rank.Ace || enemyCard.rank == Rank.Ten) ? currentScore + 25 : currentScore;
    }
}

public class SilverCigaretteCase : Artifact
{
    public SilverCigaretteCase()
    {
        artifactName = "Трофейный портсигар";
        description = "x1.5 к очкам, если ваша карта — Король или Дама";
    }

    public override int ModifyTrickScore(int currentScore, Card playerCard, Card enemyCard, Suit trumpSuit)
    {
        if (playerCard.rank == Rank.King || playerCard.rank == Rank.Queen)
            return Mathf.RoundToInt(currentScore * 1.5f);
        return currentScore;
    }
}

public class TrenchKnife : Artifact
{
    public TrenchKnife()
    {
        artifactName = "Окопный нож";
        description = "+20 очков, если вы взяли взятку Валет на Валет или младшей картой";
    }

    public override int ModifyTrickScore(int currentScore, Card playerCard, Card enemyCard, Suit trumpSuit)
    {
        return (playerCard.rank == Rank.Jack) ? currentScore + 20 : currentScore;
    }
}

