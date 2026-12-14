using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using MoreMountains.Feedbacks;

// Definimos todas las fases posibles del combate
public enum BattleState
{
    Start,
    RouletteSpin,
    DiceRoll,
    PlayerTurn,
    EnemyTurn,
    Won,
    Lost
}

public class TurnManager : MonoBehaviour
{
    [Header("Estado Actual")]
    public BattleState state;

    [Header("Referencias")]
    public RouletteManager rouletteManager;
    public EnemyController enemyController;
    public HealthSystem playerHealth; 
    public DiceManager diceManager;

    [Header("Interfaz de Usuario")]
    public Button endTurnButton;
    public TextMeshProUGUI turnBannerText;

    [Header("Feel Feedbacks")]
    public MMF_Player turnBannerFeedback;
    public MMF_Player victoryFeedback;
    public MMF_Player defeatFeedback;

    public const int BaseRouletteSpinsPerTurn = 2;
    public const int BaseAbilitiesPerTurn = 2;

    private HealthSystem enemyHealth;
    private GameObject endOfBattlePanel;
    private ConsumableBeltUI consumableBeltUI;
    private RelicHUD relicHUD;
    private EnemyIntentUI enemyIntentUI;
    private PauseMenuController pauseMenuController;

    private bool hasRolledDiceThisTurn = false;
    private bool hasTriggeredTurnStartRelicsThisTurn = false;
    private int abilitiesPlayedThisTurn = 0;

    public int CurrentTurnNumber { get; private set; } = 0;
    public int AbilitiesPlayedThisTurn => abilitiesPlayedThisTurn;
    public int MaxAbilitiesPerTurn => BaseAbilitiesPerTurn;
    public bool HasRolledDiceThisTurn => hasRolledDiceThisTurn;

    private void Awake()
    {
        if (enemyController != null)
        {
            enemyHealth = enemyController.GetComponent<HealthSystem>();
        }

        pauseMenuController = GetComponent<PauseMenuController>();
        if (pauseMenuController == null)
        {
            pauseMenuController = gameObject.AddComponent<PauseMenuController>();
        }

        consumableBeltUI = GetComponent<ConsumableBeltUI>();
        if (consumableBeltUI == null)
        {
            consumableBeltUI = gameObject.AddComponent<ConsumableBeltUI>();
        }

        relicHUD = FindFirstObjectByType<RelicHUD>();
        if (relicHUD == null)
        {
            relicHUD = gameObject.AddComponent<RelicHUD>();
        }

        enemyIntentUI = FindFirstObjectByType<EnemyIntentUI>();
        if (enemyIntentUI == null)
        {
            enemyIntentUI = gameObject.AddComponent<EnemyIntentUI>();
        }
    }

    private void OnEnable()
    {
        if (playerHealth != null) playerHealth.OnDied += HandleUnitDied;
        if (enemyHealth != null) enemyHealth.OnDied += HandleUnitDied;
        KeybindManager.OnKeybindsChanged += RefreshEndTurnButtonLabel;
    }

    private void OnDisable()
    {
        if (playerHealth != null) playerHealth.OnDied -= HandleUnitDied;
        if (enemyHealth != null) enemyHealth.OnDied -= HandleUnitDied;
        KeybindManager.OnKeybindsChanged -= RefreshEndTurnButtonLabel;
    }

    private void Update()
    {
        if (Time.timeScale == 0f) return;
        if (pauseMenuController != null && pauseMenuController.IsPaused) return;
        if (state == BattleState.Won || state == BattleState.Lost || state == BattleState.Start) return;

        // 1. Atajo de teclado para Girar la Ruleta (por defecto Espacio)
        if (KeybindManager.WasSpinPressedThisFrame() && CanSpinRouletteNow())
        {
            rouletteManager.SpinRoulette();
            return;
        }

        // 2. Atajo de teclado para Terminar Turno (por defecto E)
        if (KeybindManager.WasEndTurnPressedThisFrame() &&
            state == BattleState.PlayerTurn &&
            (rouletteManager == null || !rouletteManager.IsSpinning))
        {
            OnEndTurnButton();
            return;
        }

        // 3. Atajos de teclado 1-9 para aplicar los dados del Dadopool en orden de izquierda a derecha
        if (state == BattleState.PlayerTurn &&
            (rouletteManager == null || !rouletteManager.IsSpinning) &&
            CanExecuteAbilityNow() &&
            diceManager != null)
        {
            for (int i = 0; i < KeybindManager.MaxDiceHotkeys; i++)
            {
                if (!KeybindManager.WasDiceHotkeyPressedThisFrame(i)) continue;

                List<DiceDraggable> orderedDice = diceManager.GetAvailableTableDiceOrderedLeftToRight();
                if (i >= 0 && i < orderedDice.Count)
                {
                    AbilitySlot targetSlot = GetActivePlayableAbilitySlot();
                    if (targetSlot != null)
                    {
                        targetSlot.TryApplyDice(orderedDice[i]);
                    }
                }
                break;
            }
        }
    }

