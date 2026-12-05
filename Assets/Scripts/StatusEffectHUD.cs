using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class StatusEffectHUD : MonoBehaviour
{
    [Header("Imágenes de Estados Alterados (Asignar en Inspector)")]
    public Sprite poisonIcon;
    public Sprite vulnerabilityIcon;
    public Sprite weaknessIcon;
    public Sprite stunIcon;

    [Header("Contenedor Opcional (Auto-generado si está vacío)")]
    public RectTransform statusContainer;

    private Canvas mainCanvas;
    private RectTransform tooltipPanel;
    private TextMeshProUGUI tooltipText;
    private readonly List<GameObject> spawnedIcons = new List<GameObject>();

    private void Awake()
    {
        mainCanvas = GetComponentInParent<Canvas>();
        if (mainCanvas == null) mainCanvas = FindFirstObjectByType<Canvas>();
    }

    private void OnDisable()
    {
        HideTooltip();
    }

    public void ConfigureContainerUnder(RectTransform anchorTarget)
    {
        if (mainCanvas == null) mainCanvas = GetComponentInParent<Canvas>();
        if (mainCanvas == null) mainCanvas = FindFirstObjectByType<Canvas>();
        if (mainCanvas == null) return;

        if (statusContainer == null)
        {
            GameObject containerObj = new GameObject("StatusEffectsContainer", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            containerObj.transform.SetParent(transform, false);
            statusContainer = containerObj.GetComponent<RectTransform>();

            HorizontalLayoutGroup hlg = containerObj.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6f;
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = false;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
        }

        if (anchorTarget != null)
        {
            statusContainer.anchorMin = anchorTarget.anchorMin;
            statusContainer.anchorMax = anchorTarget.anchorMax;
            statusContainer.pivot = new Vector2(0.5f, 0.5f);
            statusContainer.anchoredPosition = anchorTarget.anchoredPosition + new Vector2(0f, -68f);
            statusContainer.sizeDelta = new Vector2(320f, 44f);
        }

        EnsureTooltipExists();
    }

    public void RefreshStatusEffects(IReadOnlyDictionary<StatusEffectType, int> activeEffects)
    {
        if (statusContainer == null)
        {
            ConfigureContainerUnder(null);
        }
        if (statusContainer == null) return;

        foreach (GameObject go in spawnedIcons)
        {
            if (go != null) Destroy(go);
        }
        spawnedIcons.Clear();

        if (activeEffects == null || activeEffects.Count == 0)
        {
            HideTooltip();
            return;
        }

        foreach (var kvp in activeEffects)
        {
            if (kvp.Value <= 0) continue;
            GameObject slot = CreateStatusIconSlot(kvp.Key, kvp.Value);
            spawnedIcons.Add(slot);
        }
    }

    private GameObject CreateStatusIconSlot(StatusEffectType type, int stacks)
    {
        GameObject itemObj = new GameObject($"Status_{type}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        itemObj.transform.SetParent(statusContainer, false);

        RectTransform rt = itemObj.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(38f, 38f);

        Image frameBg = itemObj.GetComponent<Image>();
        frameBg.color = GetFrameColor(type);

        // Contenedor de la imagen del estado alterado
        GameObject iconObj = new GameObject("StatusIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        iconObj.transform.SetParent(itemObj.transform, false);
        RectTransform iconRt = iconObj.GetComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0.1f, 0.1f);
        iconRt.anchorMax = new Vector2(0.9f, 0.9f);
        iconRt.offsetMin = Vector2.zero;
        iconRt.offsetMax = Vector2.zero;

        Sprite assignedSprite = GetSpriteForType(type);
        Image iconImg = iconObj.GetComponent<Image>();
        iconImg.sprite = assignedSprite;
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;
        iconImg.color = assignedSprite != null ? Color.white : new Color(1f, 1f, 1f, 0.2f);

        // Badge con las cargas/turnos restantes
        GameObject badgeObj = new GameObject("StacksBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        badgeObj.transform.SetParent(itemObj.transform, false);
        RectTransform badgeRt = badgeObj.GetComponent<RectTransform>();
        badgeRt.anchorMin = new Vector2(1f, 0f);
        badgeRt.anchorMax = new Vector2(1f, 0f);
        badgeRt.pivot = new Vector2(1f, 0f);
        badgeRt.anchoredPosition = new Vector2(-2f, 1f);
        badgeRt.sizeDelta = new Vector2(28f, 18f);

        TextMeshProUGUI badgeTmp = badgeObj.GetComponent<TextMeshProUGUI>();
        badgeTmp.text = stacks.ToString();
        badgeTmp.alignment = TextAlignmentOptions.BottomRight;
        badgeTmp.fontSize = 13f;
        badgeTmp.fontStyle = FontStyles.Bold;
        badgeTmp.color = Color.white;
        badgeTmp.outlineWidth = 0.25f;
        badgeTmp.outlineColor = Color.black;
        badgeTmp.raycastTarget = false;

        // Hover Tooltip
        StatusEffectTooltipHandler hover = itemObj.AddComponent<StatusEffectTooltipHandler>();
        hover.Setup(this, type, stacks, rt);

        return itemObj;
    }

    private Sprite GetSpriteForType(StatusEffectType type)
    {
        return type switch
        {
            StatusEffectType.Poison => poisonIcon,
            StatusEffectType.Vulnerability => vulnerabilityIcon,
            StatusEffectType.Weakness => weaknessIcon,
            StatusEffectType.Stun => stunIcon,
            _ => null
        };
    }

    private Color GetFrameColor(StatusEffectType type)
    {
        return type switch
        {
            StatusEffectType.Poison => new Color(0.18f, 0.45f, 0.22f, 0.95f),
            StatusEffectType.Vulnerability => new Color(0.58f, 0.30f, 0.12f, 0.95f),
            StatusEffectType.Weakness => new Color(0.32f, 0.28f, 0.38f, 0.95f),
            StatusEffectType.Stun => new Color(0.55f, 0.48f, 0.12f, 0.95f),
            _ => new Color(0.24f, 0.24f, 0.30f, 0.95f)
        };
    }

    private void EnsureTooltipExists()
    {
        if (tooltipPanel != null || mainCanvas == null) return;

        GameObject tipObj = new GameObject("StatusEffectTooltip", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        tipObj.transform.SetParent(mainCanvas.transform, false);
        tipObj.transform.SetAsLastSibling();

        tooltipPanel = tipObj.GetComponent<RectTransform>();
        tooltipPanel.anchorMin = new Vector2(0.5f, 0.5f);
        tooltipPanel.anchorMax = new Vector2(0.5f, 0.5f);
        tooltipPanel.pivot = new Vector2(0.5f, 0f);
        tooltipPanel.sizeDelta = new Vector2(290f, 92f);

        Image tipBg = tipObj.GetComponent<Image>();
        tipBg.color = new Color(0.07f, 0.06f, 0.11f, 0.96f);
        tipBg.raycastTarget = false;

        GameObject txtObj = new GameObject("TooltipText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(tipObj.transform, false);
        RectTransform txtRt = txtObj.GetComponent<RectTransform>();
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = new Vector2(10f, 8f);
        txtRt.offsetMax = new Vector2(-10f, -8f);

        tooltipText = txtObj.GetComponent<TextMeshProUGUI>();
        tooltipText.alignment = TextAlignmentOptions.Left;
        tooltipText.fontSize = 14f;
        tooltipText.color = Color.white;
        tooltipText.textWrappingMode = TextWrappingModes.Normal;
        tooltipText.raycastTarget = false;

        tooltipPanel.gameObject.SetActive(false);
    }

    public void ShowTooltip(StatusEffectType type, int stacks, RectTransform targetRect)
    {
        EnsureTooltipExists();
        if (tooltipPanel == null || mainCanvas == null) return;

        tooltipText.text = GetStatusTooltipText(type, stacks);
        tooltipPanel.gameObject.SetActive(true);
        tooltipPanel.SetAsLastSibling();

        Vector3[] corners = new Vector3[4];
        targetRect.GetWorldCorners(corners);
        Vector3 topCenterWorld = (corners[1] + corners[2]) * 0.5f;

        RectTransform canvasRt = mainCanvas.GetComponent<RectTransform>();
        Camera cam = mainCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : mainCanvas.worldCamera;
        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(cam, topCenterWorld);
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, screenPoint, cam, out Vector2 localPos))
        {
            float halfW = tooltipPanel.sizeDelta.x * 0.5f;
            float maxX = (canvasRt.rect.width * 0.5f) - halfW - 12f;
            float minX = -(canvasRt.rect.width * 0.5f) + halfW + 12f;
            localPos.x = Mathf.Clamp(localPos.x, minX, maxX);
            localPos.y += 8f;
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

    public static string GetStatusTooltipText(StatusEffectType type, int stacks)
    {
        return type switch
        {
            StatusEffectType.Poison =>
                $"<color=#66FF66><b>Veneno ({stacks})</b></color>\n<color=#E6E6E6>Al inicio de su turno, recibe {stacks} de daño directo (ignora Escudo) y pierde 1 carga.</color>",
            StatusEffectType.Vulnerability =>
                $"<color=#FF9933><b>Vulnerabilidad ({stacks})</b></color>\n<color=#E6E6E6>Recibe +50% de daño de los ataques durante {stacks} turno(s).</color>",
            StatusEffectType.Weakness =>
                $"<color=#CCCCCC><b>Debilidad ({stacks})</b></color>\n<color=#E6E6E6>Inflige -25% de daño con sus ataques durante {stacks} turno(s).</color>",
            StatusEffectType.Stun =>
                $"<color=#FFFF66><b>Aturdimiento ({stacks})</b></color>\n<color=#E6E6E6>No puede actuar durante {stacks} turno(s).</color>",
            _ => $"<b>{type} ({stacks})</b>"
        };
    }
}

public class StatusEffectTooltipHandler : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private StatusEffectHUD hud;
    private StatusEffectType statusType;
    private int stacks;
    private RectTransform targetRect;

    public void Setup(StatusEffectHUD ownerHud, StatusEffectType type, int amount, RectTransform rect)
    {
        hud = ownerHud;
        statusType = type;
        stacks = amount;
        targetRect = rect;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (hud != null)
        {
            hud.ShowTooltip(statusType, stacks, targetRect);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (hud != null)
        {
            hud.HideTooltip();
        }
    }
}
