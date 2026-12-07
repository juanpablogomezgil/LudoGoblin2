using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class ConsumableBeltUI : MonoBehaviour
{
    public TurnManager turnManager;
    public DiceManager diceManager;

    private Canvas mainCanvas;
    private RectTransform beltContainer;
    private List<Button> itemButtons = new List<Button>();
    private List<Image> itemIcons = new List<Image>();
    private List<TextMeshProUGUI> itemCountBadges = new List<TextMeshProUGUI>();

    private RectTransform tooltipPanel;
    private TextMeshProUGUI tooltipText;

    public void Initialize(TurnManager tm, DiceManager dm)
    {
        turnManager = tm;
        diceManager = dm;
        BuildBeltUI();
        RefreshUI();
    }

    private void BuildBeltUI()
    {
        if (beltContainer != null) return;

        mainCanvas = FindFirstObjectByType<Canvas>();
        if (mainCanvas == null || GameManager.Instance == null) return;

        GameObject panelObj = new GameObject("ConsumableDiceBelt", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(HorizontalLayoutGroup));
        panelObj.transform.SetParent(mainCanvas.transform, false);

        beltContainer = panelObj.GetComponent<RectTransform>();
        beltContainer.anchorMin = new Vector2(0.5f, 0.5f);
        beltContainer.anchorMax = new Vector2(0.5f, 0.5f);
        beltContainer.pivot = new Vector2(0.5f, 0.5f);
        beltContainer.anchoredPosition = new Vector2(-575f, -460f);
        beltContainer.sizeDelta = new Vector2(740f, 76f);

        Image panelBg = panelObj.GetComponent<Image>();
        panelBg.color = new Color(0.12f, 0.1f, 0.16f, 0.88f);

        HorizontalLayoutGroup hlg = panelObj.GetComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(8, 8, 6, 6);
        hlg.spacing = 8f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;

        var catalog = GameManager.Instance.consumableDiceCatalog;
        for (int i = 0; i < catalog.Count; i++)
        {
            int index = i;
            ConsumableDiceEntry entry = catalog[i];

            GameObject btnObj = new GameObject($"Btn_{entry.Id}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(beltContainer, false);

            Image btnBg = btnObj.GetComponent<Image>();
            btnBg.color = GetFrameColorForBonus(entry.BonusType);

            Button btn = btnObj.GetComponent<Button>();
            btn.onClick.AddListener(() => OnConsumableClicked(index));

            // Imagen principal del dado consumible
            GameObject iconObj = new GameObject("DiceIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconObj.transform.SetParent(btnObj.transform, false);
            RectTransform iconRt = iconObj.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.1f, 0.1f);
            iconRt.anchorMax = new Vector2(0.9f, 0.9f);
            iconRt.offsetMin = Vector2.zero;
            iconRt.offsetMax = Vector2.zero;

            Image iconImg = iconObj.GetComponent<Image>();
            iconImg.sprite = entry.Icon;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            // Pequeña insignia numérica de cantidad restante en la esquina inferior derecha
            GameObject badgeObj = new GameObject("CountBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            badgeObj.transform.SetParent(btnObj.transform, false);
            RectTransform badgeRt = badgeObj.GetComponent<RectTransform>();
            badgeRt.anchorMin = new Vector2(1f, 0f);
            badgeRt.anchorMax = new Vector2(1f, 0f);
            badgeRt.pivot = new Vector2(1f, 0f);
            badgeRt.anchoredPosition = new Vector2(-4f, 2f);
            badgeRt.sizeDelta = new Vector2(40f, 20f);

            TextMeshProUGUI badgeTmp = badgeObj.GetComponent<TextMeshProUGUI>();
            badgeTmp.alignment = TextAlignmentOptions.BottomRight;
            badgeTmp.fontSize = 13f;
            badgeTmp.fontStyle = FontStyles.Bold;
            badgeTmp.color = Color.white;
            badgeTmp.raycastTarget = false;

            // Hover tooltip sobre cada dado
            ConsumableDiceHoverHandler hover = btnObj.AddComponent<ConsumableDiceHoverHandler>();
            hover.Setup(this, entry, btnObj.GetComponent<RectTransform>());

            itemButtons.Add(btn);
            itemIcons.Add(iconImg);
            itemCountBadges.Add(badgeTmp);
        }

        BuildTooltipUI();
    }

    private void BuildTooltipUI()
    {
        if (tooltipPanel != null || mainCanvas == null) return;

        GameObject tipObj = new GameObject("ConsumableDiceTooltip", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        tipObj.transform.SetParent(mainCanvas.transform, false);
        tipObj.transform.SetAsLastSibling();

        tooltipPanel = tipObj.GetComponent<RectTransform>();
        tooltipPanel.anchorMin = new Vector2(0.5f, 0.5f);
        tooltipPanel.anchorMax = new Vector2(0.5f, 0.5f);
        tooltipPanel.pivot = new Vector2(0.5f, 0f);
        tooltipPanel.sizeDelta = new Vector2(320f, 118f);

        Image tipBg = tipObj.GetComponent<Image>();
        tipBg.color = new Color(0.08f, 0.07f, 0.12f, 0.96f);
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

    public void ShowTooltip(ConsumableDiceEntry entry, RectTransform targetRect)
    {
        if (entry == null || entry.diceData == null || tooltipPanel == null || mainCanvas == null) return;

        tooltipText.text = entry.diceData.GetHoverTooltipText();
        tooltipPanel.gameObject.SetActive(true);
        tooltipPanel.SetAsLastSibling();

        // Posicionar el tooltip justo encima del dado sobre el que está el cursor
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
            localPos.y += 10f;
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

    private Color GetFrameColorForBonus(SpecialDiceBonusType bonus)
    {
        return bonus switch
        {
            SpecialDiceBonusType.IronArmor => new Color(0.20f, 0.30f, 0.42f, 0.95f),
            SpecialDiceBonusType.HealBasic => new Color(0.18f, 0.38f, 0.25f, 0.95f),
            SpecialDiceBonusType.HealSuperiorCleanse => new Color(0.15f, 0.40f, 0.36f, 0.95f),
            SpecialDiceBonusType.PoisonEnemy => new Color(0.32f, 0.20f, 0.42f, 0.95f),
            _ => new Color(0.24f, 0.22f, 0.30f, 0.95f)
        };
    }

    private void OnConsumableClicked(int index)
    {
        if (turnManager == null || turnManager.state != BattleState.PlayerTurn) return;
        if (diceManager == null || GameManager.Instance == null) return;

        var catalog = GameManager.Instance.consumableDiceCatalog;
        if (index < 0 || index >= catalog.Count) return;

        ConsumableDiceEntry entry = catalog[index];
        if (entry.count <= 0 || entry.diceData == null) return;

        entry.count--;
        AudioManager.Instance?.PlaySpecialDiceUseSound();
        diceManager.SpawnConsumableDice(entry.diceData);

        RefreshUI();
    }

    public void RefreshUI()
    {
        if (GameManager.Instance == null) return;
        var catalog = GameManager.Instance.consumableDiceCatalog;
        bool isPlayerTurn = turnManager != null && turnManager.state == BattleState.PlayerTurn;

        for (int i = 0; i < itemButtons.Count && i < catalog.Count; i++)
        {
            ConsumableDiceEntry entry = catalog[i];
            bool canUse = isPlayerTurn && entry.count > 0;
            itemButtons[i].interactable = canUse;

            if (itemIcons[i] != null)
            {
                itemIcons[i].sprite = entry.Icon;
                if (entry.Icon == null)
                {
                    itemIcons[i].color = new Color(1f, 1f, 1f, 0.12f);
                }
                else
                {
                    itemIcons[i].color = entry.count > 0
                        ? (isPlayerTurn ? Color.white : new Color(0.8f, 0.8f, 0.8f, 0.85f))
                        : new Color(0.4f, 0.4f, 0.4f, 0.45f);
                }
            }

            if (itemCountBadges[i] != null)
            {
                itemCountBadges[i].text = $"x{entry.count}";
                itemCountBadges[i].color = entry.count > 0 ? Color.white : new Color(0.65f, 0.65f, 0.65f, 0.7f);
            }
        }
    }

    private void OnDisable()
    {
        HideTooltip();
    }
}

public class ConsumableDiceHoverHandler : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private ConsumableBeltUI ownerBelt;
    private ConsumableDiceEntry entry;
    private RectTransform targetRect;

    public void Setup(ConsumableBeltUI belt, ConsumableDiceEntry diceEntry, RectTransform rect)
    {
        ownerBelt = belt;
        entry = diceEntry;
        targetRect = rect;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (ownerBelt != null && entry != null)
        {
            ownerBelt.ShowTooltip(entry, targetRect);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (ownerBelt != null)
        {
            ownerBelt.HideTooltip();
        }
    }
}