    private AbilitySlot GetActivePlayableAbilitySlot()
    {
        if (rouletteManager != null && rouletteManager.playableSlots != null)
        {
            foreach (AbilitySlot slot in rouletteManager.playableSlots)
            {
                if (slot != null && slot.IsReadyToReceiveDice)
                {
                    return slot;
                }
            }
        }

        AbilitySlot fallback = FindFirstObjectByType<AbilitySlot>();
        return (fallback != null && fallback.IsReadyToReceiveDice) ? fallback : null;
    }

    public bool CanExecuteAbilityNow()
    {
        return state == BattleState.PlayerTurn && abilitiesPlayedThisTurn < MaxAbilitiesPerTurn;
    }

    public bool CanSpinRouletteForNextAbility()
    {
        return abilitiesPlayedThisTurn < MaxAbilitiesPerTurn &&
               rouletteManager != null &&
               rouletteManager.RemainingSpinsThisTurn > 0;
    }

    public bool CanSpinRouletteNow()
    {
        if (rouletteManager == null || rouletteManager.IsSpinning) return false;
        if (rouletteManager.RemainingSpinsThisTurn <= 0) return false;
        if (abilitiesPlayedThisTurn >= MaxAbilitiesPerTurn) return false;
        return state == BattleState.RouletteSpin || state == BattleState.PlayerTurn;
    }

    private void Start()
    {
        ConfigureResponsiveCombatLayout();
        EnsureBannerUIExists();
        state = BattleState.Start;
        if (endTurnButton != null) endTurnButton.interactable = false;
        if (rouletteManager != null) rouletteManager.EnableRouletteButton(false);
        StartCoroutine(SetupBattle());
    }

    private void ConfigureResponsiveCombatLayout()
    {
        Canvas mainCanvas = FindFirstObjectByType<Canvas>();
        if (mainCanvas != null && mainCanvas.TryGetComponent(out CanvasScaler scaler))
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        // 1. Ruleta arriba en el centro
        if (rouletteManager != null && rouletteManager.rouletteWheel != null)
        {
            rouletteManager.rouletteWheel.anchoredPosition = new Vector2(0f, 235f);
            rouletteManager.rouletteWheel.sizeDelta = new Vector2(210f, 210f);
            rouletteManager.sliceRadius = 66f;
            rouletteManager.ConfigureDynamicSegments(rouletteManager.targetSegmentCount);
            rouletteManager.SyncPointerPosition();
        }

        // 2. Ranura de Habilidad Activa justo debajo de la Ruleta (centro de la pantalla, bien visible)
        if (rouletteManager != null && rouletteManager.playableSlots != null)
        {
            for (int i = 0; i < rouletteManager.playableSlots.Count; i++)
            {
                AbilitySlot slot = rouletteManager.playableSlots[i];
                if (slot != null && slot.TryGetComponent(out RectTransform slotRt))
                {
                    slotRt.anchorMin = new Vector2(0.5f, 0.5f);
                    slotRt.anchorMax = new Vector2(0.5f, 0.5f);
                    slotRt.pivot = new Vector2(0.5f, 0.5f);
                    slotRt.anchoredPosition = new Vector2(0f, -160f);
                    slotRt.sizeDelta = new Vector2(520f, 115f);
                }
            }
        }

        // 3. Mesa de dados (Dadopool) debajo de la ranura de habilidad
        if (diceManager != null && diceManager.diceSpawnArea != null)
        {
            if (diceManager.diceSpawnArea.TryGetComponent(out RectTransform diceAreaRt))
            {
                diceAreaRt.anchorMin = new Vector2(0.5f, 0.5f);
                diceAreaRt.anchorMax = new Vector2(0.5f, 0.5f);
                diceAreaRt.pivot = new Vector2(0.5f, 0.5f);
                diceAreaRt.anchoredPosition = new Vector2(0f, -345f);
                diceAreaRt.sizeDelta = new Vector2(880f, 135f);
            }
            if (diceManager.diceSpawnArea.TryGetComponent(out HorizontalLayoutGroup hlg))
            {
                hlg.spacing = 18f;
                hlg.childAlignment = TextAnchor.MiddleCenter;
            }
        }

        // 4. Botón de Finalizar Turno abajo a la derecha (dentro del área segura)
        if (endTurnButton != null)
        {
            if (endTurnButton.TryGetComponent(out RectTransform endBtnRt))
            {
                endBtnRt.anchorMin = new Vector2(0.5f, 0.5f);
                endBtnRt.anchorMax = new Vector2(0.5f, 0.5f);
                endBtnRt.pivot = new Vector2(0.5f, 0.5f);
                endBtnRt.anchoredPosition = new Vector2(783f, -460f);
                endBtnRt.sizeDelta = new Vector2(280f, 70f);
            }
            if (endTurnButton.TryGetComponent(out Image btnImg))
            {
                btnImg.color = new Color(0.20f, 0.68f, 0.32f, 1f);
            }
            RefreshEndTurnButtonLabel();
        }
    }

