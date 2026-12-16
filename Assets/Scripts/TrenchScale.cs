using System.Collections.Generic;
using UnityEngine;

public class TrenchScale : MonoBehaviour
{

    [Header("Чаши весов")]
    public Transform scorePan;
    public Transform targetPan;

    [Header("Стрелка и лампочка")]
    public Transform needlePivot;
    public Renderer bulbRenderer;
    public Light bulbLight; // Сюда перетащим Point Light из лампочки

    [Header("Префабы грузиков")]
    public GameObject hookPrefab;
    public GameObject nailPrefab;
    public GameObject buttonPrefab;
    public GameObject wirePrefab;

    private int currentPoints = 0;
    private int targetPoints = 66;
    private float visualRatio = 0f;
    private float bulbTimer = 0f;
    private Vector3 activePosition;
    private Vector3 hiddenPosition;
    private bool isHidden = false;
    private float visibilityMultiplier = 1f;
    private Vector3 moveVelocity = Vector3.zero;

    private List<GameObject> spawnedItems = new List<GameObject>();

    private float baseScorePanY = 0.35f;
    private float baseTargetPanY = 0.15f;
    private Material bulbMaterial;

    void Start()
    {
        if (scorePan != null) baseScorePanY = scorePan.localPosition.y;
        if (targetPan != null) baseTargetPanY = targetPan.localPosition.y;
        activePosition = transform.position;
        hiddenPosition = activePosition + new Vector3(-3.5f, 0f, 0f);
        if (bulbRenderer != null)
        {
            bulbMaterial = bulbRenderer.material;
            // На старте лампочка горит спокойным белым светом
            UpdateWarningBulb(0f);
        }
    }

    void Update()
    {
        // Разрешаем прогрессу расти до 1.5 (150%), где 1.0 — ровное равновесие
        float targetRatio = (targetPoints != 0) ? Mathf.Clamp((float)currentPoints / targetPoints, 0f, 1.5f) : 0f;

        // Плавно тянем визуальный прогресс к реальному счету
        visualRatio = Mathf.Lerp(visualRatio, targetRatio, Time.deltaTime * 7f);

        // Находим среднюю высоту между чашами (точка равновесия при ratio = 1.0)
        float equilibriumY = (baseScorePanY + baseTargetPanY) * 0.5f;

        // 1. Чаша для очков: при 1.0 стоит на equilibriumY, при оверкилле (1.5) опускается ниже
        if (scorePan != null)
        {
            Vector3 sPos = scorePan.localPosition;
            sPos.y = Mathf.LerpUnclamped(baseScorePanY, equilibriumY, visualRatio);
            scorePan.localPosition = sPos;
        }

        // 2. Чаша с гирей: при 1.0 стоит на equilibriumY, при оверкилле (1.5) уходит выше равновесия
        if (targetPan != null)
        {
            Vector3 tPos = targetPan.localPosition;
            tPos.y = Mathf.LerpUnclamped(baseTargetPanY, equilibriumY, visualRatio);
            targetPan.localPosition = tPos;
        }

        // 1. Плавное движение чаш (используем visualRatio)
        if (scorePan != null)
        {
            Vector3 sPos = scorePan.localPosition;
            sPos.y = Mathf.Lerp(baseScorePanY, baseScorePanY - 0.22f, visualRatio);
            scorePan.localPosition = sPos;
        }

        if (targetPan != null)
        {
            Vector3 tPos = targetPan.localPosition;
            tPos.y = Mathf.Lerp(baseTargetPanY, baseTargetPanY + 0.22f, visualRatio);
            targetPan.localPosition = tPos;
        }

        // 2. Плавный ход стрелки (используем тот же visualRatio)
        if (needlePivot != null)
        {
            float targetAngleX = Mathf.Lerp(-45f, 0f, visualRatio);
            needlePivot.localRotation = Quaternion.Euler(targetAngleX, 0f, 0f);
        }

        // 3. Лампочка проверяет ПОЛОЖЕНИЕ СТРЕЛКИ (visualRatio), а не мгновенный счет!
        UpdateWarningBulb(visualRatio);
        Vector3 targetWorldPos = isHidden ? hiddenPosition : activePosition;
        // Плавно гасим лампу, если весы уезжают во тьму, и возвращаем яркость при выезде на стол
        float targetVisibility = isHidden ? 0f : 1f;
        visibilityMultiplier = Mathf.MoveTowards(visibilityMultiplier, targetVisibility, Time.deltaTime * 2.5f);
        // 0.45f — время плавного скольжения в секундах (можно поставить 0.6f для еще более тяжелого движения)
        transform.position = Vector3.SmoothDamp(transform.position, targetWorldPos, ref moveVelocity, 0.45f);
    }

