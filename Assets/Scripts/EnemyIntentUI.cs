using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class EnemyIntentUI : MonoBehaviour
{
    [Header("Referencias (Auto-vinculadas si están vacías)")]
    public EnemyController targetEnemy;
    public RectTransform intentContainer;
    public Image intentIconImage;
    public TextMeshProUGUI intentValueText;

    [Header("Iconos Personalizables (Opcionales - Pixel Art auto por defecto)")]
    public Sprite attackIcon;
    public Sprite defendIcon;
    public Sprite statusIcon;
    public Sprite attackAndStatusIcon;
    public Sprite buffIcon;
    public Sprite stunIcon;

    [Header("Posición sobre el Enemigo")]
    public Vector3 worldHeadOffset = new Vector3(0f, 2.7f, 0f);
    public Vector2 healthBarOffset = new Vector2(0f, -118f);
    public float floatAmplitude = 4f;
    public float floatFrequency = 3.2f;

    private Canvas mainCanvas;
    private RectTransform tooltipPanel;
    private TextMeshProUGUI tooltipText;
    private Vector2 baseAnchoredPos;
    private bool autoTrackEnemyHead = true;
    private bool isAutoCreatedContainer = false;
    private bool isSubscribed = false;

    public void Initialize(EnemyController enemy)
    {
        Unsubscribe();
        targetEnemy = enemy;
        EnsureUIExists();
        Subscribe();
        RefreshIntentDisplay(targetEnemy != null ? targetEnemy.nextPlannedAction : null);
    }

    private void Start()
    {
        if (targetEnemy == null)
        {
            TurnManager tm = FindFirstObjectByType<TurnManager>();
            if (tm != null) targetEnemy = tm.enemyController;
            if (targetEnemy == null) targetEnemy = FindFirstObjectByType<EnemyController>();
        }

        EnsureUIExists();
        Subscribe();
        RefreshIntentDisplay(targetEnemy != null ? targetEnemy.nextPlannedAction : null);
    }

    private void OnEnable()
    {
        Subscribe();
    }

    private void OnDisable()
    {
        Unsubscribe();
        HideTooltip();
    }

    private void Subscribe()
    {
        if (isSubscribed || targetEnemy == null) return;
        targetEnemy.OnIntentChanged += RefreshIntentDisplay;
        isSubscribed = true;
    }

    private void Unsubscribe()
    {
        if (isSubscribed && targetEnemy != null)
        {
            targetEnemy.OnIntentChanged -= RefreshIntentDisplay;
        }
        isSubscribed = false;
    }

    private void Update()
    {
        if (intentContainer == null || !intentContainer.gameObject.activeSelf) return;

        if (autoTrackEnemyHead && targetEnemy != null && mainCanvas != null)
        {
            UpdateBasePositionFromEnemyWorld();
        }

        float bobY = Mathf.Sin(Time.time * floatFrequency) * floatAmplitude;
        intentContainer.anchoredPosition = baseAnchoredPos + new Vector2(0f, bobY);
    }

    private void EnsureUIExists()
    {
        if (mainCanvas == null) mainCanvas = GetComponentInParent<Canvas>();
        if (mainCanvas == null) mainCanvas = FindFirstObjectByType<Canvas>();
        if (mainCanvas == null) return;

        if (intentContainer != null && !isAutoCreatedContainer)
        {
            autoTrackEnemyHead = false;
            baseAnchoredPos = intentContainer.anchoredPosition;
        }
        else
        {
            isAutoCreatedContainer = true;
            autoTrackEnemyHead = true;
            Transform existing = mainCanvas.transform.Find("EnemyIntentBadge");
            if (existing != null)
            {
                intentContainer = existing.GetComponent<RectTransform>();
            }
            else
            {
                GameObject badgeObj = new GameObject("EnemyIntentBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
                badgeObj.transform.SetParent(mainCanvas.transform, false);
                intentContainer = badgeObj.GetComponent<RectTransform>();
                intentContainer.anchorMin = new Vector2(0.5f, 0.5f);
                intentContainer.anchorMax = new Vector2(0.5f, 0.5f);
                intentContainer.pivot = new Vector2(0.5f, 0.5f);
                intentContainer.sizeDelta = new Vector2(148f, 52f);

                Image bg = badgeObj.GetComponent<Image>();
                bg.color = new Color(0.10f, 0.08f, 0.16f, 0.92f);

                Outline outline = badgeObj.GetComponent<Outline>();
                outline.effectColor = new Color(1f, 0.82f, 0.28f, 0.85f);
                outline.effectDistance = new Vector2(1.5f, -1.5f);
            }

            if (intentIconImage == null)
            {
                Transform iconTr = intentContainer.Find("IntentIcon");
                if (iconTr != null)
                {
                    intentIconImage = iconTr.GetComponent<Image>();
                }
                else
                {
                    GameObject iconObj = new GameObject("IntentIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                    iconObj.transform.SetParent(intentContainer, false);
                    RectTransform iconRt = iconObj.GetComponent<RectTransform>();
                    iconRt.anchorMin = new Vector2(0f, 0.5f);
                    iconRt.anchorMax = new Vector2(0f, 0.5f);
                    iconRt.pivot = new Vector2(0.5f, 0.5f);
                    iconRt.anchoredPosition = new Vector2(28f, 0f);
                    iconRt.sizeDelta = new Vector2(36f, 36f);

                    intentIconImage = iconObj.GetComponent<Image>();
                    intentIconImage.preserveAspect = true;
                    intentIconImage.raycastTarget = false;
                }
            }

            if (intentValueText == null)
            {
                Transform valTr = intentContainer.Find("IntentValue");
                if (valTr != null)
                {
                    intentValueText = valTr.GetComponent<TextMeshProUGUI>();
                }
                else
                {
                    GameObject valObj = new GameObject("IntentValue", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
                    valObj.transform.SetParent(intentContainer, false);
                    RectTransform valRt = valObj.GetComponent<RectTransform>();
                    valRt.anchorMin = new Vector2(0f, 0f);
                    valRt.anchorMax = new Vector2(1f, 1f);
                    valRt.offsetMin = new Vector2(48f, 4f);
                    valRt.offsetMax = new Vector2(-8f, -4f);

                    intentValueText = valObj.GetComponent<TextMeshProUGUI>();
                    intentValueText.alignment = TextAlignmentOptions.MidlineLeft;
                    intentValueText.fontSize = 20f;
                    intentValueText.fontStyle = FontStyles.Bold;
                    intentValueText.color = Color.white;
                    intentValueText.outlineWidth = 0.25f;
                    intentValueText.outlineColor = Color.black;
                    intentValueText.raycastTarget = false;
                }
            }

            UpdateBasePositionFromEnemyWorld();
        }

        EnemyIntentHoverHandler hover = intentContainer.GetComponent<EnemyIntentHoverHandler>();
        if (hover == null) hover = intentContainer.gameObject.AddComponent<EnemyIntentHoverHandler>();
        hover.Setup(this);

        EnsureTooltipExists();
    }

    private void UpdateBasePositionFromEnemyWorld()
    {
        if (targetEnemy == null || mainCanvas == null)
        {
            baseAnchoredPos = new Vector2(685f, 150f);
            return;
        }

        // Posicionar justo debajo de la barra de vida del enemigo (debajo de los iconos de estado)
        HealthSystem enemyHs = targetEnemy.Health != null ? targetEnemy.Health : targetEnemy.GetComponent<HealthSystem>();
        HealthBarUI[] allBars = FindObjectsByType<HealthBarUI>(FindObjectsSortMode.None);
        foreach (HealthBarUI bar in allBars)
        {
            if (bar != null && bar.LinkedHealthSystem == enemyHs && bar.HealthSliderRect != null)
            {
                RectTransform sliderRt = bar.HealthSliderRect;
                RectTransform canvasRt = mainCanvas.GetComponent<RectTransform>();
                Camera uiCam = mainCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : mainCanvas.worldCamera;
                Vector2 screenPt = RectTransformUtility.WorldToScreenPoint(uiCam, sliderRt.position);
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, screenPt, uiCam, out Vector2 localPt))
                {
                    baseAnchoredPos = localPt + healthBarOffset;
                    return;
                }
            }
        }

        Camera worldCam = Camera.main;
        if (worldCam == null)
        {
            baseAnchoredPos = new Vector2(685f, 150f);
            return;
        }

        Vector3 worldHead = targetEnemy.transform.position + worldHeadOffset;
        Vector3 worldScreenPt = worldCam.WorldToScreenPoint(worldHead);
        RectTransform fallbackCanvasRt = mainCanvas.GetComponent<RectTransform>();
        Camera fallbackUiCam = mainCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : mainCanvas.worldCamera;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(fallbackCanvasRt, worldScreenPt, fallbackUiCam, out Vector2 fallbackPt))
        {
            fallbackPt.x = Mathf.Clamp(fallbackPt.x, 320f, 860f);
            fallbackPt.y = Mathf.Clamp(fallbackPt.y, 40f, 195f);
            baseAnchoredPos = fallbackPt;
        }
        else
        {
            baseAnchoredPos = new Vector2(685f, 150f);
        }
    }

    public void RefreshIntentDisplay(EnemyAction plannedAction)
    {
        EnsureUIExists();
        if (intentContainer == null) return;

        if (targetEnemy == null || (targetEnemy.Health != null && targetEnemy.Health.IsDead) || plannedAction == null)
        {
            intentContainer.gameObject.SetActive(false);
            HideTooltip();
            return;
        }

        intentContainer.gameObject.SetActive(true);
        bool isStunned = targetEnemy.Health != null && targetEnemy.Health.HasStatusEffect(StatusEffectType.Stun);
        bool hasWeakness = targetEnemy.Health != null && targetEnemy.Health.HasStatusEffect(StatusEffectType.Weakness);

        if (isStunned)
        {
            if (intentIconImage != null)
            {
                intentIconImage.sprite = stunIcon != null ? stunIcon : AbilityIconFactory.GetIntentStunIcon();
                intentIconImage.color = Color.white;
            }
            if (intentValueText != null)
            {
                intentValueText.text = "<size=76%><color=#FFFF66>ATURD.</color></size>";
            }
            return;
        }

        switch (plannedAction.actionType)
        {
            case EnemyActionType.Attack:
            {
                int rawDmg = targetEnemy.GetRawActionDamage(plannedAction);
                int finalDmg = targetEnemy.GetEffectiveActionDamage(plannedAction);
                string colorHex = finalDmg < rawDmg ? "#77DDFF" : "#FF6666";
                if (intentIconImage != null)
                {
                    intentIconImage.sprite = attackIcon != null ? attackIcon : AbilityIconFactory.GetIntentAttackIcon();
                    intentIconImage.color = Color.white;
                }
                if (intentValueText != null)
                {
                    intentValueText.text = $"<color={colorHex}>{finalDmg}</color>";
                }
                break;
            }
            case EnemyActionType.Defend:
            {
                if (intentIconImage != null)
                {
                    intentIconImage.sprite = defendIcon != null ? defendIcon : AbilityIconFactory.GetIntentDefendIcon();
                    intentIconImage.color = Color.white;
                }
                if (intentValueText != null)
                {
                    intentValueText.text = $"<color=#66CCFF>+{plannedAction.value}</color>";
                }
                break;
            }
            case EnemyActionType.AttackAndPoison:
            case EnemyActionType.AttackAndStatus:
            {
                int rawDmg = targetEnemy.GetRawActionDamage(plannedAction);
                int finalDmg = targetEnemy.GetEffectiveActionDamage(plannedAction);
                int stacks = GetTotalStatusStacks(plannedAction);
                string dmgColor = finalDmg < rawDmg ? "#77DDFF" : "#FF6666";
                if (intentIconImage != null)
                {
                    intentIconImage.sprite = attackAndStatusIcon != null ? attackAndStatusIcon : AbilityIconFactory.GetIntentAttackStatusIcon();
                    intentIconImage.color = Color.white;
                }
                if (intentValueText != null)
                {
                    intentValueText.text = stacks > 0
                        ? $"<size=85%><color={dmgColor}>{finalDmg}</color><color=#77FF77>+{stacks}</color></size>"
                        : $"<color={dmgColor}>{finalDmg}</color>";
                }
                break;
            }
            case EnemyActionType.Buff:
            {
                if (intentIconImage != null)
                {
                    intentIconImage.sprite = buffIcon != null ? buffIcon : AbilityIconFactory.GetIntentBuffIcon();
                    intentIconImage.color = Color.white;
                }
                if (intentValueText != null)
                {
                    intentValueText.text = plannedAction.value > 0
                        ? $"<color=#FFD700>+{plannedAction.value}</color>"
                        : "<size=76%><color=#FFD700>BUFF</color></size>";
                }
                break;
            }
            default: // Poison, Debuff, ApplyStatus
            {
                int stacks = GetTotalStatusStacks(plannedAction);
                if (intentIconImage != null)
                {
                    intentIconImage.sprite = statusIcon != null ? statusIcon : AbilityIconFactory.GetIntentStatusIcon();
                    intentIconImage.color = Color.white;
                }
                if (intentValueText != null)
                {
                    intentValueText.text = stacks > 0
                        ? $"<color=#88FF66>+{stacks}</color>"
                        : "<size=78%><color=#DDA0FF>MALD.</color></size>";
                }
                break;
            }
        }
    }

    private int GetTotalStatusStacks(EnemyAction action)
    {
        if (action == null) return 0;
        int total = Mathf.Max(0, action.poisonStacks);
        if (action.statusEffects != null)
        {
            foreach (StatusEffect se in action.statusEffects)
            {
                total += Mathf.Max(0, se.durationOrStacks);
            }
        }
        if (total == 0 && (action.actionType == EnemyActionType.Poison || action.actionType == EnemyActionType.ApplyStatus))
        {
            total = Mathf.Max(0, action.value);
        }
        return total;
    }

    private void EnsureTooltipExists()
    {
        if (tooltipPanel != null || mainCanvas == null) return;

        GameObject tipObj = new GameObject("EnemyIntentTooltip", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        tipObj.transform.SetParent(mainCanvas.transform, false);
        tipObj.transform.SetAsLastSibling();

        tooltipPanel = tipObj.GetComponent<RectTransform>();
        tooltipPanel.anchorMin = new Vector2(0.5f, 0.5f);
        tooltipPanel.anchorMax = new Vector2(0.5f, 0.5f);
        tooltipPanel.pivot = new Vector2(1f, 0.5f);
        tooltipPanel.sizeDelta = new Vector2(340f, 150f);

        Image bg = tipObj.GetComponent<Image>();
        bg.color = new Color(0.07f, 0.06f, 0.11f, 0.97f);
        bg.raycastTarget = false;

        Outline outline = tipObj.GetComponent<Outline>();
        outline.effectColor = new Color(1f, 0.78f, 0.25f, 0.75f);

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

    public void ShowTooltip()
    {
        EnsureTooltipExists();
        if (tooltipPanel == null || targetEnemy == null || targetEnemy.nextPlannedAction == null || intentContainer == null)
        {
            return;
        }

        tooltipText.text = BuildIntentTooltipText(targetEnemy.nextPlannedAction);
        float preferredH = Mathf.Clamp(tooltipText.GetPreferredValues(tooltipText.text, 316f, 0f).y + 24f, 96f, 260f);
        tooltipPanel.sizeDelta = new Vector2(340f, preferredH);

        tooltipPanel.gameObject.SetActive(true);
        tooltipPanel.SetAsLastSibling();

        Vector3[] corners = new Vector3[4];
        intentContainer.GetWorldCorners(corners);
        Vector3 leftCenterWorld = (corners[0] + corners[1]) * 0.5f;

        RectTransform canvasRt = mainCanvas.GetComponent<RectTransform>();
        Camera cam = mainCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : mainCanvas.worldCamera;
        Vector2 screenPt = RectTransformUtility.WorldToScreenPoint(cam, leftCenterWorld);
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, screenPt, cam, out Vector2 localPos))
        {
            localPos.x -= 12f;
            float halfH = tooltipPanel.sizeDelta.y * 0.5f;
            localPos.y = Mathf.Clamp(localPos.y, -(canvasRt.rect.height * 0.5f) + halfH + 12f, (canvasRt.rect.height * 0.5f) - halfH - 12f);
            tooltipPanel.anchoredPosition = localPos;
        }
    }

    public void HideTooltip()
    {
        if (tooltipPanel != null)
        {
            tooltipPanel.gameObject.SetActive(false);
        }
    }

    private string BuildIntentTooltipText(EnemyAction action)
    {
        StringBuilder sb = new StringBuilder();
        bool isStunned = targetEnemy.Health != null && targetEnemy.Health.HasStatusEffect(StatusEffectType.Stun);
        if (isStunned)
        {
            sb.AppendLine("<color=#FFFF66><b>¡Enemigo Aturdido!</b></color>");
            sb.Append($"{targetEnemy.enemyName} no podrá actuar en su próximo turno.");
            return sb.ToString();
        }

        sb.AppendLine($"<color=#FFD700><b>Intención: {action.actionName}</b></color>");

        bool hasWeakness = targetEnemy.Health != null && targetEnemy.Health.HasStatusEffect(StatusEffectType.Weakness);
        int rawDmg = targetEnemy.GetRawActionDamage(action);
        int finalDmg = targetEnemy.GetEffectiveActionDamage(action);

        switch (action.actionType)
        {
            case EnemyActionType.Attack:
                sb.Append($"Planea atacar infligiendo <color=#FF6666><b>{finalDmg} de daño</b></color>");
                if (hasWeakness && finalDmg < rawDmg) sb.Append($" <color=#77DDFF>(reducido de {rawDmg} por Debilidad)</color>");
                sb.AppendLine(".");
                break;

            case EnemyActionType.Defend:
                sb.AppendLine($"Planea defenderse ganando <color=#66CCFF><b>+{action.value} de Escudo</b></color>.");
                break;

            case EnemyActionType.AttackAndPoison:
            case EnemyActionType.AttackAndStatus:
                sb.Append($"Planea atacar por <color=#FF6666><b>{finalDmg} de daño</b></color>");
                if (hasWeakness && finalDmg < rawDmg) sb.Append($" <color=#77DDFF>(base {rawDmg}, Debilidad)</color>");
                if (action.poisonStacks > 0) sb.Append($" y aplicar <color=#66FF66><b>+{action.poisonStacks} Veneno</b></color>");
                sb.AppendLine(".");
                break;

            case EnemyActionType.Buff:
                sb.AppendLine($"Planea potenciarse (+{action.value} Escudo / mejoras).");
                break;

            default:
                int pStacks = action.poisonStacks > 0 ? action.poisonStacks : (action.actionType == EnemyActionType.Poison ? action.value : 0);
                if (pStacks > 0)
                    sb.AppendLine($"Planea infligir <color=#66FF66><b>+{pStacks} de Veneno</b></color> a Kael.");
                else
                    sb.AppendLine("Planea aplicar un estado alterado negativo a Kael.");
                break;
        }

        if (action.poisonStacks > 0 || action.actionType == EnemyActionType.Poison)
        {
            int st = action.poisonStacks > 0 ? action.poisonStacks : action.value;
            sb.AppendLine($"\n<size=88%>{StatusEffectHUD.GetStatusTooltipText(StatusEffectType.Poison, Mathf.Max(1, st))}</size>");
        }

        if (action.statusEffects != null)
        {
            foreach (StatusEffect se in action.statusEffects)
            {
                if (se.durationOrStacks <= 0) continue;
                sb.AppendLine($"\n<size=88%>{StatusEffectHUD.GetStatusTooltipText(se.effectType, se.durationOrStacks)}</size>");
            }
        }

        return sb.ToString().TrimEnd();
    }
}

public class EnemyIntentHoverHandler : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private EnemyIntentUI owner;

    public void Setup(EnemyIntentUI intentUI)
    {
        owner = intentUI;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (owner != null) owner.ShowTooltip();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (owner != null) owner.HideTooltip();
    }
}