    private void RefreshEndTurnButtonLabel()
    {
        if (endTurnButton == null) return;
        TextMeshProUGUI btnTmp = endTurnButton.GetComponentInChildren<TextMeshProUGUI>();
        if (btnTmp != null)
        {
            string endKey = KeybindManager.GetFormattedKey(CombatKeyAction.EndTurn);
            btnTmp.text = $"<b>FINALIZAR TURNO [{endKey}] >></b>";
            btnTmp.fontSize = 20.5f;
            btnTmp.color = Color.white;
        }
    }

    private void EnsureBannerUIExists()
    {
        if (turnBannerText != null) return;

        Canvas mainCanvas = FindFirstObjectByType<Canvas>();
        if (mainCanvas == null) return;

        Transform existing = mainCanvas.transform.Find("TurnStatusBanner");
        if (existing != null && existing.TryGetComponent(out TextMeshProUGUI existingTmp))
        {
            turnBannerText = existingTmp;
            return;
        }

        GameObject bannerObj = new GameObject("TurnStatusBanner", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        bannerObj.transform.SetParent(mainCanvas.transform, false);

        RectTransform rt = bannerObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0f, -15f);
        rt.sizeDelta = new Vector2(760f, 50f);

        turnBannerText = bannerObj.GetComponent<TextMeshProUGUI>();
        turnBannerText.alignment = TextAlignmentOptions.Center;
        turnBannerText.fontSize = 24f;
        turnBannerText.color = new Color(1f, 0.92f, 0.55f, 1f);
        turnBannerText.outlineWidth = 0.25f;
        turnBannerText.outlineColor = Color.black;
        turnBannerText.raycastTarget = false;

        EnsureTurnFeelFeedbacks();
    }

    private void EnsureTurnFeelFeedbacks()
    {
        if (turnBannerFeedback == null && turnBannerText != null)
            turnBannerFeedback = FeelFeedbackFactory.CreatePunchScalePlayer(gameObject, turnBannerText.transform, 1.08f, 0.16f, "Feel_TurnBanner");
        if (victoryFeedback == null && turnBannerText != null)
            victoryFeedback = FeelFeedbackFactory.CreateSquashStretchPlayer(gameObject, turnBannerText.transform, 1.25f, 0.3f, "Feel_Victory");
        if (defeatFeedback == null && turnBannerText != null)
            defeatFeedback = FeelFeedbackFactory.CreateCombatImpactPlayer(gameObject, turnBannerText.transform, 0.25f, 0.25f, 0.05f, 8f, "Feel_Defeat");
    }

