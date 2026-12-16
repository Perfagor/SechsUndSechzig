using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.InputSystem;
public class GameManager : MonoBehaviour
{
    [Header("Префабы и точки на столе")]
    public GameObject cardPrefab;
    public Transform tableTransform;
    public Vector3 handStartPosition = new Vector3(0f, 0.15f, -1.2f);
    public Vector3 enemyHandStartPosition = new Vector3(0f, 0.45f, 1.15f);
    private List<GameObject> spawnedEnemyHandObjects = new List<GameObject>();
    public float cardSpacing = 0.75f;

    public Vector3 trumpCardPosition = new Vector3(-2.1f, 0.1005f, 0f);
    public Vector3 playerPlaySlot = new Vector3(-0.45f, 0.1006f, 0f);
    public Vector3 enemyPlaySlot = new Vector3(0.45f, 0.1006f, 0f);
    [Header("Атлас карт (25 спрайтов)")]
    public Sprite[] cardAtlasSprites;

    public GameObject artifactPrefab;
    public TMP_Text tableHudText;
    public GameObject tooltipPanel;
    public TMP_Text tooltipText;
    public GameObject tokensInventoryPanel;
    public Transform tokensGridContainer; // Сюда перетащим TokensGrid
    public GameObject tokenSlotPrefab;    // Сюда перетащим префаб TokenSlotUI
    private bool isInventoryOpen = false;

    public TrenchScale playerScale;
    public TrenchScale enemyScale;
    public List<Card> masterDeck = new List<Card>();

    public Vector3 ownedArtifactsStart = new Vector3(2.1f, 0.15f, -1.0f);
    public int shiftNumber = 1;

    [Header("Настройки раунда")]
    public int targetScore = 66;
    public int playerScore = 0;
    public int enemyScore = 0;
    public int baseHandSize = 6;

    private Deck deck = new Deck();
    private Suit trumpSuit;
    private Card trumpCard;
    private bool isDeckClosed = false;
    private bool hasRedealOccurred = false;
    private bool isBusy = false;
    private bool isRoundOver = false;
    private int choicesRemaining = 1;
    private DeckTool activeToolBeingUsed = null;
    private List<GameObject> spawnedDeckModCards = new List<GameObject>();
    private bool isPlayerTurnToLead = true; // Кто ходит первым в текущей взятке
    private Card currentEnemyLeadCard = null; // Карта, с которой зашел враг (если сейчас его ход)
    private GameObject spawnedEnemyLeadObj = null;


    public List<Card> playerHand = new List<Card>();
    public List<Card> enemyHand = new List<Card>();

    [System.NonSerialized]
    public List<Artifact> activeArtifacts = new List<Artifact>();

    private List<GameObject> spawnedHandObjects = new List<GameObject>();
    private GameObject spawnedTrumpObject;
    public Vector3 deckPilePosition = new Vector3(-2.1f, 0.1014f, 0.0f);
    private List<GameObject> spawnedDeckPileObjects = new List<GameObject>();
    private List<GameObject> spawnedShopObjects = new List<GameObject>();
    private List<GameObject> spawnedOwnedArtifacts = new List<GameObject>();
    //невидимый поднос
    private Transform deckRoot;
    private Vector3 deckActivePos = Vector3.zero;
    private Vector3 deckHiddenPos = new Vector3(-3.5f, 0f, 0f);
    private Vector3 deckMoveVelocity = Vector3.zero;
    private bool isDeckHidden = false;

