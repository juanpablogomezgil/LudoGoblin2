using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using MoreMountains.Feedbacks;

public class AbilitySlot : MonoBehaviour, IDropHandler, IPointerEnterHandler, IPointerExitHandler
{
    // Evento desacoplado que se dispara cuando se completa y ejecuta una habilidad con sus dados
    public static event System.Action<AbilitySO, int[]> OnAbilityExecuted;

    [Header("Habilidad Asignada")]
    public AbilitySO abilityData;
    public Image abilityIcon;
    public TextMeshProUGUI slotInfoText;

    [Header("Conexión de Combate")]
    [Tooltip("El enemigo que recibirá el daño de esta habilidad")]
    public EnemyController targetEnemy;
    public HealthSystem playerHealth;
    public TurnManager turnManager;

    [Header("Feel Feedbacks")]
    public MMF_Player dropDiceFeedback;
    public MMF_Player executeFeedback;
    public MMF_Player rejectFeedback;

    private bool isUsed = false; // Controla si la ranura ya se activó en el giro actual
    private bool isImpossibleCurrentTable = false;
    private bool isHovering = false;
    private readonly List<DiceDraggable> slottedDice = new List<DiceDraggable>();

    public bool IsUsed => isUsed;
    public bool IsReadyToReceiveDice => !isUsed && abilityData != null && (turnManager == null || turnManager.CanExecuteAbilityNow());
    private Image backgroundPanelImage;
    private Outline slotOutline;
    private Image displayedAbilityIcon;

    private Canvas mainCanvas;
    private RectTransform tooltipPanel;
    private TextMeshProUGUI tooltipText;
    private HealthSystem subscribedEnemyHealth;
    private bool isSubscribedEvents = false;

    private void Awake()
    {
        backgroundPanelImage = GetComponent<Image>();
        slotOutline = GetComponent<Outline>();
        if (slotOutline == null)
        {
            slotOutline = gameObject.AddComponent<Outline>();
            slotOutline.effectDistance = new Vector2(2f, -2f);
        }

        mainCanvas = GetComponentInParent<Canvas>();
        if (mainCanvas == null) mainCanvas = FindFirstObjectByType<Canvas>();

        if (turnManager == null)
        {
            turnManager = FindFirstObjectByType<TurnManager>();
        }

        if (targetEnemy == null && turnManager != null)
        {
            targetEnemy = turnManager.enemyController;
        }

        if (playerHealth == null && turnManager != null)
        {
            playerHealth = turnManager.playerHealth;
        }

        EnsureInfoTextExists();
        EnsureAbilityIconImageExists();
        EnsureTooltipExists();
        EnsureFeelFeedbacks();
    }

    private void EnsureFeelFeedbacks()
    {
        if (dropDiceFeedback == null)
            dropDiceFeedback = FeelFeedbackFactory.CreatePunchScalePlayer(gameObject, transform, 1.08f, 0.14f, "Feel_SlotDropDice");
        if (executeFeedback == null)
            executeFeedback = FeelFeedbackFactory.CreatePunchScalePlayer(gameObject, transform, 1.15f, 0.22f, "Feel_SlotExecute");
        if (rejectFeedback == null)
            rejectFeedback = FeelFeedbackFactory.CreatePositionShakePlayer(gameObject, transform, 0.22f, 14f, 40f, Vector3.right, "Feel_SlotReject");
    }

    private void Start()
    {
        SubscribeCombatEvents();
        RefreshSlotPreview();
    }

    private void OnEnable()
    {
        SubscribeCombatEvents();
    }

    private void OnDisable()
    {
        UnsubscribeCombatEvents();
        HideTooltip();
    }

    private void SubscribeCombatEvents()
    {
        if (isSubscribedEvents) return;

        if (turnManager == null) turnManager = FindFirstObjectByType<TurnManager>();
        if (targetEnemy == null && turnManager != null) targetEnemy = turnManager.enemyController;
        if (playerHealth == null && turnManager != null) playerHealth = turnManager.playerHealth;

        DiceManager.OnDicePoolChanged += RefreshSlotPreview;
        KeybindManager.OnKeybindsChanged += RefreshSlotPreview;
        if (playerHealth != null) playerHealth.OnHealthChanged += RefreshSlotPreview;

        subscribedEnemyHealth = targetEnemy != null ? targetEnemy.GetComponent<HealthSystem>() : null;
        if (subscribedEnemyHealth != null)
        {
            subscribedEnemyHealth.OnHealthChanged += RefreshSlotPreview;
        }

        isSubscribedEvents = true;
    }