    private void SetBannerMessage(string message)
    {
        if (turnBannerText != null)
        {
            turnBannerText.text = message;
            turnBannerFeedback?.PlayFeedbacks();
        }
    }

    private IEnumerator SetupBattle()
    {
        Debug.Log("Configurando la batalla... Repartiendo cartas/dados iniciales.");
        CurrentTurnNumber = 0;
        ApplyGameManagerProgression();

        if (RelicManager.Instance != null)
        {
            RelicManager.Instance.TriggerStartCombat(playerHealth, enemyController);
        }

        // Planificar la primera intención del enemigo antes de que el jugador gire la ruleta o tire dados
        if (enemyController != null)
        {
            enemyController.PlanNextAction();
            if (enemyIntentUI != null)
            {
                enemyIntentUI.Initialize(enemyController);
            }
        }

        if (consumableBeltUI != null)
        {
            consumableBeltUI.Initialize(this, diceManager);
        }

        string rivalName = enemyController != null ? enemyController.enemyName : "Enemigo";
        bool isBoss = enemyController != null && enemyController.enemyType == EnemyType.Boss;
        bool isElite = enemyController != null && !isBoss && enemyController.isEliteInstance;
        int floorNum = GameManager.Instance != null ? GameManager.Instance.currentFloor : 1;
        int totalFloors = GameManager.Instance != null ? GameManager.Instance.totalFloors : 3;
        int roomNum = GameManager.Instance != null ? GameManager.Instance.currentRoom : 1;
        int maxRooms = GameManager.Instance != null ? GameManager.Instance.maxRooms : 6;
        string bossTag = isBoss ? " <color=#FF6666>[JEFE]</color>" : (isElite ? " <color=#FFB84D>[ÉLITE]</color>" : "");
        SetBannerMessage($"Piso {floorNum}/{totalFloors} · Sala {roomNum}/{maxRooms}{bossTag} — ¡Combate contra {rivalName}!");
        
        yield return new WaitForSeconds(1f);
        
        StartCoroutine(RoulettePhase());
    }

    private void ApplyGameManagerProgression()
    {
        if (GameManager.Instance == null) return;

        GameManager gm = GameManager.Instance;
        gm.InitializeCatalogsIfNeeded();

        if (playerHealth != null)
        {
            playerHealth.InitializeHealth(gm.playerMaxHealth, gm.playerCurrentHealth);
        }

        if (rouletteManager != null && gm.equippedRouletteAbilities.Count > 0)
        {
            rouletteManager.playerDeck = new System.Collections.Generic.List<AbilitySO>(gm.equippedRouletteAbilities);
            rouletteManager.ConfigureDynamicSegments(gm.rouletteSegmentCount);
            rouletteManager.PopulateSlicesFromDeck();
        }

        if (enemyController != null)
        {
            EnemySO selectedEnemy = gm.SelectEncounterEnemy();
            if (selectedEnemy != null)
            {
                enemyController.SetupEnemy(selectedEnemy);
                if (gm.isCurrentEncounterElite)
                {
                    enemyController.ApplyEliteScaling();
                }
                enemyController.ApplyFloorScaling(gm.currentFloor);
                if (enemyHealth == null) enemyHealth = enemyController.GetComponent<HealthSystem>();
            }
            else if (enemyHealth != null)
            {
                // Respaldo de seguridad si la pool estuviera completamente vacía
                enemyController.enemyName = "Esbirro Goblin";
                enemyController.baseAttackDamage = 6;
                enemyController.defendShieldAmount = 4;
                enemyController.poisonStacksToApply = 2;
                enemyHealth.InitializeHealth(22);
            }
        }
    }

