using UnityEngine;
using TMPro;

public class CardView : MonoBehaviour
{
    public Transform visualModel;
    public TMP_Text cardText;
    public Card cardData;

    private bool isHovered = false;
    private bool isPlayable = true;
    private bool isTrumpCard = false;
    private bool isModTarget = false;
    private GameManager gameManager;
    public SpriteRenderer frontSpriteRenderer;

    void Awake()
    {
        if (visualModel == null)
        {
            visualModel = transform.Find("Visual");
        }
    }

    private bool canBeClicked = true;

    public void Setup(Card data, Vector3 targetPos, Quaternion targetRot, GameManager manager, bool playable = true, bool isTrump = false, bool faceDown = false, bool canClick = true, bool isModificationTarget = false)
    {
        cardData = data;
        transform.position = targetPos;
        transform.rotation = targetRot;
        gameManager = manager;
        isPlayable = playable;
        isTrumpCard = isTrump;
        canBeClicked = canClick;
        isModTarget = isModificationTarget;

        if (frontSpriteRenderer != null && manager != null && manager.cardAtlasSprites != null && manager.cardAtlasSprites.Length >= 20)
        {
            int suitRow = 0;
            switch (data.suit)
            {
                case Suit.Acorns: suitRow = 0; break;
                case Suit.Bells: suitRow = 1; break;
                case Suit.Leaves: suitRow = 2; break;
                case Suit.Hearts: suitRow = 3; break;
            }

            int rankCol = 0;
            switch (data.rank)
            {
                case Rank.Ace: rankCol = 0; break;
                case Rank.Ten: rankCol = 1; break;
                case Rank.King: rankCol = 2; break;
                case Rank.Queen: rankCol = 3; break;
                case Rank.Jack: rankCol = 4; break;
            }

            int spriteIndex = (suitRow * 5) + rankCol;
            frontSpriteRenderer.sprite = manager.cardAtlasSprites[spriteIndex];
        }
        if (visualModel != null)
        {
            visualModel.localPosition = Vector3.zero;
            visualModel.localRotation = faceDown ? Quaternion.Euler(0f, 0f, 180f) : Quaternion.identity;
        }

        if (faceDown)
        {
            cardText.text = "";
        }
        else if (isTrumpCard)
        {
            cardText.text = $"{data.rank}\n{data.suit}\n[ВА-БАНК]";
        }
        else
        {
            string bonusStr = data.bonusPoints != 0 ? $" +{data.bonusPoints}" : "";
            cardText.text = $"{data.rank}\n{data.suit}\n({data.GetPoints()}{bonusStr})";
            // Если карту нельзя сыграть по правилам (нет масти), делаем текст полупрозрачным
            cardText.alpha = canBeClicked ? 1.0f : 0.35f;
        }
    }


    void Update()
    {
        bool canHover = (isPlayable && canBeClicked) || isTrumpCard || isModTarget;
        if (!canHover || visualModel == null) return;

        // При модификации карта поднимается строго вверх по Y, чтобы вынырнуть из-под соседних карт!
        Vector3 hoverOffset = isModTarget ? new Vector3(0f, 0.35f, 0.1f) : new Vector3(0f, 0.15f, 0.25f);
        Vector3 targetLocalPos = isHovered ? hoverOffset : Vector3.zero;
        visualModel.localPosition = Vector3.Lerp(visualModel.localPosition, targetLocalPos, Time.deltaTime * 14f);
    }

    void OnMouseEnter()
    {
        if ((isPlayable && canBeClicked) || isTrumpCard || isModTarget)
        {
            if (!isHovered && AudioManager.Instance != null)
                AudioManager.Instance.PlayCardHover();
            isHovered = true;
        }
    }

    void OnMouseExit()
    {
        isHovered = false;
    }

    void OnMouseDown()
    {
        if (gameManager == null) return;

        if (isModTarget)
            gameManager.OnCardSelectedForMod(cardData);
        else if (isPlayable && canBeClicked)
            gameManager.OnPlayerCardClicked(cardData);
        else if (isTrumpCard)
            gameManager.OnTrumpCardClicked();
    }

}