    private void UnsubscribeCombatEvents()
    {
        if (!isSubscribedEvents) return;

        DiceManager.OnDicePoolChanged -= RefreshSlotPreview;
        KeybindManager.OnKeybindsChanged -= RefreshSlotPreview;
        if (playerHealth != null) playerHealth.OnHealthChanged -= RefreshSlotPreview;
        if (subscribedEnemyHealth != null) subscribedEnemyHealth.OnHealthChanged -= RefreshSlotPreview;
        subscribedEnemyHealth = null;
        isSubscribedEvents = false;
    }

    private void EnsureAbilityIconImageExists()
    {
        if (abilityIcon != null && abilityIcon.gameObject != gameObject)
        {
            displayedAbilityIcon = abilityIcon;
        }
        else
        {
            Transform existingIcon = transform.Find("SlotAbilityIcon");
            if (existingIcon != null && existingIcon.TryGetComponent(out Image existingImg))
            {
                displayedAbilityIcon = existingImg;
            }
            else
            {
                GameObject iconObj = new GameObject("SlotAbilityIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
                iconObj.transform.SetParent(transform, false);
                displayedAbilityIcon = iconObj.GetComponent<Image>();
            }
            abilityIcon = displayedAbilityIcon;
        }

        if (displayedAbilityIcon.TryGetComponent(out LayoutElement le))
        {
            le.ignoreLayout = true;
        }

        if (displayedAbilityIcon.TryGetComponent(out RectTransform rt))
        {
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(0f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(56f, 0f);
            rt.sizeDelta = new Vector2(76f, 76f);
        }

        displayedAbilityIcon.preserveAspect = true;
        displayedAbilityIcon.raycastTarget = false;
    }

    private void EnsureInfoTextExists()
    {
        if (TryGetComponent(out HorizontalLayoutGroup hlg))
        {
            hlg.enabled = false;
        }

        if (slotInfoText == null)
        {
            slotInfoText = GetComponentInChildren<TextMeshProUGUI>();
        }

        if (slotInfoText == null)
        {
            GameObject textObj = new GameObject("SlotInfoText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
            textObj.transform.SetParent(transform, false);
            slotInfoText = textObj.GetComponent<TextMeshProUGUI>();
        }

        if (slotInfoText.TryGetComponent(out LayoutElement le))
        {
            le.ignoreLayout = true;
        }

        if (slotInfoText.TryGetComponent(out RectTransform rt))
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(44f, 0f);
            rt.sizeDelta = new Vector2(414f, 108f);
        }

        slotInfoText.alignment = TextAlignmentOptions.Center;
        slotInfoText.fontSize = 17.5f;
        slotInfoText.color = Color.white;
        slotInfoText.raycastTarget = false;
    }

    public void PrepareForRouletteSpin()
    {
        EnsureInfoTextExists();
        EnsureAbilityIconImageExists();
        if (!isUsed && slottedDice.Count > 0)
        {
            ReturnAllSlottedDice();
        }
        slottedDice.Clear();
        abilityData = null;
        isUsed = false;
        isImpossibleCurrentTable = false;

        if (backgroundPanelImage == null) backgroundPanelImage = GetComponent<Image>();
        if (backgroundPanelImage != null)
        {
            backgroundPanelImage.sprite = null;
            backgroundPanelImage.color = new Color(0.14f, 0.12f, 0.20f, 0.94f);
        }

        if (slotOutline != null)
        {
            slotOutline.effectColor = new Color(0.45f, 0.35f, 0.65f, 0.45f);
        }

        if (displayedAbilityIcon != null)
        {
            displayedAbilityIcon.sprite = null;
            displayedAbilityIcon.enabled = false;
        }

        HideTooltip();
        UpdateSlotLabel();
    }

    public void SetupSlot(AbilitySO newAbility)
    {
        EnsureInfoTextExists();
        EnsureAbilityIconImageExists();

        if (!isUsed && slottedDice.Count > 0)
        {
            ReturnAllSlottedDice();
        }
        slottedDice.Clear();
        abilityData = newAbility;
        isUsed = false;

        if (displayedAbilityIcon != null)
        {
            Sprite resolvedIcon = newAbility != null ? AbilityIconFactory.ResolveDisplayIcon(newAbility) : null;
            if (resolvedIcon != null)
            {
                displayedAbilityIcon.sprite = resolvedIcon;
                displayedAbilityIcon.type = Image.Type.Simple;
                displayedAbilityIcon.preserveAspect = true;
                displayedAbilityIcon.color = Color.white;
                displayedAbilityIcon.enabled = true;
            }
            else
            {
                displayedAbilityIcon.sprite = null;
                displayedAbilityIcon.enabled = false;
            }
        }

        RefreshSlotPreview();
    }

    public void RefreshSlotPreview()
    {
        if (abilityData == null)
        {
            UpdateSlotLabel();
            return;
        }

        bool isPlayerTurn = turnManager != null && turnManager.state == BattleState.PlayerTurn;
        DiceManager dm = turnManager != null && turnManager.diceManager != null
            ? turnManager.diceManager
            : FindFirstObjectByType<DiceManager>();

        if (!isUsed && isPlayerTurn && dm != null)
        {
            isImpossibleCurrentTable = !dm.CanCompleteAbility(abilityData, GetCurrentSlottedValues());
        }
        else
        {
            isImpossibleCurrentTable = false;
        }

        ApplyVisualFrameState();
        UpdateSlotLabel();

        if (isHovering && tooltipPanel != null && tooltipPanel.gameObject.activeSelf)
        {
            tooltipText.text = BuildDetailedSlotTooltip();
            ResizeTooltipToFit();
        }
    }

    private void ApplyVisualFrameState()
    {
        if (backgroundPanelImage == null) backgroundPanelImage = GetComponent<Image>();
        if (backgroundPanelImage != null)
        {
            backgroundPanelImage.sprite = null;
            if (isUsed)
            {
                backgroundPanelImage.color = new Color(0.14f, 0.32f, 0.18f, 0.94f);
            }
            else if (isImpossibleCurrentTable)
            {
                // Estado visual sutil sin bloquear la ranura (por si el jugador invoca un consumible o reliquia)
                backgroundPanelImage.color = new Color(0.22f, 0.12f, 0.15f, 0.88f);
            }
            else
            {
                backgroundPanelImage.color = new Color(0.16f, 0.12f, 0.26f, 0.96f);
            }
        }

        if (slotOutline != null)
        {
            if (isUsed)
            {
                slotOutline.effectColor = new Color(0.35f, 0.90f, 0.45f, 0.85f);
            }
            else if (isImpossibleCurrentTable)
            {
                slotOutline.effectColor = new Color(0.92f, 0.42f, 0.32f, 0.72f);
            }
            else if (abilityData != null && abilityData.isUpgraded)
            {
                slotOutline.effectColor = new Color(0.40f, 0.95f, 0.55f, 0.85f);
            }
            else
            {
                slotOutline.effectColor = new Color(0.75f, 0.60f, 0.98f, 0.55f);
            }
        }

        if (displayedAbilityIcon != null && displayedAbilityIcon.enabled)
        {
            displayedAbilityIcon.color = isImpossibleCurrentTable && !isUsed
                ? new Color(0.75f, 0.70f, 0.72f, 0.72f)
                : Color.white;
        }
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (eventData.pointerDrag != null && eventData.pointerDrag.TryGetComponent(out DiceDraggable droppedDice))
        {
            TryApplyDice(droppedDice);
        }
    }

    /// <summary>
    /// Aplica un dado del Dadopool a esta ranura de habilidad (usado tanto por Drag & Drop como por las teclas 1-9).
    /// </summary>
    public bool TryApplyDice(DiceDraggable droppedDice)
    {
        if (droppedDice == null || isUsed || abilityData == null) return false;
        if (turnManager != null && (turnManager.state != BattleState.PlayerTurn || !turnManager.CanExecuteAbilityNow())) return false;

        // 1. Rechazamos si ya hemos alcanzado el límite de ranuras o si el dado ya estaba insertado
        if (slottedDice.Count >= abilityData.maxDiceSlots || slottedDice.Contains(droppedDice)) return false;

        // Guardar referencia a su posición en el Dadopool por si fue aplicado con teclado 1-9 sin arrastrar
        if (droppedDice.transform.parent != null &&
            (mainCanvas == null || droppedDice.transform.parent != mainCanvas.transform) &&
            !droppedDice.transform.parent.TryGetComponent<AbilitySlot>(out _))
        {
            droppedDice.originalParent = droppedDice.transform.parent;
            droppedDice.originalSiblingIndex = droppedDice.transform.GetSiblingIndex();
        }

        // 2. Aceptamos el dado temporalmente
        droppedDice.transform.SetParent(transform);
        droppedDice.transform.localPosition = Vector3.zero;
        droppedDice.SetHotkeyHint("");
        slottedDice.Add(droppedDice);
        AudioManager.Instance?.PlayDicePlace();
        dropDiceFeedback?.PlayFeedbacks();

        if (droppedDice.TryGetComponent(out CanvasGroup cg))
        {
            cg.blocksRaycasts = false;
        }

        // 3. Extraemos los valores de todos los dados colocados hasta ahora
        int[] currentValues = GetCurrentSlottedValues();

        // 4. Evaluamos la jugada
        if (abilityData.IsMoveValid(currentValues))
        {
            ExecuteAbility(currentValues);
        }
        else if (slottedDice.Count >= abilityData.maxDiceSlots || abilityData.IsImpossibleToComplete(currentValues))
        {
            rejectFeedback?.PlayFeedbacks();
            ReturnAllSlottedDice();
            Debug.Log($"Jugada no válida para {abilityData.abilityName}. Dados devueltos al Dadopool.");
            RefreshSlotPreview();
        }
        else
        {
            droppedDice.gameObject.SetActive(false);
            DiceManager.NotifyDicePoolChanged();
            RefreshSlotPreview();
        }

        return true;
    }

    private int[] GetCurrentSlottedValues()
    {
        int[] currentValues = new int[slottedDice.Count];
        for (int i = 0; i < slottedDice.Count; i++)
        {
            currentValues[i] = slottedDice[i] != null ? slottedDice[i].diceValue : 0;
        }
        return currentValues;
    }

    public void ReturnAllSlottedDice()
    {
        foreach (DiceDraggable dice in slottedDice)
        {
            if (dice == null) continue;
            dice.gameObject.SetActive(true);
            if (dice.TryGetComponent(out CanvasGroup cg))
            {
                cg.blocksRaycasts = true;
            }
            dice.ReturnToOriginalPosition();
        }
        slottedDice.Clear();
        DiceManager.NotifyDicePoolChanged();
    }

    /// <summary>
    /// Calcula el daño antes de Vulnerabilidad (para pasar a ReceiveAttack) y el daño final real tras Vulnerabilidad (para previsualización UI).
    /// </summary>
    private void ComputeDamageBreakdown(int[] diceValues, out int rawUnmodifiedDamage, out int preVulnerabilityDamage, out int finalPreviewDamage)
    {
        rawUnmodifiedDamage = abilityData != null ? abilityData.CalculateDamage(diceValues) : 0;

        int abilitySynergyBonus = 0;
        if (abilityData != null)
        {
            if (abilityData.addCurrentShieldToDamage && playerHealth != null)
            {
                abilitySynergyBonus += playerHealth.CurrentShield;
            }
            if (abilityData.damagePerEnemyPoisonStack > 0 && targetEnemy != null && targetEnemy.Health != null)
            {
                abilitySynergyBonus += targetEnemy.Health.GetStatusEffectStacks(StatusEffectType.Poison) * abilityData.damagePerEnemyPoisonStack;
            }
        }

        bool isSecondPlayOfTurn = turnManager != null && turnManager.AbilitiesPlayedThisTurn == 1;
        bool dealsBaseOrSynergyDmg = (rawUnmodifiedDamage + abilitySynergyBonus) > 0 || (abilityData != null && abilityData.DealsDamage());
        int relicDiceBonus = RelicManager.Instance != null
            ? RelicManager.Instance.GetBonusDamageFromDice(diceValues, isSecondPlayOfTurn, dealsBaseOrSynergyDmg)
            : 0;

        int totalBeforeDebuffs = rawUnmodifiedDamage + abilitySynergyBonus + relicDiceBonus;
        if (totalBeforeDebuffs <= 0)
        {
            preVulnerabilityDamage = 0;
            finalPreviewDamage = 0;
            return;
        }

        preVulnerabilityDamage = totalBeforeDebuffs;
        if (playerHealth != null && playerHealth.HasStatusEffect(StatusEffectType.Weakness))
        {
            preVulnerabilityDamage = Mathf.Max(1, Mathf.RoundToInt(preVulnerabilityDamage * 0.75f));
        }

        finalPreviewDamage = preVulnerabilityDamage;
        HealthSystem enemyHp = targetEnemy != null ? targetEnemy.Health : null;
        if (enemyHp != null && enemyHp.HasStatusEffect(StatusEffectType.Vulnerability))
        {
            finalPreviewDamage = Mathf.RoundToInt(finalPreviewDamage * 1.5f);
        }
    }

    private void ExecuteAbility(int[] finalDiceValues)
    {
        string displayName = abilityData.GetDisplayName(richText: false);
        Debug.Log($"¡Éxito! Ejecutando {displayName}");

        if (playerHealth == null && turnManager != null) playerHealth = turnManager.playerHealth;
        if (targetEnemy == null && turnManager != null) targetEnemy = turnManager.enemyController;

        if (playerHealth != null && playerHealth.unitAnimator != null)
        {
            playerHealth.unitAnimator.SetTrigger("2_Attack");
        }

        // 1. Daño (incluyendo bonos de reliquias y sinergias de Escudo/Veneno) y Estados Alterados
        int enemyHpBeforeHit = (targetEnemy != null && targetEnemy.Health != null) ? targetEnemy.Health.CurrentHealth : 0;
        if (targetEnemy != null)
        {
            executeFeedback?.PlayFeedbacks();
            ComputeDamageBreakdown(finalDiceValues, out _, out int preVulnDamage, out _);
            if (preVulnDamage > 0)
            {
                AudioManager.Instance?.PlayAttackSound();
                targetEnemy.ReceiveAttack(preVulnDamage);
            }

            if (abilityData.statusEffects != null && abilityData.statusEffects.Count > 0)
            {
                targetEnemy.ApplyStatusEffects(abilityData.statusEffects);
            }
        }
        int enemyHpLost = (targetEnemy != null && targetEnemy.Health != null)
            ? Mathf.Max(0, enemyHpBeforeHit - targetEnemy.Health.CurrentHealth)
            : 0;

        // 2. Curación, Robo de Vida (Lifesteal) y Escudo para Kael
        if (playerHealth != null)
        {
            int finalHeal = abilityData.CalculateHeal(finalDiceValues);
            if (abilityData.lifestealFromDamage && enemyHpLost > 0)
            {
                finalHeal += Mathf.Max(1, Mathf.RoundToInt(enemyHpLost * 0.5f));
            }
            if (finalHeal > 0)
            {
                playerHealth.Heal(finalHeal);
            }

            int finalShield = abilityData.CalculateShield(finalDiceValues);
            if (finalShield > 0)
            {
                playerHealth.AddShield(finalShield);
            }
        }

        // 3. Efectos secundarios de Dados Consumibles Especiales (Hierro, Curación, Veneno) y borrado permanente del Dadopool
        List<DiceDraggable> consumedDice = new List<DiceDraggable>(slottedDice);
        slottedDice.Clear();
        foreach (DiceDraggable dice in consumedDice)
        {
            if (dice == null) continue;
            dice.ApplySpecialBonus(playerHealth, targetEnemy);
        }

        DiceManager dm = turnManager != null && turnManager.diceManager != null
            ? turnManager.diceManager
            : FindFirstObjectByType<DiceManager>();
        if (dm != null)
        {
            dm.RemoveAndDestroyUsedDice(consumedDice);
            if (abilityData.bonusDiceGrantedOnExecute > 0)
            {
                dm.GrantExtraDiceForCurrentTurn(abilityData.bonusDiceGrantedOnExecute);
            }
        }
        else
        {
            foreach (DiceDraggable dice in consumedDice)
            {
                if (dice != null) Destroy(dice.gameObject);
            }
            DiceManager.NotifyDicePoolChanged();
        }

        isUsed = true;
        isImpossibleCurrentTable = false;

        // 4. Notificar evento desacoplado de ejecución de habilidad (RelicManager, sinergias, HUD pulse) y progreso de turno
        OnAbilityExecuted?.Invoke(abilityData, finalDiceValues);

        if (turnManager != null)
        {
            turnManager.NotifyAbilityExecutedInTurn();
        }

        ApplyVisualFrameState();
        UpdateSlotLabel();

        // 5. Comprobar si el enemigo ha muerto tras ejecutar la habilidad
        if (turnManager != null)
        {
            turnManager.EvaluateBattleOutcome();
        }
    }

    private string BuildLiveEffectSummary()
    {
        if (abilityData == null) return "";

        int[] currentDice = GetCurrentSlottedValues();
        List<string> parts = new List<string>();

        bool hasPlayerWeakness = playerHealth != null && playerHealth.HasStatusEffect(StatusEffectType.Weakness);
        bool hasEnemyVuln = targetEnemy != null && targetEnemy.Health != null && targetEnemy.Health.HasStatusEffect(StatusEffectType.Vulnerability);
        int perSixBonus = RelicManager.Instance != null ? RelicManager.Instance.GetPerSixDamageBonusPerDie() : 0;

        // Previsualización dinámica de Daño (verde si buffado, rojo si nerfeado)
        if (abilityData.DealsDamage() || (currentDice.Length > 0 && RelicManager.Instance != null && RelicManager.Instance.GetBonusDamageFromDice(currentDice) > 0))
        {
            ComputeDamageBreakdown(currentDice, out int rawDmg, out _, out int previewDmg);
            float mult = (hasPlayerWeakness ? 0.75f : 1f) * (hasEnemyVuln ? 1.5f : 1f);

            string colorHex = "#FFB870";
            if (previewDmg > rawDmg || mult > 1.01f) colorHex = "#55FF66";
            else if (previewDmg < rawDmg || mult < 0.99f) colorHex = "#FF5555";

            if (abilityData.useDiceValueAsDamage && slottedDice.Count < abilityData.maxDiceSlots)
            {
                string multTag = Mathf.Abs(mult - 1f) > 0.01f ? $"×{mult:0.##}" : "";
                if (previewDmg > 0)
                    parts.Add($"Daño: <color={colorHex}><b>{previewDmg} + Dados{multTag}</b></color>");
                else
                    parts.Add($"Daño: <color={colorHex}><b>Dados{multTag}</b></color>");
            }
            else
            {
                parts.Add($"Daño: <color={colorHex}><b>{previewDmg}</b></color>");
            }

            if (perSixBonus > 0 && slottedDice.Count == 0)
            {
                parts.Add($"<color=#55FF66>(+{perSixBonus}/6)</color>");
            }
        }

        // Previsualización de Curación
        if (abilityData.healAmount > 0 || abilityData.useDiceValueAsHeal)
        {
            int previewHeal = abilityData.CalculateHeal(currentDice);
            if (abilityData.useDiceValueAsHeal && slottedDice.Count < abilityData.maxDiceSlots)
                parts.Add(previewHeal > 0 ? $"Cura: <color=#77FF99><b>{previewHeal}+Dados</b></color>" : "Cura: <color=#77FF99><b>Dados</b></color>");
            else
                parts.Add($"Cura: <color=#77FF99><b>{previewHeal} HP</b></color>");
        }

        // Previsualización de Escudo
        if (abilityData.GrantsShield())
        {
            int previewShield = abilityData.CalculateShield(currentDice);
            if (abilityData.useDiceValueAsShield && slottedDice.Count < abilityData.maxDiceSlots)
                parts.Add(previewShield > 0 ? $"Escudo: <color=#66CCFF><b>{previewShield}+Dados</b></color>" : "Escudo: <color=#66CCFF><b>Dados</b></color>");
            else
                parts.Add($"Escudo: <color=#66CCFF><b>+{previewShield}</b></color>");
        }

        if (abilityData.bonusDiceGrantedOnExecute > 0)
        {
            parts.Add($"<color=#FFE066>+{abilityData.bonusDiceGrantedOnExecute}d6</color>");
        }
        if (abilityData.lifestealFromDamage)
        {
            parts.Add("<color=#77FF99>Robo Vida</color>");
        }

        if (abilityData.statusEffects != null)
        {
            foreach (var ef in abilityData.statusEffects)
            {
                string efName = ef.effectType switch
                {
                    StatusEffectType.Poison => "Veneno",
                    StatusEffectType.Vulnerability => "Vuln.",
                    StatusEffectType.Weakness => "Debil.",
                    StatusEffectType.Stun => "Aturdir",
                    _ => ef.effectType.ToString()
                };
                parts.Add($"+{ef.durationOrStacks} {efName}");
            }
        }

        return parts.Count > 0 ? string.Join(" | ", parts) : abilityData.description;
    }

    private void UpdateSlotLabel()
    {
        if (slotInfoText == null) return;

        string spinKey = KeybindManager.GetFormattedKey(CombatKeyAction.SpinRoulette);
        string endKey = KeybindManager.GetFormattedKey(CombatKeyAction.EndTurn);
        string d1Key = KeybindManager.GetFormattedKey(CombatKeyAction.Dice1);
        string d9Key = KeybindManager.GetFormattedKey(CombatKeyAction.Dice9);

        if (abilityData == null)
        {
            slotInfoText.text = $"<color=#FFD700><b>GIRA LA RULETA [{spinKey}]</b></color>\n<size=80%>Haz clic sobre la rueda o pulsa <b>[{spinKey}]</b> para desbloquear habilidad</size>";
            return;
        }

        string title = abilityData.GetDisplayName(richText: true);
        string reqText = abilityData.GetRequirementSummary();
        string liveEffectText = BuildLiveEffectSummary();

        int playedCount = turnManager != null ? turnManager.AbilitiesPlayedThisTurn : 1;
        int maxPlays = turnManager != null ? turnManager.MaxAbilitiesPerTurn : 2;
        bool canSpinNext = turnManager != null && turnManager.CanSpinRouletteForNextAbility();

        if (isUsed)
        {
            string nextStepLine = canSpinNext
                ? $"<color=#FFE066>Gira la Ruleta (<b>[{spinKey}]</b>) para tu siguiente habilidad ({playedCount}/{maxPlays}) o pulsa <b>[{endKey}]</b></color>"
                : $"Habilidades del turno completadas ({playedCount}/{maxPlays}) — Pulsa 'FINALIZAR TURNO' (<b>[{endKey}]</b>)";

            slotInfoText.text = $"<color=#66FF66><b>[OK] {title} ¡EJECUTADA! ({playedCount}/{maxPlays})</b></color>\n<size=80%>{abilityData.GetEffectSummary()}\n{nextStepLine}</size>";
            return;
        }

        string respinNote = canSpinNext ? $", re-gira [{spinKey}]" : "";
        string bottomHint = isImpossibleCurrentTable
            ? $"<size=76%><color=#FF9977>[!] Sin dados válidos en mesa (usa consumible{respinNote} o termina [{endKey}])</color></size>"
            : $"<size=76%><color=#DDDDDD>>> Arrastra dados o pulsa [{d1Key}-{d9Key}] de izq. a der. <<</color></size>";

        if (slottedDice.Count > 0)
        {
            int partialSum = abilityData.GetDiceSum(GetCurrentSlottedValues());
            string partialHint = isImpossibleCurrentTable
                ? $"<color=#FF9977><b>Suma: {partialSum} ({slottedDice.Count}/{abilityData.maxDiceSlots}) — Sin dados en mesa para completar</b></color>"
                : $"<color=#FFE066><b>Suma actual: {partialSum} ({slottedDice.Count}/{abilityData.maxDiceSlots} dados) — ¡Arrastra otro dado!</b></color>";

            slotInfoText.text =
                $"<color=#FFD700><b>{title}</b></color> — {liveEffectText}\n" +
                $"<size=80%><color=#88EEFF>{reqText}</color></size>\n" +
                $"<size=82%>{partialHint}</size>";
        }
        else
        {
            slotInfoText.text =
                $"<color=#FFD700><b>HABILIDAD: {title}</b></color>\n" +
                $"<size=80%><color=#88EEFF>{reqText}</color>  |  {liveEffectText}</size>\n" +
                bottomHint;
        }
    }

    // --- Tooltip Flotante Detallado (Hover) ---

    private void EnsureTooltipExists()
    {
        if (tooltipPanel != null) return;
        if (mainCanvas == null) mainCanvas = GetComponentInParent<Canvas>();
        if (mainCanvas == null) mainCanvas = FindFirstObjectByType<Canvas>();
        if (mainCanvas == null) return;

        GameObject tipObj = new GameObject("AbilitySlotTooltip", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        tipObj.transform.SetParent(mainCanvas.transform, false);
        tipObj.transform.SetAsLastSibling();

        tooltipPanel = tipObj.GetComponent<RectTransform>();
        tooltipPanel.anchorMin = new Vector2(0.5f, 0.5f);
        tooltipPanel.anchorMax = new Vector2(0.5f, 0.5f);
        tooltipPanel.pivot = new Vector2(0f, 0.5f);
        tooltipPanel.sizeDelta = new Vector2(360f, 170f);

        Image bg = tipObj.GetComponent<Image>();
        bg.color = new Color(0.07f, 0.06f, 0.11f, 0.97f);
        bg.raycastTarget = false;

        Outline outline = tipObj.GetComponent<Outline>();
        outline.effectColor = new Color(0.65f, 0.52f, 0.95f, 0.80f);

        GameObject txtObj = new GameObject("TooltipText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(tipObj.transform, false);
        RectTransform txtRt = txtObj.GetComponent<RectTransform>();
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = new Vector2(12f, 10f);
        txtRt.offsetMax = new Vector2(-12f, -10f);

        tooltipText = txtObj.GetComponent<TextMeshProUGUI>();
        tooltipText.alignment = TextAlignmentOptions.TopLeft;
        tooltipText.fontSize = 14f;
        tooltipText.color = Color.white;
        tooltipText.textWrappingMode = TextWrappingModes.Normal;
        tooltipText.raycastTarget = false;

        tooltipPanel.gameObject.SetActive(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovering = true;
        if (abilityData == null) return;
        ShowTooltip();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovering = false;
        HideTooltip();
    }

    private void ShowTooltip()
    {
        EnsureTooltipExists();
        if (tooltipPanel == null || abilityData == null || mainCanvas == null) return;

        tooltipText.text = BuildDetailedSlotTooltip();
        ResizeTooltipToFit();

        tooltipPanel.gameObject.SetActive(true);
        tooltipPanel.SetAsLastSibling();

        RectTransform slotRt = GetComponent<RectTransform>();
        Vector3[] corners = new Vector3[4];
        slotRt.GetWorldCorners(corners);
        Vector3 rightCenterWorld = (corners[2] + corners[3]) * 0.5f;

        RectTransform canvasRt = mainCanvas.GetComponent<RectTransform>();
        Camera cam = mainCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : mainCanvas.worldCamera;
        Vector2 screenPt = RectTransformUtility.WorldToScreenPoint(cam, rightCenterWorld);
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, screenPt, cam, out Vector2 localPos))
        {
            float halfH = tooltipPanel.sizeDelta.y * 0.5f;
            float maxX = (canvasRt.rect.width * 0.5f) - tooltipPanel.sizeDelta.x - 14f;
            localPos.x = Mathf.Min(localPos.x + 14f, maxX);
            localPos.y = Mathf.Clamp(localPos.y, -(canvasRt.rect.height * 0.5f) + halfH + 12f, (canvasRt.rect.height * 0.5f) - halfH - 12f);
            tooltipPanel.anchoredPosition = localPos;
        }
    }

    private void ResizeTooltipToFit()
    {
        if (tooltipPanel == null || tooltipText == null) return;
        float preferredH = Mathf.Clamp(tooltipText.GetPreferredValues(tooltipText.text, 336f, 0f).y + 24f, 110f, 320f);
        tooltipPanel.sizeDelta = new Vector2(360f, preferredH);
    }

    private void HideTooltip()
    {
        if (tooltipPanel != null)
        {
            tooltipPanel.gameObject.SetActive(false);
        }
    }

    private string BuildDetailedSlotTooltip()
    {
        if (abilityData == null) return "";

        StringBuilder sb = new StringBuilder();
        sb.AppendLine($"<color=#FFD700><b>{abilityData.GetDisplayName(richText: true)}</b></color>");
        sb.AppendLine($"<color=#88EEFF>{abilityData.GetRequirementSummary()}</color>");
        if (!string.IsNullOrEmpty(abilityData.description))
        {
            sb.AppendLine($"<color=#E6E6E6>{abilityData.description}</color>");
        }

        sb.AppendLine($"\n<b>Efecto actual:</b> {BuildLiveEffectSummary()}");

        bool hasPlayerWeakness = playerHealth != null && playerHealth.HasStatusEffect(StatusEffectType.Weakness);
        bool hasEnemyVuln = targetEnemy != null && targetEnemy.Health != null && targetEnemy.Health.HasStatusEffect(StatusEffectType.Vulnerability);
        int perSix = RelicManager.Instance != null ? RelicManager.Instance.GetPerSixDamageBonusPerDie() : 0;
        int perLow = RelicManager.Instance != null ? RelicManager.Instance.GetPerLowDieDamageBonus() : 0;
        bool isSecondPlay = turnManager != null && turnManager.AbilitiesPlayedThisTurn == 1;
        int secondPlayBonus = (isSecondPlay && RelicManager.Instance != null) ? RelicManager.Instance.GetSecondAbilityDamageBonus() : 0;

        if (hasPlayerWeakness || hasEnemyVuln || perSix > 0 || perLow > 0 || secondPlayBonus > 0)
        {
            sb.AppendLine("\n<size=90%><b>Modificadores activos:</b>");
            if (hasEnemyVuln) sb.AppendLine("• <color=#55FF66>Vulnerabilidad enemiga: +50% daño final</color>");
            if (hasPlayerWeakness) sb.AppendLine("• <color=#FF5555>Debilidad en Kael: -25% daño infligido</color>");
            if (perSix > 0) sb.AppendLine($"• <color=#55FF66>Dado Cargado de Obsidiana: +{perSix} daño por cada 6</color>");
            if (perLow > 0) sb.AppendLine($"• <color=#55FF66>Aguja del Tahúr: +{perLow} daño por cada 1 o 2</color>");
            if (secondPlayBonus > 0) sb.AppendLine($"• <color=#55FF66>2ª Jugada del Turno: +{secondPlayBonus} daño extra</color>");
            sb.Append("</size>");
        }

        if (isImpossibleCurrentTable && !isUsed)
        {
            sb.AppendLine("\n<color=#FF9977><size=88%>[!] Con los dados actuales en mesa no se puede completar el requisito. Puedes invocar un dado consumible especial.</size></color>");
        }

        if (abilityData.statusEffects != null && abilityData.statusEffects.Count > 0)
        {
            foreach (StatusEffect se in abilityData.statusEffects)
            {
                if (se.durationOrStacks <= 0) continue;
                sb.AppendLine($"\n<size=86%>{StatusEffectHUD.GetStatusTooltipText(se.effectType, se.durationOrStacks)}</size>");
            }
        }

        return sb.ToString().TrimEnd();
    }
}