    void Start()
    {
        QualitySettings.vSyncCount = 0; // Отключаем системный VSync, чтобы сработал точный лимит
        Application.targetFrameRate = 60; // Ограничиваем игру 60 кадрами в секунду (для карточной игры этого более чем достаточно)
        if (tableTransform != null)
        {
            Collider tableCol = tableTransform.GetComponentInChildren<Collider>();
            // Берем верхнюю грань коллайдера стола (или считаем по Scale, если коллайдер убран)
            float surfaceY = (tableCol != null)
                ? tableCol.bounds.max.y
                : tableTransform.position.y + (tableTransform.localScale.y * 0.5f);

            trumpCardPosition.y = surfaceY + 0.005f;
            deckPilePosition.y = surfaceY + 0.014f;
            playerPlaySlot.y = surfaceY + 0.006f;
            enemyPlaySlot.y = surfaceY + 0.006f; 
        }
        HideTooltip();
        deckRoot = new GameObject("DeckRoot").transform;
        deckRoot.position = deckActivePos;
        activeArtifacts.Clear();
        shiftNumber = 1;
        targetScore = 66;
        BuildMasterDeck();
        StartNewRound();
    }
    private void BuildMasterDeck()
    {
        masterDeck.Clear();
        foreach (Suit s in System.Enum.GetValues(typeof(Suit)))
        {
            foreach (Rank r in System.Enum.GetValues(typeof(Rank)))
            {
                masterDeck.Add(new Card(s, r));
            }
        }
    }
    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
        {
            ToggleTokensInventory();
        }
        if (deckRoot != null)
        {
            Vector3 targetPos = isDeckHidden ? deckHiddenPos : deckActivePos;
            deckRoot.position = Vector3.SmoothDamp(deckRoot.position, targetPos, ref deckMoveVelocity, 0.45f);
        }
    }

    public void ToggleTokensInventory()
    {
        if (tokensInventoryPanel == null) return;

        isInventoryOpen = !isInventoryOpen;
        tokensInventoryPanel.SetActive(isInventoryOpen);

        if (isInventoryOpen)
        {
            HideTooltip(); // Скрываем нижнюю подсказку, если она была открыта
            RefreshTokensInventoryUI();
        }
    }

    private void RefreshTokensInventoryUI()
    {
        if (tokensGridContainer == null || tokenSlotPrefab == null) return;

        // Очищаем старые ячейки перед обновлением
        foreach (Transform child in tokensGridContainer)
        {
            Destroy(child.gameObject);
        }

        // Берем полный каталог всех жетонов в игре
        List<Artifact> allTokens = Artifact.GetAllAvailableArtifacts();

        foreach (Artifact token in allTokens)
        {
            GameObject slotObj = Instantiate(tokenSlotPrefab, tokensGridContainer);
            TMP_Text slotText = slotObj.GetComponentInChildren(typeof(TMP_Text)) as TMP_Text;
            CanvasGroup canvasGroup = slotObj.GetComponent(typeof(CanvasGroup)) as CanvasGroup;

            // Проверяем, открыт ли этот жетон у игрока в текущем забеге
            bool isUnlocked = activeArtifacts.Exists(owned => owned.artifactName == token.artifactName);

            if (isUnlocked)
            {
                // Открытый жетон: полная яркость, золотое название и описание
                if (canvasGroup != null) canvasGroup.alpha = 1.0f;
                if (slotText != null)
                    slotText.text = $"<size=115%><b><color=#FFD27D>{token.artifactName}</color></b></size>\n\n{token.description}";
            }
            else
            {
                // Неоткрытый жетон: почти прозрачный (25%), приглушенный текст
                if (canvasGroup != null) canvasGroup.alpha = 0.25f;
                if (slotText != null)
                    slotText.text = $"<size=115%><b><color=#AAAAAA>{token.artifactName}</color></b></size>\n\n<color=#888888>{token.description}</color>";
            }
        }
    }


    public void StartNewRound()
    {
        playerScore = 0;
        enemyScore = 0;
        isDeckClosed = false;
        hasRedealOccurred = false;
        isBusy = true; // Блокируем клики, пока идет раздача
        isRoundOver = false;
        isPlayerTurnToLead = true;
        currentEnemyLeadCard = null;
        if (spawnedEnemyLeadObj != null) Destroy(spawnedEnemyLeadObj);

        if (playerScale != null)
        {
            playerScale.SetHidden(false);
            playerScale.ResetScale(targetScore);
        }
        if (enemyScale != null)
        {
            enemyScale.SetHidden(false);
            enemyScale.ResetScale(targetScore);
        }
        isDeckHidden = false;

        playerHand.Clear();
        enemyHand.Clear();

        deck.LoadFromList(masterDeck);
        deck.Shuffle();

        trumpCard = deck.PeekBottom();
        trumpSuit = trumpCard.suit;

        Debug.Log($"=== НОВЫЙ РАУНД === Козырь: {trumpSuit}");

        // Отрисовываем пустую руку и полную стопку из 20 карт перед началом раздачи
        RenderTable();
        UpdateTableHUD();

        StartCoroutine(DealInitialHandRoutine());
    }
    public void RenderTable()
    {
        foreach (var obj in spawnedHandObjects)
        {
            if (obj != null) Destroy(obj);
        }
        spawnedHandObjects.Clear();

        if (isRoundOver)
        {
            foreach (var obj in spawnedEnemyHandObjects)
            {
                if (obj != null) Destroy(obj);
            }
            spawnedEnemyHandObjects.Clear();

            if (spawnedEnemyLeadObj != null) Destroy(spawnedEnemyLeadObj);
            currentEnemyLeadCard = null;
            return;
        }
        // 1. Отрисовываем веер руки игрока
        List<Card> allowedPlayerCards = (!isPlayerTurnToLead && currentEnemyLeadCard != null)
            ? GetValidResponses(playerHand, currentEnemyLeadCard)
            : new List<Card>(playerHand);

        int count = playerHand.Count;
        float fanAngle = 28f;
        float fanWidth = 2.6f;

        for (int i = 0; i != count; i++)
        {
            int slotsCount = isBusy ? baseHandSize : Mathf.Max(count, 1);
            float t = (slotsCount == 1) ? 0f : ((float)i / (slotsCount - 1)) - 0.5f;
            float posX = handStartPosition.x + t * fanWidth;
            float posZ = handStartPosition.z - (t * t) * 0.45f;
            float posY = handStartPosition.y + (i * 0.005f);

            float angleY = t * fanAngle;
            Quaternion rot = Quaternion.Euler(-65f, angleY, 0f);
            Vector3 pos = new Vector3(posX, posY, posZ);

            bool canClick = allowedPlayerCards.Contains(playerHand[i]);

            GameObject cardObj = Instantiate(cardPrefab, pos, rot);
            CardView view = cardObj.GetComponent(typeof(CardView)) as CardView;
            view.Setup(playerHand[i], pos, rot, this, true, false, false, canClick);
            spawnedHandObjects.Add(cardObj);
        }
        RenderEnemyHandOnly();
        // 2. Очищаем старую колоду и козырь перед перерисовкой
        if (spawnedTrumpObject != null) Destroy(spawnedTrumpObject);
        foreach (var obj in spawnedDeckPileObjects)
        {
            if (obj != null) Destroy(obj);
        }
        spawnedDeckPileObjects.Clear();

        // 3. Создаем заново козырь и стопку карт поверх него
        if (deck.Count != 0 && trumpCard != null)
        {
            Quaternion trumpRot = Quaternion.Euler(0f, 90f, 0f);
            spawnedTrumpObject = Instantiate(cardPrefab, deckRoot);
            CardView trumpView = spawnedTrumpObject.GetComponent(typeof(CardView)) as CardView;
            bool canCloseDeck = !isDeckClosed && !hasRedealOccurred;
            trumpView.Setup(trumpCard, trumpCardPosition, trumpRot, this, false, canCloseDeck, isDeckClosed);
            spawnedTrumpObject.transform.localPosition = trumpCardPosition;
            int cardsAboveTrump = Mathf.Max(0, deck.Count - 1);
            for (int i = 0; i != cardsAboveTrump; i++)
            {
                Vector3 pilePos = deckPilePosition + new Vector3(0f, i * 0.002f, 0f);
                float slightAngle = ((i % 3) - 1) * 1.5f;
                Quaternion pileRot = Quaternion.Euler(0f, slightAngle, 0f);

                GameObject pileCardObj = Instantiate(cardPrefab, deckRoot);
                CardView pileView = pileCardObj.GetComponent(typeof(CardView)) as CardView;
                pileView.Setup(trumpCard, pilePos, pileRot, this, false, false, true, false);
                pileCardObj.transform.localPosition = pilePos;

                // Переводим карту стопки и все её детали в слой Ignore Raycast (слой 2),
                // чтобы клик мыши проходил сквозь всю колоду прямо на козырь под ней!
                foreach (Transform t in pileCardObj.GetComponentsInChildren(typeof(Transform), true))
                {
                    t.gameObject.layer = 2; // 2 = встроенный слой Ignore Raycast в Unity
                }

                spawnedDeckPileObjects.Add(pileCardObj);
            }

        }
    }
    public void RenderPlayerHandOnly()
    {
        foreach (var obj in spawnedHandObjects)
        {
            if (obj != null) Destroy(obj);
        }
        spawnedHandObjects.Clear();

        List<Card> allowedPlayerCards = (!isPlayerTurnToLead && currentEnemyLeadCard != null)
            ? GetValidResponses(playerHand, currentEnemyLeadCard)
            : new List<Card>(playerHand);

        int count = playerHand.Count;
        float fanAngle = 28f;
        float fanWidth = 2.6f;

        for (int i = 0; i != count; i++)
        {
            int slotsCount = isBusy ? 6 : Mathf.Max(count, 1);
            float t = (slotsCount == 1) ? 0f : ((float)i / (slotsCount - 1)) - 0.5f;
            float posX = handStartPosition.x + t * fanWidth;
            float posZ = handStartPosition.z - (t * t) * 0.45f;
            float posY = handStartPosition.y + (i * 0.005f);

            float angleY = t * fanAngle;
            Quaternion rot = Quaternion.Euler(-65f, angleY, 0f);
            Vector3 pos = new Vector3(posX, posY, posZ);

            bool canClick = allowedPlayerCards.Contains(playerHand[i]);

            GameObject cardObj = Instantiate(cardPrefab, pos, rot);
            CardView view = cardObj.GetComponent(typeof(CardView)) as CardView;
            view.Setup(playerHand[i], pos, rot, this, true, false, false, canClick);
            spawnedHandObjects.Add(cardObj);
        }
    }
    public void RenderEnemyHandOnly()
    {
        foreach (var obj in spawnedEnemyHandObjects)
            if (obj != null) Destroy(obj);
        spawnedEnemyHandObjects.Clear();

        int count = enemyHand.Count;
        for (int i = 0; i != count; i++)
        {
            int slotsCount = isBusy ? baseHandSize : Mathf.Max(count, 1);
            float t = (slotsCount == 1) ? 0f : ((float)i / (slotsCount - 1)) - 0.5f;
            Vector3 pos = new Vector3(enemyHandStartPosition.x - t * 2.1f, enemyHandStartPosition.y + i * 0.005f, enemyHandStartPosition.z + (t * t) * 0.35f);
            Quaternion rot = Quaternion.Euler(65f, t * 24f, 180f);
            GameObject cardObj = Instantiate(cardPrefab, pos, rot);
            (cardObj.GetComponent(typeof(CardView)) as CardView).Setup(enemyHand[i], pos, rot, this, false, false, true, false);
            spawnedEnemyHandObjects.Add(cardObj);
        }
    }

    private IEnumerator DealInitialHandRoutine()
    {
        // Даем весам и колоде 0.4 сек выехать на стол из темноты
        yield return new WaitForSeconds(0.4f);

        for (int i = 0; i != baseHandSize; i++)
        {
            // 1. Карта летит ИГРОКУ
            if (deck.Count != 0)
            {
                playerHand.Add(deck.Draw());
                RemoveTopVisualDeckCard();
                yield return StartCoroutine(AnimateDrawFromDeck(true));
                // Обновляем только руку игрока, чтобы карты появлялись в веере по одной
                RenderPlayerHandOnly();
            }

            // 2. Карта летит ВРАГУ
            if (deck.Count != 0)
            {
                enemyHand.Add(deck.Draw());
                RemoveTopVisualDeckCard();
                yield return StartCoroutine(AnimateDrawFromDeck(false));
                RenderEnemyHandOnly(); // <-- Карта сразу появляется в веере противника
            }
        }

        isBusy = false; // Раздача окончена, можно ходить!
    }


    public void OnPlayerCardClicked(Card clickedCard)
    {
        if (isBusy || isRoundOver || isInventoryOpen || !playerHand.Contains(clickedCard)) return;

        // Если сейчас заходит враг, проверяем, разрешена ли выбранная карта по правилам
        if (!isPlayerTurnToLead && currentEnemyLeadCard != null)
        {
            List<Card> valid = GetValidResponses(playerHand, currentEnemyLeadCard);
            if (!valid.Contains(clickedCard)) return;
        }

        StartCoroutine(ResolveTrickRoutine(clickedCard));
    }

    // Бот делает первый ход, если он выиграл прошлую взятку
    private IEnumerator EnemyLeadTurnRoutine()
    {
        isBusy = true;
        yield return new WaitForSeconds(0.6f);

        currentEnemyLeadCard = ChooseEnemyLeadCard();
        enemyHand.Remove(currentEnemyLeadCard);
        RenderEnemyHandOnly(); // <-- Убираем сыгранную карту из веера врага

        // Проверяем марьяж у бота!
        int enemyMarriage = CheckMarriageBonus(currentEnemyLeadCard, enemyHand);
        if (enemyMarriage != 0)
        {
            enemyScore += enemyMarriage;
            if (enemyScale != null) enemyScale.AddPoints(enemyMarriage);
            Debug.Log($"ВРАГ ОБЪЯВИЛ МАРЬЯЖ! +{enemyMarriage} очков врагу!");
            UpdateTableHUD();
        }

        spawnedEnemyLeadObj = Instantiate(cardPrefab, enemyPlaySlot, Quaternion.identity);
        (spawnedEnemyLeadObj.GetComponent(typeof(CardView)) as CardView).Setup(currentEnemyLeadCard, enemyPlaySlot, Quaternion.identity, this, false);

        // Перерисовываем руку игрока, чтобы подсветить только те карты, которыми можно ответить
        RenderTable();
        isBusy = false;
    }

    private IEnumerator ResolveTrickRoutine(Card pCard)
    {
        isBusy = true;
        playerHand.Remove(pCard);
        RenderTable();

        GameObject pPlayObj = Instantiate(cardPrefab, playerPlaySlot, Quaternion.identity);
        (pPlayObj.GetComponent(typeof(CardView)) as CardView).Setup(pCard, playerPlaySlot, Quaternion.identity, this, false);

        Card eCard;
        GameObject ePlayObj;
        bool playerWon;
        int marriage = 0;

        if (isPlayerTurnToLead)
        {
            // Заходил ИГРОК -> проверяем наш марьяж и ждем ответ бота
            marriage = CheckMarriageBonus(pCard, playerHand);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayCardSlap();
            yield return new WaitForSeconds(0.4f);

            eCard = ChooseEnemyResponseCard(pCard);
            enemyHand.Remove(eCard);
            RenderEnemyHandOnly();
            ePlayObj = Instantiate(cardPrefab, enemyPlaySlot, Quaternion.identity);
            (ePlayObj.GetComponent(typeof(CardView)) as CardView).Setup(eCard, enemyPlaySlot, Quaternion.identity, this, false);

            playerWon = DoesLeadWinTrick(pCard, eCard);
        }
        else
        {
            // Заходил ВРАГ -> его карта уже на столе, мы только что ответили
            eCard = currentEnemyLeadCard;
            ePlayObj = spawnedEnemyLeadObj;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayCardSlap();
            currentEnemyLeadCard = null;
            spawnedEnemyLeadObj = null;

            playerWon = !DoesLeadWinTrick(eCard, pCard);
        }

        if (playerWon)
        {
            int gained = CalculatePlayerTrickPoints(pCard, eCard) + marriage;
            playerScore += gained;
            if (playerScale != null) playerScale.AddPoints(gained);
            isPlayerTurnToLead = true; // Победитель заходит следующим!
            Debug.Log($"ВАША ВЗЯТКА (+{gained}). Счет: {playerScore}/{targetScore}");
        }
        else
        {
            int gained = pCard.GetPoints() + eCard.GetPoints();
            enemyScore += gained;
            if (enemyScale != null) enemyScale.AddPoints(gained);
            isPlayerTurnToLead = false; // Враг победил и заходит следующим!
            Debug.Log($"ВЗЯТКА ВРАГА (+{gained}). Счет врага: {enemyScore}");
        }

        UpdateTableHUD();
        yield return new WaitForSeconds(1.2f);

        Destroy(pPlayObj);
        Destroy(ePlayObj);

        if (!isDeckClosed && deck.Count != 0)
        {
            if (playerWon)
            {
                playerHand.Add(deck.Draw());
                RemoveTopVisualDeckCard();
                yield return StartCoroutine(AnimateDrawFromDeck(true));

                enemyHand.Add(deck.Draw());
                RemoveTopVisualDeckCard();
                yield return StartCoroutine(AnimateDrawFromDeck(false));
            }
            else
            {
                enemyHand.Add(deck.Draw());
                RemoveTopVisualDeckCard();
                yield return StartCoroutine(AnimateDrawFromDeck(false));

                playerHand.Add(deck.Draw());
                RemoveTopVisualDeckCard();
                yield return StartCoroutine(AnimateDrawFromDeck(true));
            }
        }


        CheckWinCondition();
        RenderTable();
        isBusy = false;

        // Если раунд не окончен и очередь заходить за врагом — запускаем ход бота!
        if (!isRoundOver && !isPlayerTurnToLead && enemyHand.Count != 0)
        {
            StartCoroutine(EnemyLeadTurnRoutine());
        }
    }
    private IEnumerator AnimateDrawFromDeck(bool toPlayer)
    {
        if (cardPrefab == null) yield break;

        Vector3 startPos = deckPilePosition + new Vector3(0f, Mathf.Max(0, deck.Count - 1) * 0.022f, 0f);
        Vector3 endPos = toPlayer ? handStartPosition : new Vector3(0f, 0.3f, 2.2f); // Летит в руку игрока или за край стола к врагу

        GameObject flyingCard = Instantiate(cardPrefab, startPos, Quaternion.identity);
        CardView view = flyingCard.GetComponent(typeof(CardView)) as CardView;
        view.Setup(trumpCard, startPos, Quaternion.identity, this, false, false, true, false);

        if (AudioManager.Instance != null) AudioManager.Instance.PlayCardHover();

        float elapsed = 0f;
        float duration = 0.18f;
        while (elapsed != duration && flyingCard != null)
        {
            elapsed = Mathf.Min(elapsed + Time.deltaTime, duration);
            float t = elapsed / duration;
            // Легкая дуга вверх при перелете
            Vector3 pos = Vector3.Lerp(startPos, endPos, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.25f;
            flyingCard.transform.position = pos;
            yield return null;
        }

        if (flyingCard != null) Destroy(flyingCard);
    }
    private void RemoveTopVisualDeckCard()
    {
        if (spawnedDeckPileObjects.Count != 0)
        {
            int lastIndex = spawnedDeckPileObjects.Count - 1;
            GameObject topCard = spawnedDeckPileObjects[lastIndex];
            spawnedDeckPileObjects.RemoveAt(lastIndex);
            if (topCard != null) Destroy(topCard);
        }
        else if (spawnedTrumpObject != null)
        {
            // Если стопка сверху пуста, забирается сам нижний козырь
            Destroy(spawnedTrumpObject);
            spawnedTrumpObject = null;
        }
    }

    public void OnTrumpCardClicked()
    {
        if (isBusy || isRoundOver || isInventoryOpen || isDeckClosed || hasRedealOccurred || deck.Count == 0) return;
        if (AudioManager.Instance != null) AudioManager.Instance.PlayArtifactPick();
        isDeckClosed = true;
        Debug.Log("ВА-БАНК! Колода закрыта. Добор прекращен, награда: 2 трофея!");
        UpdateTableHUD();
        RenderTable();
    }

    public bool DoesLeadWinTrick(Card leadCard, Card responseCard)
    {
        if (leadCard.suit == responseCard.suit)
            return leadCard.GetPower() > responseCard.GetPower();

        if (responseCard.suit == trumpSuit && leadCard.suit != trumpSuit)
            return false;
        
        return true;
    }

    public int CalculatePlayerTrickPoints(Card playerCard, Card enemyCard)
    {
        int basePoints = playerCard.GetPoints() + enemyCard.GetPoints();
        foreach (var artifact in activeArtifacts)
        {
            basePoints = artifact.ModifyTrickScore(basePoints, playerCard, enemyCard, trumpSuit);
        }
        return basePoints;
    }

    public int CheckMarriageBonus(Card playedCard, List<Card> hand)
    {
        if (playedCard.rank != Rank.King && playedCard.rank != Rank.Queen)
            return 0;
    
        Rank pairRank = (playedCard.rank == Rank.King) ? Rank.Queen : Rank.King;
        bool hasPair = hand.Exists(c => c.suit == playedCard.suit && c.rank == pairRank);
    
        if (hasPair)
        {
            int bonus = (playedCard.suit == trumpSuit) ? 40 : 20;
           Debug.Log($"МАРЬЯЖ! +{bonus} очков!");
           return bonus;
        }
       return 0;
    }
    // Проверка: включены ли жесткие правила (колода пуста или закрыта)
    private bool IsStrictRulesActive() => isDeckClosed || deck.Count == 0;

    // Возвращает список карт из руки, которыми разрешено ответить на leadCard
    private List<Card> GetValidResponses(List<Card> hand, Card leadCard)
    {
        if (!IsStrictRulesActive() || leadCard == null)
            return new List<Card>(hand);

        // 1. Ищем карты в масть захода
        List<Card> sameSuit = hand.FindAll(c => c.suit == leadCard.suit);
        if (sameSuit.Count != 0)
        {
            // Если есть карты старше зашедшей — по правилам 66 обязаны бить старшей!
            List<Card> higherSameSuit = sameSuit.FindAll(c => c.GetPower() > leadCard.GetPower());
            return higherSameSuit.Count != 0 ? higherSameSuit : sameSuit;
        }

        // 2. Если масти нет — обязаны бить козырем
        List<Card> trumps = hand.FindAll(c => c.suit == trumpSuit);
        if (trumps.Count != 0)
            return trumps;

        // 3. Если нет ни масти, ни козыря — можно сбросить любую карту
        return new List<Card>(hand);
    }

    // Осмысленный выбор карты ботом, когда он ЗАХОДИТ первым
    private Card ChooseEnemyLeadCard()
    {
        // 1. Проверяем, есть ли у бота Марьяж (Король + Дама)
        foreach (Card c in enemyHand)
        {
            if (c.rank == Rank.King || c.rank == Rank.Queen)
            {
                Rank pair = (c.rank == Rank.King) ? Rank.Queen : Rank.King;
                if (enemyHand.Exists(other => other.suit == c.suit && other.rank == pair))
                    return c; // Бот заходит с марьяжа!
            }
        }

        // 2. Если в колоде еще есть карты — бот бережет козыри и ходит с самой дешевой некозырной карты
        List<Card> nonTrumps = enemyHand.FindAll(c => c.suit != trumpSuit);
        if (!IsStrictRulesActive() && nonTrumps.Count != 0)
        {
            nonTrumps.Sort((a, b) => a.GetPower().CompareTo(b.GetPower()));
            return nonTrumps[0];
        }

        // 3. Во второй фазе — ходит с самого старшего туза/десятки, чтобы забрать очки
        List<Card> sorted = new List<Card>(enemyHand);
        sorted.Sort((a, b) => b.GetPower().CompareTo(a.GetPower()));
        return sorted[0];
    }

    // Осмысленный выбор карты ботом, когда он ОТВЕЧАЕТ на карту игрока
    private Card ChooseEnemyResponseCard(Card playerLead)
    {
        List<Card> valid = GetValidResponses(enemyHand, playerLead);
        int trickValue = playerLead.GetPoints();

        // Ищем карты, которыми бот может побить карту игрока
        List<Card> winningCards = valid.FindAll(c => !DoesLeadWinTrick(playerLead, c));

        if (winningCards.Count != 0)
        {
            // Сортируем от самой дешевой бьющей карты к самой дорогой
            winningCards.Sort((a, b) => a.GetPower().CompareTo(b.GetPower()));

            // Если взятка жирная (Туз/Десятка) или козырь не требуется — забираем минимальной подходящей картой
            if (trickValue >= 10 || winningCards[0].suit != trumpSuit)
                return winningCards[0];
        }

        // Если побить нечем или тратить козырь на мелкую карту невыгодно — сбрасываем самый дешевый мусор
        valid.Sort((a, b) => a.GetPower().CompareTo(b.GetPower()));
        return valid[0];
    }


    private void CheckWinCondition()
    {
        if (playerScore >= targetScore)
        {
            isRoundOver = true;
            RenderTable();
            UpdateTableHUD();
            Debug.Log($"ПОБЕДА В СМЕНЕ {shiftNumber}! Выберите трофеи на столе.");
            ShowShiftChangeChoices();
        }
        else if (enemyScore >= targetScore)
        {
            isRoundOver = true;
            RenderTable();
            UpdateTableHUD();
            Debug.Log("ПОРАЖЕНИЕ! Враг набрал нужную сумму первым.");
            StartCoroutine(RestartRunAfterDelay());
        }
        else if (playerHand.Count == 0 && isDeckClosed)
        {
            // Игрок пошел ва-банк, карты на руках кончились, а очков не хватило -> мгновенный проигрыш!
            isRoundOver = true;
            RenderTable();
            UpdateTableHUD();
            Debug.Log("ПРОВАЛ ВА-БАНКА! Карты кончились, а цель не достигнута.");
            StartCoroutine(RestartRunAfterDelay());
        }
        else if (playerHand.Count == 0 && deck.Count == 0)
        {
            // Обычная игра без ва-банка: карты кончились, тасуем колоду заново
            Debug.Log("Карты кончились! Новая раздача в этой же смене...");
            StartCoroutine(DealNextHandInSameShift());
        }
    }

    private IEnumerator DealNextHandInSameShift()
    {
        isBusy = true;
        yield return new WaitForSeconds(1.2f);

        playerHand.Clear();
        enemyHand.Clear();

        deck.LoadFromList(masterDeck);
        deck.Shuffle();

        isDeckClosed = false;
        hasRedealOccurred = true;
        currentEnemyLeadCard = null;
        if (spawnedEnemyLeadObj != null) Destroy(spawnedEnemyLeadObj);

        trumpCard = deck.PeekBottom();
        trumpSuit = trumpCard.suit;

        RenderTable();
        UpdateTableHUD();
        yield return StartCoroutine(DealInitialHandRoutine());

        if (!isRoundOver && !isPlayerTurnToLead && enemyHand.Count != 0)
        {
            StartCoroutine(EnemyLeadTurnRoutine());
        }
    }
    private void ShowShiftChangeChoices()
    {
        if (playerScale != null) playerScale.SetHidden(true);
        if (enemyScale != null) enemyScale.SetHidden(true);
        isDeckHidden = true;
        choicesRemaining = isDeckClosed ? 2 : 1;
        UpdateTableHUD();
        List<Artifact> pool = Artifact.GetAllAvailableArtifacts();
        pool.RemoveAll(a => activeArtifacts.Exists(owned => owned.artifactName == a.artifactName));

        int choicesCount = Mathf.Min(3, pool.Count);
        if (choicesCount == 0)
        {
            AdvanceToNextShift();
            return;
        }

        for (int i = 0; i != choicesCount; i++)
        {
            int rndIndex = Random.Range(0, pool.Count);
            Artifact chosen = pool[rndIndex];
            pool.RemoveAt(rndIndex);

            Vector3 shopPos = new Vector3((i - 1) * 1.2f, 0.25f, 0f);
            GameObject shopObj = Instantiate(artifactPrefab, shopPos, Quaternion.identity);
            ArtifactView view = shopObj.GetComponent(typeof(ArtifactView)) as ArtifactView;
            view.Setup(chosen, shopPos, this, true);
            spawnedShopObjects.Add(shopObj);
        }
    }
    public void OnArtifactChosen(Artifact chosenArtifact)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.PlayArtifactPick();

        foreach (var obj in spawnedShopObjects)
        {
            if (obj == null) continue;
            ArtifactView view = obj.GetComponent(typeof(ArtifactView)) as ArtifactView;
            if (view != null && view.artifactData == chosenArtifact)
            {
                Destroy(obj);
            }
        }

        if (chosenArtifact is DeckTool tool)
        {
            OpenDeckModificationTable(tool);
            return;
        }

        activeArtifacts.Add(chosenArtifact);
        FinishOneShopChoice();
    }
    private void FinishOneShopChoice()
    {
        choicesRemaining--;
        RenderTable();
        UpdateTableHUD();

        bool anyLeftOnTable = spawnedShopObjects.Exists(obj => obj != null);
        if (choicesRemaining <= 0 || !anyLeftOnTable)
        {
            foreach (var obj in spawnedShopObjects)
            {
                if (obj != null) Destroy(obj);
            }
            spawnedShopObjects.Clear();
            AdvanceToNextShift();
        }
    }
    public void OpenDeckModificationTable(DeckTool tool)
    {
        activeToolBeingUsed = tool;

        // Прячем оставшиеся жетоны пересменки, освобождая центр стола
        foreach (var obj in spawnedShopObjects)
        {
            if (obj != null) obj.SetActive(false);
        }

        if (tableHudText != null)
            tableHudText.text = $"<color=#FFD27D>{tool.artifactName.ToUpper()}</color>\n{tool.description} (Выберите карту)";

        foreach (var obj in spawnedDeckModCards)
        {
            if (obj != null) Destroy(obj);
        }
        spawnedDeckModCards.Clear();

        // Раскладываем постоянную колоду в 2 ряда на столе
        int totalCards = masterDeck.Count;
        int cardsPerRow = Mathf.CeilToInt(totalCards / 2f);
        float maxRowWidth = 3.8f;

        for (int i = 0; i != totalCards; i++)
        {
            int row = i / cardsPerRow;
            int col = i % cardsPerRow;
            int countInRow = (row == 0) ? cardsPerRow : (totalCards - cardsPerRow);

            float stepX = (countInRow != 1) ? (maxRowWidth / (countInRow - 1)) : 0f;
            float posX = -(maxRowWidth / 2f) + (col * stepX);
            float posZ = (row == 0) ? 0.35f : -0.75f;
            float posY = 0.14f + (col * 0.008f) + (row * 0.004f);

            Vector3 cardPos = new Vector3(posX, posY, posZ);
            Quaternion cardRot = Quaternion.Euler(0f, 0f, 0f);

            GameObject cardObj = Instantiate(cardPrefab, cardPos, cardRot);
            CardView view = cardObj.GetComponent(typeof(CardView)) as CardView;
            view.Setup(masterDeck[i], cardPos, cardRot, this, false, false, false, true, true);

            spawnedDeckModCards.Add(cardObj);
        }
    }

    public void OnCardSelectedForMod(Card targetCard)
    {
        if (activeToolBeingUsed == null || targetCard == null) return;

        if (AudioManager.Instance != null) AudioManager.Instance.PlayArtifactPick();

        activeToolBeingUsed.ApplyToCard(targetCard, masterDeck);

        foreach (var obj in spawnedDeckModCards)
        {
            if (obj != null) Destroy(obj);
        }
        spawnedDeckModCards.Clear();

        activeToolBeingUsed = null;

        foreach (var obj in spawnedShopObjects)
        {
            if (obj != null) obj.SetActive(true);
        }

        FinishOneShopChoice();
    }

    private void AdvanceToNextShift()
    {
        shiftNumber++;
        targetScore += 35;
        StartNewRound();
    }

    private IEnumerator RestartRunAfterDelay()
    {
        yield return new WaitForSeconds(2.5f);
        activeArtifacts.Clear();
        shiftNumber = 1;
        targetScore = 66;
        BuildMasterDeck();
        StartNewRound();
    }
    public void UpdateTableHUD()
    {
        if (tableHudText == null) return;

        string status;
        if (isRoundOver)
        {
            if (playerScore >= targetScore)
                status = $"ПЕРЕСМЕНКА (Осталось выбрать: {choicesRemaining})";
            else if (isDeckClosed && playerHand.Count == 0)
                status = "<color=#FF5555>ПРОВАЛ ВА-БАНКА! (Начинаем заново...)</color>";
            else
                status = "<color=#FF5555>ПОРАЖЕНИЕ! (Начинаем заново...)</color>";
        }
        else
        {
            string deckState = isDeckClosed ? " <color=#FFD27D>[ВА-БАНК: 2 трофея]</color>" : "";
            status = $"Козырь: {trumpSuit}{deckState}";
        }

        tableHudText.text = $"Смена: {shiftNumber}\n{status}";
    }

    public void ShowArtifactTooltip(Artifact artifact)
    {
        if (tooltipPanel == null || tooltipText == null || artifact == null) return;
        tooltipPanel.SetActive(true);
        tooltipText.text = $"<size=125%><b><color=#FFD27D>{artifact.artifactName}</color></b></size>\n{artifact.description}";
    }

    public void HideTooltip()
    {
        if (tooltipPanel != null)
            tooltipPanel.SetActive(false);
    }

}