    private IEnumerator RoulettePhase()
    {
        if (EvaluateBattleOutcome()) yield break;

        // Al iniciar el turno de Kael, se limpia el escudo temporal del turno previo y se procesa el Veneno inicial
        if (playerHealth != null)
        {
            playerHealth.ClearShield();
            playerHealth.ProcessStartOfTurnEffects();
        }

        if (EvaluateBattleOutcome()) yield break;

        CurrentTurnNumber++;
        hasRolledDiceThisTurn = false;
        hasTriggeredTurnStartRelicsThisTurn = false;
        abilitiesPlayedThisTurn = 0;
        state = BattleState.RouletteSpin;

        string spinKey = KeybindManager.GetFormattedKey(CombatKeyAction.SpinRoulette);
        Debug.Log($"Fase 1 (Turno {CurrentTurnNumber}): Girando la Ruleta de Habilidades...");

        if (rouletteManager != null)
        {
            int bonusSpins = RelicManager.Instance != null ? RelicManager.Instance.GetBonusRouletteSpins() : 0;
            rouletteManager.ResetTurnSpins(bonusSpins, BaseRouletteSpinsPerTurn);

            if (rouletteManager.playableSlots != null)
            {
                foreach (AbilitySlot slot in rouletteManager.playableSlots)
                {
                    if (slot != null) slot.PrepareForRouletteSpin();
                }
            }
            rouletteManager.EnableRouletteButton(true);
            SetBannerMessage($"Turno {CurrentTurnNumber} — Pulsa [{spinKey}] o haz clic en la Ruleta (Giros: {rouletteManager.RemainingSpinsThisTurn} | Jugadas: 0/{MaxAbilitiesPerTurn})");
        }
        else
        {
            SetBannerMessage($"Turno {CurrentTurnNumber} — Fase 1: Haz clic en la Ruleta o pulsa [{spinKey}]");
        }

        yield break;
    }

    public void OnRouletteSpinFinished()
    {
        if (state == BattleState.Won || state == BattleState.Lost) return;

        // Solo se tiran los dados UNA vez por turno (tras el primer giro del turno)
        if (!hasRolledDiceThisTurn)
        {
            ContinueToDicePhase();
        }
        else
        {
            state = BattleState.PlayerTurn;
            RefreshPlayerTurnControlsAndBanner();
        }
    }

    public void ContinueToDicePhase()
    {
        if (state == BattleState.Won || state == BattleState.Lost) return;
        StartCoroutine(DiceRollPhase());
    }

    private IEnumerator DiceRollPhase()
    {
        if (EvaluateBattleOutcome()) yield break;

        if (!hasRolledDiceThisTurn)
        {
            state = BattleState.DiceRoll;
            Debug.Log("Fase 2: Lanzando el Dadopool (única tirada del turno)...");
            SetBannerMessage("Fase 2: Lanzando dados del Dadopool...");

            if (diceManager != null)
            {
                diceManager.RollAllDice();
            }
            hasRolledDiceThisTurn = true;

            yield return new WaitForSeconds(0.6f);
        }

        PlayerPhase();
    }

    private void PlayerPhase()
    {
        if (EvaluateBattleOutcome()) return;

        state = BattleState.PlayerTurn;
        Debug.Log("Fase 3: Turno del Jugador. Esperando interacciones Drag & Drop o Teclado...");

        if (!hasTriggeredTurnStartRelicsThisTurn && RelicManager.Instance != null)
        {
            hasTriggeredTurnStartRelicsThisTurn = true;
            RelicManager.Instance.TriggerPlayerTurnStart(CurrentTurnNumber, playerHealth, enemyController);
        }

        RefreshPlayerTurnControlsAndBanner();
    }

    public void NotifyAbilityExecutedInTurn()
    {
        abilitiesPlayedThisTurn = Mathf.Min(MaxAbilitiesPerTurn, abilitiesPlayedThisTurn + 1);
        if (state == BattleState.PlayerTurn)
        {
            RefreshPlayerTurnControlsAndBanner();
        }
    }