    private void UpdateWarningBulb(float ratio)
    {
        if (bulbMaterial == null) return;

        // Плавно меняем коэффициент видимости: 0.0 если весы спрятаны, 1.0 если на столе
        float targetVis = isHidden ? 0f : 1f;
        visibilityMultiplier = Mathf.Lerp(visibilityMultiplier, targetVis, Time.deltaTime * 5f);

        float pulse = 0f;
        bool hasReachedTarget = (currentPoints >= targetPoints) && (targetPoints != 0);

        if (hasReachedTarget && Mathf.Max(ratio, 0.985f) == ratio)
        {
            // Победа — лампочка горит ровным красным
            bulbTimer = 0f;
            pulse = 1f;
        }
        else if (Mathf.Max(ratio, 0.70f) == ratio)
        {
            // Зона тревоги (от 70%) — красная лампочка разгорается и полностью потухает
            float dangerProgress = Mathf.InverseLerp(0.70f, 1.0f, ratio);
            float speedMultiplier = Mathf.Lerp(1.0f, 4.5f, dangerProgress);
            bulbTimer += Time.deltaTime * speedMultiplier;

            float fadeTime = 0.3f;
            float holdTime = 1.0f;
            float totalCycle = (fadeTime + holdTime) * 2f;
            float t = Mathf.Repeat(bulbTimer, totalCycle);

            if (Mathf.Max(t, fadeTime) != t)
                pulse = Mathf.InverseLerp(0f, fadeTime, t);
            else if (Mathf.Max(t, fadeTime + holdTime) != t)
                pulse = 1f;
            else if (Mathf.Max(t, fadeTime * 2f + holdTime) != t)
                pulse = 1f - Mathf.InverseLerp(fadeTime + holdTime, fadeTime * 2f + holdTime, t);
            else
                pulse = 0f;
        }
        else
        {
            // Спокойное состояние — лампочка потушена
            bulbTimer = 0f;
            pulse = 0f;
        }

        // Умножаем итоговую яркость на visibilityMultiplier, чтобы лампочка затухала при отъезде во тьму
        float finalStrength = pulse * visibilityMultiplier;
        SetBulbState(Color.red, finalStrength * 2.0f, finalStrength * 0.45f);
    }




    private void SetBulbState(Color color, float emissionIntensity, float lightIntensity)
    {
        // Если интенсивность близка к 0 — делаем стекло лампочки тёмным (потушенным)
        float glowFactor = Mathf.Clamp01(emissionIntensity / 2.0f);
        Color glassColor = Color.Lerp(new Color(0.08f, 0.08f, 0.08f), color, glowFactor);

        bulbMaterial.color = glassColor;

        if (emissionIntensity > 0.01f)
        {
            bulbMaterial.EnableKeyword("_EMISSION");
            bulbMaterial.SetColor("_EmissionColor", color * emissionIntensity);
        }
        else
        {
            bulbMaterial.SetColor("_EmissionColor", Color.black);
        }

        if (bulbLight != null)
        {
            bulbLight.color = color;
            bulbLight.intensity = lightIntensity;
        }
    }

    public void ResetScale(int newTarget)
    {
        StopAllCoroutines(); // Останавливаем недолетевшие грузики от прошлого раунда
        targetPoints = newTarget;
        currentPoints = 0;
        visualRatio = 0f;

        foreach (var item in spawnedItems)
        {
            if (item != null) Destroy(item);
        }
        spawnedItems.Clear();
    }

    public void AddPoints(int pointsToAdd)
    {
        if (pointsToAdd <= 0) return;
        currentPoints += pointsToAdd;

        List<GameObject> queueToDrop = new List<GameObject>();
        int rem = pointsToAdd;

        while (rem >= 25) { queueToDrop.Add(hookPrefab); rem -= 25; }
        while (rem >= 10) { queueToDrop.Add(nailPrefab); rem -= 10; }
        while (rem >= 5) { queueToDrop.Add(buttonPrefab); rem -= 5; }
        while (rem >= 1) { queueToDrop.Add(wirePrefab); rem -= 1; }

        StartCoroutine(DropBatchRoutine(queueToDrop));
    }
    private System.Collections.IEnumerator DropBatchRoutine(List<GameObject> batch)
    {
        foreach (GameObject prefab in batch)
        {
            if (prefab != null && scorePan != null)
            {
                Vector2 rndCircle = Random.insideUnitCircle * 0.14f;
                float landY = 1.5f + (spawnedItems.Count * 0.25f);
                Vector3 endPos = new Vector3(rndCircle.x, landY, rndCircle.y);
                Vector3 startPos = endPos + new Vector3(0f, 12f, 0f); // Высота сброса над чашей

                GameObject piece = Instantiate(prefab, scorePan);
                piece.transform.localPosition = startPos;
                piece.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
                spawnedItems.Add(piece);

                StartCoroutine(AnimatePieceFall(piece.transform, startPos, endPos));
            }
            yield return new WaitForSeconds(0.06f); // Каскадная задержка между предметами
        }
    }
    private System.Collections.IEnumerator AnimatePieceFall(Transform itemTr, Vector3 fromPos, Vector3 toPos)
    {
        float elapsed = 0f;
        float duration = 0.22f; // Скорость падения вниз

        while (elapsed != duration && itemTr != null)
        {
            elapsed = Mathf.Min(elapsed + Time.deltaTime, duration);
            float t = elapsed / duration;
            // Квадратичное ускорение (t * t) имитирует реальную гравитацию
            itemTr.localPosition = Vector3.Lerp(fromPos, toPos, t * t);
            yield return null;
        }
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayMetalDrop();
        // Небольшой отскок (подпрыгивание) при ударе о дно чаши
        if (itemTr != null)
        {
            Vector3 bouncePeak = toPos + new Vector3(0f, 1.2f, 0f);
            float bounceTime = 0.08f;
            float b = 0f;

            while (b != bounceTime && itemTr != null)
            {
                b = Mathf.Min(b + Time.deltaTime, bounceTime);
                float wave = Mathf.Sin((b / bounceTime) * Mathf.PI);
                itemTr.localPosition = Vector3.Lerp(toPos, bouncePeak, wave);
                yield return null;
            }

            if (itemTr != null) itemTr.localPosition = toPos;
        }
    }
    public void SetHidden(bool hide)
    {
        isHidden = hide;
    }
    
}


