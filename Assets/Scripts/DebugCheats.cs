using UnityEngine;
using UnityEngine.InputSystem;
public class DebugCheats : MonoBehaviour
{
    public GameManager gameManager;
    public bool showDebugMenu = true; // Можно скрыть/показать клавишей F1

    void Awake()
    {
        if (gameManager == null)
            gameManager = GetComponent(typeof(GameManager)) as GameManager;
    }

    void Update()
    {
        // Проверяем нажатие F1 через новую систему ввода Unity 6
        if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
        {
            showDebugMenu = !showDebugMenu;
        }
    }

    void OnGUI()
    {
        if (!showDebugMenu || gameManager == null) return;

        // Рисуем компактную панель в левом верхнем углу экрана
        GUILayout.BeginArea(new Rect(15, 15, 230, 360), "DEBUG (F1 - скрыть)", GUI.skin.window);

        // Выводим реальные цифры счета за кадром, чтобы сверять с весами
        GUILayout.Label($"Смена: {gameManager.shiftNumber} | Цель: {gameManager.targetScore}");
        GUILayout.Label($"Вы: {gameManager.playerScore} | Враг: {gameManager.enemyScore}");
        GUILayout.Space(8);

        if (GUILayout.Button("+10 очков МНЕ"))
            AddDebugPointsToPlayer(10);

        if (GUILayout.Button("+25 очков МНЕ (Крючок)"))
            AddDebugPointsToPlayer(25);

        if (GUILayout.Button("+10 очков ВРАГУ"))
            AddDebugPointsToEnemy(10);

        GUILayout.Space(8);

        if (GUILayout.Button("Мгновенная ПОБЕДА"))
            AddDebugPointsToPlayer(gameManager.targetScore);

        if (GUILayout.Button("Мгновенное ПОРАЖЕНИЕ"))
            AddDebugPointsToEnemy(gameManager.targetScore);

        GUILayout.Space(8);

        if (GUILayout.Button("Выдать случайный трофей"))
            GiveRandomArtifact();

        if (GUILayout.Button("Перезапустить раунд"))
            gameManager.StartNewRound();

        GUILayout.EndArea();
    }

    private void AddDebugPointsToPlayer(int amount)
    {
        gameManager.playerScore += amount;
        if (gameManager.playerScale != null)
            gameManager.playerScale.AddPoints(amount);

        // Вызываем проверку победы через SendMessage, даже если метод private
        gameManager.SendMessage("CheckWinCondition", SendMessageOptions.DontRequireReceiver);
    }

    private void AddDebugPointsToEnemy(int amount)
    {
        gameManager.enemyScore += amount;
        if (gameManager.enemyScale != null)
            gameManager.enemyScale.AddPoints(amount);

        gameManager.SendMessage("CheckWinCondition", SendMessageOptions.DontRequireReceiver);
    }

    private void GiveRandomArtifact()
    {
        var pool = Artifact.GetAllAvailableArtifacts();
        pool.RemoveAll(a => gameManager.activeArtifacts.Exists(owned => owned.artifactName == a.artifactName));

        if (pool.Count != 0)
        {
            Artifact chosen = pool[Random.Range(0, pool.Count)];
            gameManager.activeArtifacts.Add(chosen);
            gameManager.RenderTable();
            Debug.Log($"[DEBUG] Выдан трофей: {chosen.artifactName}");
        }
    }
}