    private void RefreshPlayerTurnControlsAndBanner()
    {
        if (state == BattleState.Won || state == BattleState.Lost) return;

        bool canSpinAgain = CanSpinRouletteNow();
        if (rouletteManager != null)
        {
            rouletteManager.EnableRouletteButton(canSpinAgain);
        }

        if (endTurnButton != null)
        {
            endTurnButton.interactable = state == BattleState.PlayerTurn && (rouletteManager == null || !rouletteManager.IsSpinning);
        }

        string spinKey = KeybindManager.GetFormattedKey(CombatKeyAction.SpinRoulette);
        string endKey = KeybindManager.GetFormattedKey(CombatKeyAction.EndTurn);
        int spinsLeft = rouletteManager != null ? rouletteManager.RemainingSpinsThisTurn : 0;

        bool activeSlotAlreadyUsed = false;
        if (rouletteManager != null && rouletteManager.playableSlots != null)
        {
            foreach (AbilitySlot slot in rouletteManager.playableSlots)
            {
                if (slot != null && slot.IsUsed)
                {
                    activeSlotAlreadyUsed = true;
                    break;
                }
            }
        }

        if (abilitiesPlayedThisTurn >= MaxAbilitiesPerTurn)
        {
            SetBannerMessage($"Jugadas completadas ({abilitiesPlayedThisTurn}/{MaxAbilitiesPerTurn}) — Pulsa [{endKey}] o Finalizar Turno");
        }
        else if (activeSlotAlreadyUsed && canSpinAgain)
        {
            SetBannerMessage($"¡Habilidad {abilitiesPlayedThisTurn}/{MaxAbilitiesPerTurn} jugada! Gira de nuevo ([{spinKey}], quedan {spinsLeft}) o termina ([{endKey}])");
        }
        else if (canSpinAgain)
        {
            SetBannerMessage($"Tu Turno ({abilitiesPlayedThisTurn}/{MaxAbilitiesPerTurn} jugadas | {spinsLeft} giro(s) disp.): Usa dados [1-9], gira [{spinKey}] o termina [{endKey}]");
        }
        else
        {
            SetBannerMessage($"Tu Turno ({abilitiesPlayedThisTurn}/{MaxAbilitiesPerTurn} jugadas): Arrastra dados / [1-9] o pulsa [{endKey}] para terminar");
        }

        if (consumableBeltUI != null) consumableBeltUI.RefreshUI();
        if (rouletteManager != null && rouletteManager.playableSlots != null)
        {
            foreach (AbilitySlot slot in rouletteManager.playableSlots)
            {
                if (slot != null) slot.RefreshSlotPreview();
            }
        }
    }

    // Este método se llama desde el botón "EndTurnButton" en la UI de Unity (OnClick) o con la tecla E
    public void OnEndTurnButton()
    {
        if (state != BattleState.PlayerTurn) return;
        if (rouletteManager != null && rouletteManager.IsSpinning) return;

        AudioManager.Instance?.PlayButtonClick();
        if (endTurnButton != null) endTurnButton.interactable = false;
        if (rouletteManager != null)
        {
            rouletteManager.EnableRouletteButton(false);
            if (rouletteManager.playableSlots != null)
            {
                foreach (AbilitySlot slot in rouletteManager.playableSlots)
                {
                    if (slot != null && !slot.IsUsed)
                    {
                        slot.ReturnAllSlottedDice();
                    }
                }
            }
        }

        int unusedDiceCount = diceManager != null ? diceManager.GetUnusedDiceCount() : 0;
        if (RelicManager.Instance != null)
        {
            RelicManager.Instance.TriggerPlayerTurnEnd(CurrentTurnNumber, playerHealth, enemyController, unusedDiceCount);
        }
        
        if (diceManager != null)
        {
            diceManager.ClearDice();
            Debug.Log("Mesa limpiada: dados sobrantes destruidos.");
        }

        if (playerHealth != null)
        {
            playerHealth.ProcessEndOfTurnEffects();
        }

        state = BattleState.EnemyTurn;
        if (consumableBeltUI != null) consumableBeltUI.RefreshUI();

        StartCoroutine(EnemyPhase());
    }

    private IEnumerator EnemyPhase()
    {
        if (EvaluateBattleOutcome()) yield break;

        state = BattleState.EnemyTurn;
        Debug.Log("Fase 4: Turno del Enemigo.");
        string rivalName = enemyController != null ? enemyController.enemyName : "Enemigo";
        SetBannerMessage($"Turno de {rivalName}...");

        if (enemyController != null)
        {
            // 1. El enemigo sufre sus efectos de inicio de turno (Veneno)
            enemyController.ProcessStartOfTurnEffects();
            yield return new WaitForSeconds(0.8f); 

            if (EvaluateBattleOutcome()) yield break;

            // 2. La IA enemiga decide y ejecuta su acción (Atacar, Defender o Envenenar)
            if (playerHealth != null && enemyHealth != null && !enemyHealth.IsDead)
            {
                enemyController.ExecuteAITurn(playerHealth);
                SetBannerMessage(enemyController.LastActionDescription);
            }
            yield return new WaitForSeconds(1.2f);

            // 3. Al finalizar el turno del enemigo decaen sus estados (Stun, Debilidad, Vulnerabilidad)
            enemyController.ProcessEndOfTurnEffects();

            // 4. Planifica por adelantado su siguiente acción para el nuevo turno del jugador
            if (enemyHealth == null || !enemyHealth.IsDead)
            {
                enemyController.PlanNextAction();
            }
        }

        if (EvaluateBattleOutcome()) yield break;

        // 3. Volvemos a empezar el bucle para el jugador
        StartCoroutine(RoulettePhase());
    }

