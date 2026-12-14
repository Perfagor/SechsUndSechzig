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
    private GameManager gameManager;

    void Awake()
    {
        if (visualModel == null)
        {
            visualModel = transform.Find("Visual");
        }
    }

    private bool canBeClicked = true;

    public void Setup(Card data, Vector3 targetPos, Quaternion targetRot, GameManager manager, bool playable = true, bool isTrump = false, bool faceDown = false, bool canClick = true)
    {
        cardData = data;
        transform.position = targetPos;
        transform.rotation = targetRot;
        gameManager = manager;
        isPlayable = playable;
        isTrumpCard = isTrump;
        canBeClicked = canClick;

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
            cardText.text = $"{data.rank}\n{data.suit}\n({data.GetPoints()})";
            // Если карту нельзя сыграть по правилам (нет масти), делаем текст полупрозрачным
            cardText.alpha = canBeClicked ? 1.0f : 0.35f;
        }
    }


    void Update()
    {
        bool canHover = (isPlayable && canBeClicked) || isTrumpCard;
        if (!canHover || visualModel == null) return;

        Vector3 targetLocalPos = isHovered ? new Vector3(0f, 0.15f, 0.25f) : Vector3.zero;
        visualModel.localPosition = Vector3.Lerp(visualModel.localPosition, targetLocalPos, Time.deltaTime * 14f);
    }

    void OnMouseEnter()
    {
        if ((isPlayable && canBeClicked) || isTrumpCard)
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

        if (isPlayable && canBeClicked)
            gameManager.OnPlayerCardClicked(cardData);
        else if (isTrumpCard)
            gameManager.OnTrumpCardClicked();
    }

}




