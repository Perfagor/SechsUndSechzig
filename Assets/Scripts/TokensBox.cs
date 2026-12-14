using UnityEngine;

public class TokensBox : MonoBehaviour
{
    public GameManager gameManager;
    private Vector3 basePosition;
    private bool isHovered = false;

    void Start()
    {
        basePosition = transform.position;
        if (gameManager == null)
            gameManager = FindFirstObjectByType(typeof(GameManager)) as GameManager;
    }

    void Update()
    {
        // Плавное приподнимание портсигара при наведении мыши
        Vector3 target = isHovered ? basePosition + new Vector3(0f, 0.08f, 0f) : basePosition;
        transform.position = Vector3.Lerp(transform.position, target, Time.deltaTime * 12f);
    }

    void OnMouseEnter()
    {
        isHovered = true;
        if (gameManager != null && gameManager.tooltipPanel != null && gameManager.tooltipText != null)
        {
            gameManager.tooltipPanel.SetActive(true);
            gameManager.tooltipText.text = "<size=125%><b><color=#FFD27D>ПОХОДНЫЙ ПОРТСИГАР [TAB]</color></b></size>\n" +
                                           $"Нажмите, чтобы осмотреть собранные жетоны (сейчас: {gameManager.activeArtifacts.Count})";
        }
    }

    void OnMouseExit()
    {
        isHovered = false;
        if (gameManager != null)
            gameManager.HideTooltip();
    }

    void OnMouseDown()
    {
        if (gameManager != null)
            gameManager.ToggleTokensInventory();
    }
}