    private void HandleUnitDied(HealthSystem deadUnit)
    {
        EvaluateBattleOutcome();
    }

    public bool EvaluateBattleOutcome()
    {
        if (state == BattleState.Won || state == BattleState.Lost) return true;

        int eHp = enemyHealth != null ? enemyHealth.CurrentHealth : 1;
        int pHp = playerHealth != null ? playerHealth.CurrentHealth : 1;

        CheckBattleEnd(eHp, pHp);
        return state == BattleState.Won || state == BattleState.Lost;
    }

    public void CheckBattleEnd(int enemyHp, int playerHp)
    {
        if (state == BattleState.Won || state == BattleState.Lost) return;

        if (enemyHp <= 0)
        {
            state = BattleState.Won;
            AudioManager.Instance?.PlayVictorySound();
            victoryFeedback?.PlayFeedbacks();
            StopAllCoroutines();
            DisableCombatControls();
            Debug.Log("¡Victoria! Abriendo menú de recompensas...");
            SetBannerMessage("<color=#66FF66>¡VICTORIA! Has derrotado al enemigo.</color>");
            ShowEndOfBattleOverlay(true);
        }
        else if (playerHp <= 0)
        {
            state = BattleState.Lost;
            AudioManager.Instance?.PlayDefeatSound();
            defeatFeedback?.PlayFeedbacks();
            StopAllCoroutines();
            DisableCombatControls();
            Debug.Log("Permadeath: Has perdido todo el progreso de la partida.");
            SetBannerMessage("<color=#FF5555>DERROTA (Muerte Permanente): Tu alma pertenece al Casino.</color>");
            ShowEndOfBattleOverlay(false);
        }
    }

    private void DisableCombatControls()
    {
        if (endTurnButton != null) endTurnButton.interactable = false;
        if (rouletteManager != null) rouletteManager.EnableRouletteButton(false);
        if (diceManager != null) diceManager.ClearDice();
        if (consumableBeltUI != null) consumableBeltUI.RefreshUI();
        if (enemyIntentUI != null) enemyIntentUI.RefreshIntentDisplay(null);
    }

