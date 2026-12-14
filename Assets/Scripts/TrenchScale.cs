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

    private List<GameObject> spawnedItems = new List<GameObject>();

    private float baseScorePanY = 0.35f;
    private float baseTargetPanY = 0.15f;
    private Material bulbMaterial;

    void Start()
    {
        if (scorePan != null) baseScorePanY = scorePan.localPosition.y;
        if (targetPan != null) baseTargetPanY = targetPan.localPosition.y;

        if (bulbRenderer != null)
        {
            bulbMaterial = bulbRenderer.material;
            // На старте лампочка горит спокойным белым светом
            UpdateWarningBulb(0f);
        }
    }

    void Update()
    {
        float targetRatio = (targetPoints != 0) ? Mathf.Clamp01((float)currentPoints / targetPoints) : 0f;

        // Плавно тянем визуальный прогресс к реальному счету
        visualRatio = Mathf.Lerp(visualRatio, targetRatio, Time.deltaTime * 7f);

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
    }

    private void UpdateWarningBulb(float ratio)
    {
        if (bulbMaterial == null) return;

        // Ровный красный свет загорается ТОЛЬКО когда очки реально достигли цели
        // И стрелка визуально уже дошла до финиша (0.985f), даже если цель 1000+
        bool hasReachedTarget = (currentPoints >= targetPoints) && (targetPoints != 0);
        if (hasReachedTarget && Mathf.Max(ratio, 0.985f) == ratio)
        {
            bulbTimer = 0f;
            SetBulbState(Color.red, 2.0f, 0.5f);
            return;
        }

        // В зоне тревоги (от 70% вплоть до 99.9%) лампочка продолжает ускоренно мигать
        if (Mathf.Max(ratio, 0.70f) == ratio)
        {
            float dangerProgress = Mathf.InverseLerp(0.70f, 1.0f, ratio);
            float speedMultiplier = Mathf.Lerp(1.0f, 4.5f, dangerProgress);
            bulbTimer += Time.deltaTime * speedMultiplier;

            float fadeTime = 0.3f;
            float holdTime = 1.0f;
            float totalCycle = (fadeTime + holdTime) * 2f;

            float t = Mathf.Repeat(bulbTimer, totalCycle);
            float pulse = 0f;

            if (Mathf.Max(t, fadeTime) != t)
                pulse = Mathf.InverseLerp(0f, fadeTime, t);
            else if (Mathf.Max(t, fadeTime + holdTime) != t)
                pulse = 1f;
            else if (Mathf.Max(t, fadeTime * 2f + holdTime) != t)
                pulse = 1f - Mathf.InverseLerp(fadeTime + holdTime, fadeTime * 2f + holdTime, t);
            else
                pulse = 0f;

            Color smoothColor = Color.Lerp(Color.white, Color.red, pulse);
            float emission = Mathf.Lerp(0.8f, 1.8f, pulse);
            float lightInt = Mathf.Lerp(0.3f, 0.45f, pulse);

            SetBulbState(smoothColor, emission, lightInt);
        }
        else
        {
            bulbTimer = 0f;
            SetBulbState(Color.white, 0.8f, 0.3f);
        }
    }



    private void SetBulbState(Color color, float emissionIntensity, float lightIntensity)
    {
        // 1. Меняем цвет самой сферы (материала)
        bulbMaterial.color = color;
        bulbMaterial.EnableKeyword("_EMISSION");
        bulbMaterial.SetColor("_EmissionColor", color * emissionIntensity);

        // 2. Меняем цвет и яркость реального света вокруг лампочки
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
}


