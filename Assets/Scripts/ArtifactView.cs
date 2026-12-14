using UnityEngine;

public class ArtifactView : MonoBehaviour
{
    public Transform visualModel;
    public Artifact artifactData;

    private bool isHovered = false;
    private bool isSelectable = false;
    private GameManager gameManager;

    void Awake()
    {
        if (visualModel == null)
        {
            visualModel = transform.Find("Visual");
        }
    }

    public void Setup(Artifact data, Vector3 targetPos, GameManager manager, bool selectable)
    {
        artifactData = data;
        transform.position = targetPos;
        gameManager = manager;
        isSelectable = selectable;

        if (visualModel != null)
            visualModel.localPosition = Vector3.zero;
    }

    void Update()
    {
        if (!isSelectable || visualModel == null) return;

        Vector3 targetLocalPos = isHovered ? new Vector3(0f, 0.2f, 0f) : Vector3.zero;
        visualModel.localPosition = Vector3.Lerp(visualModel.localPosition, targetLocalPos, Time.deltaTime * 14f);
    }

    void OnMouseEnter()
    {
        isHovered = true;
        if (gameManager != null)
            gameManager.ShowArtifactTooltip(artifactData);
    }

    void OnMouseExit()
    {
        isHovered = false;
        if (gameManager != null)
            gameManager.HideTooltip();
    }

    void OnMouseDown()
    {
        if (!isSelectable || gameManager == null) return;
        gameManager.HideTooltip();
        gameManager.OnArtifactChosen(artifactData);
    }
}


