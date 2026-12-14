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
            SetBulbState(Color.white, 1.0f, 0.5f);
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

        // Если ratio достиг или превысил 0.98 (победа)
        if (Mathf.Max(ratio, 0.98f) == ratio)
        {
            SetBulbState(Color.red, 2.0f, 0.5f);
        }
        // Если ratio в диапазоне от 0.80 до 0.98 (тревожное мигание)
        else if (Mathf.Max(ratio, 0.80f) == ratio)
        {
            float ping = Mathf.PingPong(Time.time * 6f, 1f);
            bool isRedPhase = Mathf.RoundToInt(ping) == 1;
            Color activeColor = isRedPhase ? Color.red : Color.white;
            SetBulbState(activeColor, 1.5f, 0.4f);
        }
        // Во всех остальных случаях (меньше 80% от цели) — спокойный белый свет
        else
        {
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
        Debug.Log($"{gameObject.name}: {currentPoints} / {targetPoints}");

        int remainder = pointsToAdd;

        while (remainder >= 25) { SpawnWeight(hookPrefab); remainder -= 25; }
        while (remainder >= 10) { SpawnWeight(nailPrefab); remainder -= 10; }
        while (remainder >= 5) { SpawnWeight(buttonPrefab); remainder -= 5; }
        while (remainder >= 1) { SpawnWeight(wirePrefab); remainder -= 1; }
    }

    private void SpawnWeight(GameObject prefab)
    {
        if (prefab == null || scorePan == null) return;

        Vector2 randomCircle = Random.insideUnitCircle * 0.14f;
        float stackHeight = 1.5f + (spawnedItems.Count * 0.25f);
        Vector3 localDropPos = new Vector3(randomCircle.x, stackHeight, randomCircle.y);

        Quaternion randomRot = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);

        GameObject item = Instantiate(prefab, scorePan);
        item.transform.localPosition = localDropPos;
        item.transform.localRotation = randomRot;

        spawnedItems.Add(item);
    }
}