    private void ShowEndOfBattleOverlay(bool victory)
    {
        if (endOfBattlePanel != null) return;

        Canvas mainCanvas = FindFirstObjectByType<Canvas>();
        if (mainCanvas == null) return;

        endOfBattlePanel = new GameObject("EndOfBattleOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        endOfBattlePanel.transform.SetParent(mainCanvas.transform, false);

        RectTransform panelRt = endOfBattlePanel.GetComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0.5f, 0.5f);
        panelRt.anchorMax = new Vector2(0.5f, 0.5f);
        panelRt.sizeDelta = new Vector2(460f, 220f);
        panelRt.anchoredPosition = Vector2.zero;

        Image bg = endOfBattlePanel.GetComponent<Image>();
        bg.color = new Color(0.08f, 0.08f, 0.12f, 0.94f);

        GameObject titleObj = new GameObject("ResultTitle", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        titleObj.transform.SetParent(endOfBattlePanel.transform, false);
        RectTransform titleRt = titleObj.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0f, 0.45f);
        titleRt.anchorMax = new Vector2(1f, 0.95f);
        titleRt.offsetMin = new Vector2(20f, 0f);
        titleRt.offsetMax = new Vector2(-20f, 0f);

        int floorNum = GameManager.Instance != null ? GameManager.Instance.currentFloor : 1;
        int totalFloors = GameManager.Instance != null ? GameManager.Instance.totalFloors : GameManager.TotalDungeonFloors;
        int roomNum = GameManager.Instance != null ? GameManager.Instance.currentRoom : 1;
        bool isBoss = enemyController != null && enemyController.enemyType == EnemyType.Boss;
        bool wasElite = !isBoss && ((GameManager.Instance != null && GameManager.Instance.isCurrentEncounterElite) ||
                                    (enemyController != null && enemyController.isEliteInstance));
        int goldEarned = 25 + (roomNum * 8) + ((floorNum - 1) * 10) + (wasElite ? 20 : 0) + (isBoss ? 35 : 0);
        string eliteBonusText = wasElite ? " + Reliquia de Élite" : "";

        TextMeshProUGUI titleTmp = titleObj.GetComponent<TextMeshProUGUI>();
        titleTmp.alignment = TextAlignmentOptions.Center;
        titleTmp.fontSize = 22.5f;
        if (victory)
        {
            if (isBoss && floorNum < totalFloors)
            {
                titleTmp.text = $"<color=#66FF66><b>¡JEFE DEL PISO {floorNum} DERROTADO!</b></color>\n<size=68%>+{goldEarned} Oro + Reliquia de Jefe +15 HP\n¡Avanzas al Piso {floorNum + 1}/{totalFloors}!</size>";
            }
            else if (isBoss)
            {
                titleTmp.text = $"<color=#66FF66><b>¡REY GOBLIN DERROTADO (PISO {floorNum}/{totalFloors})!</b></color>\n<size=68%>¡Has conquistado los 3 Pisos del Casino-Mazmorra!</size>";
            }
            else
            {
                titleTmp.text = $"<color=#66FF66><b>¡PISO {floorNum} · SALA {roomNum} SUPERADA!</b></color>\n<size=70%>Recompensa: +{goldEarned} Oro{eliteBonusText}</size>";
            }
        }
        else
        {
            titleTmp.text = "<color=#FF5555><b>HAS CAÍDO EN EL CASINO</b></color>\n<size=70%>Muerte Permanente (Permadeath)</size>";
        }

        GameObject btnObj = new GameObject("ContinueButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(endOfBattlePanel.transform, false);
        RectTransform btnRt = btnObj.GetComponent<RectTransform>();
        btnRt.anchorMin = new Vector2(0.5f, 0.12f);
        btnRt.anchorMax = new Vector2(0.5f, 0.12f);
        btnRt.sizeDelta = new Vector2(280f, 50f);
        btnRt.anchoredPosition = new Vector2(0f, 20f);

        Image btnImg = btnObj.GetComponent<Image>();
        btnImg.color = victory ? new Color(0.2f, 0.65f, 0.3f, 1f) : new Color(0.7f, 0.25f, 0.25f, 1f);

        GameObject btnTextObj = new GameObject("BtnText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        btnTextObj.transform.SetParent(btnObj.transform, false);
        RectTransform btnTextRt = btnTextObj.GetComponent<RectTransform>();
        btnTextRt.anchorMin = Vector2.zero;
        btnTextRt.anchorMax = Vector2.one;
        btnTextRt.offsetMin = Vector2.zero;
        btnTextRt.offsetMax = Vector2.zero;

        TextMeshProUGUI btnTmp = btnTextObj.GetComponent<TextMeshProUGUI>();
        btnTmp.alignment = TextAlignmentOptions.Center;
        btnTmp.fontSize = 19.5f;
        btnTmp.color = Color.white;
        btnTmp.text = victory
            ? (isBoss
                ? (floorNum < totalFloors ? $"Avanzar al Piso {floorNum + 1} >>" : "Reclamar Victoria")
                : "Ir al Mapa / Recompensa")
            : "Continuar";

        Button btn = btnObj.GetComponent<Button>();
        btn.onClick.AddListener(() =>
        {
            if (GameManager.Instance != null)
            {
                if (victory)
                {
                    int remainingHp = playerHealth != null ? playerHealth.CurrentHealth : 100;
                    GameManager.Instance.OnCombatVictory(remainingHp);
                }
                else
                {
                    GameManager.Instance.OnCombatDefeatPermadeath();
                }
            }
            else
            {
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
        });
    }
}