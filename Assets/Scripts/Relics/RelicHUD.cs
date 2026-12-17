using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class RelicHUD : MonoBehaviour
{
    [Header("Referencias Opcionales (Auto-generadas si están vacías)")]
    public RectTransform relicsContainer;
    public GameObject relicIconPrefab;

    private Canvas mainCanvas;
    private RectTransform tooltipPanel;
    private TextMeshProUGUI tooltipText;
    private readonly List<GameObject> spawnedIcons = new List<GameObject>();
    private readonly Dictionary<string, RectTransform> spawnedRectsById = new Dictionary<string, RectTransform>();
    private readonly Dictionary<string, Coroutine> activePulsesById = new Dictionary<string, Coroutine>();
    private bool isSubscribedToManager = false;

    private void Start()
    {
        TrySubscribeToManager();
        EnsureContainerExists();
        EnsureTooltipExists();
        RefreshHUD();
    }

    private void OnEnable()
    {
        TrySubscribeToManager();
    }

    private void OnDisable()
    {
        if (isSubscribedToManager && RelicManager.Instance != null)
        {
            RelicManager.Instance.OnRelicsChanged -= RefreshHUD;
            RelicManager.Instance.OnRelicTriggered -= HandleRelicTriggered;
        }
        isSubscribedToManager = false;
        activePulsesById.Clear();
        HideTooltip();
    }

    private void TrySubscribeToManager()
    {
        if (isSubscribedToManager || RelicManager.Instance == null) return;
        RelicManager.Instance.OnRelicsChanged += RefreshHUD;
        RelicManager.Instance.OnRelicTriggered += HandleRelicTriggered;
        isSubscribedToManager = true;
    }

    private void EnsureContainerExists()
    {
        mainCanvas = GetComponentInParent<Canvas>();
        if (mainCanvas == null) mainCanvas = FindFirstObjectByType<Canvas>();
        if (mainCanvas == null || relicsContainer != null) return;

        GameObject panelObj = new GameObject("RelicsHUDPanel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(HorizontalLayoutGroup));
        panelObj.transform.SetParent(mainCanvas.transform, false);

        relicsContainer = panelObj.GetComponent<RectTransform>();
        relicsContainer.anchorMin = new Vector2(0f, 1f);
        relicsContainer.anchorMax = new Vector2(0f, 1f);
        relicsContainer.pivot = new Vector2(0f, 1f);
        relicsContainer.anchoredPosition = new Vector2(20f, -72f);
        relicsContainer.sizeDelta = new Vector2(420f, 58f);

        Image bg = panelObj.GetComponent<Image>();
        bg.color = new Color(0.08f, 0.07f, 0.12f, 0.55f);
        bg.raycastTarget = false;

        HorizontalLayoutGroup hlg = panelObj.GetComponent<HorizontalLayoutGroup>();
        hlg.padding = new RectOffset(8, 8, 5, 5);
        hlg.spacing = 8f;
        hlg.childAlignment = TextAnchor.MiddleLeft;
        hlg.childControlWidth = false;
        hlg.childControlHeight = false;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;
    }

    private void EnsureTooltipExists()
    {
        if (tooltipPanel != null || mainCanvas == null) return;

        GameObject tipObj = new GameObject("RelicTooltip", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        tipObj.transform.SetParent(mainCanvas.transform, false);
        tipObj.transform.SetAsLastSibling();

        tooltipPanel = tipObj.GetComponent<RectTransform>();
        tooltipPanel.anchorMin = new Vector2(0.5f, 0.5f);
        tooltipPanel.anchorMax = new Vector2(0.5f, 0.5f);
        tooltipPanel.pivot = new Vector2(0f, 1f);
        tooltipPanel.sizeDelta = new Vector2(310f, 105f);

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
        tooltipText.alignment = TextAlignmentOptions.TopLeft;
        tooltipText.fontSize = 14f;
        tooltipText.color = Color.white;
        tooltipText.textWrappingMode = TextWrappingModes.Normal;
        tooltipText.raycastTarget = false;

        tooltipPanel.gameObject.SetActive(false);
    }

    public void RefreshHUD()
    {
        EnsureContainerExists();
        if (relicsContainer == null) return;

        foreach (GameObject go in spawnedIcons)
        {
            if (go != null) Destroy(go);
        }
        spawnedIcons.Clear();
        spawnedRectsById.Clear();
        activePulsesById.Clear();

        if (RelicManager.Instance == null) return;

        var relics = RelicManager.Instance.activeRelics;
        relicsContainer.gameObject.SetActive(relics.Count > 0);

        foreach (RelicSO relic in relics)
        {
            if (relic == null) continue;
            GameObject slotObj = CreateRelicIconSlot(relic);
            spawnedIcons.Add(slotObj);
            if (slotObj != null && slotObj.TryGetComponent(out RectTransform rt))
            {
                spawnedRectsById[relic.GetId()] = rt;
            }
        }
    }

    private void HandleRelicTriggered(RelicSO triggeredRelic)
    {
        if (triggeredRelic == null || !isActiveAndEnabled) return;

        string id = triggeredRelic.GetId();
        if (!spawnedRectsById.TryGetValue(id, out RectTransform targetRt) || targetRt == null)
        {
            return;
        }

        if (activePulsesById.TryGetValue(id, out Coroutine running) && running != null)
        {
            StopCoroutine(running);
            targetRt.localScale = Vector3.one;
        }

        activePulsesById[id] = StartCoroutine(PulseRelicIconRoutine(id, targetRt, triggeredRelic.rarity));
    }

    private IEnumerator PulseRelicIconRoutine(string relicId, RectTransform targetRt, RelicRarity rarity)
    {
        if (targetRt == null) yield break;

        Image frameImg = targetRt.GetComponent<Image>();
        Color baseColor = GetRarityFrameColor(rarity);
        Color flashColor = new Color(1f, 0.90f, 0.30f, 1f);

        const float duration = 0.38f;
        float elapsed = 0f;
        while (elapsed < duration && targetRt != null)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            // Curva de pulso: sube rápido a 1.38x y vuelve suavemente a 1.0x
            float pulse = Mathf.Sin(t * Mathf.PI);
            float scale = 1f + (0.38f * pulse);
            targetRt.localScale = new Vector3(scale, scale, 1f);

            if (frameImg != null)
            {
                frameImg.color = Color.Lerp(baseColor, flashColor, pulse);
            }
            yield return null;
        }

        if (targetRt != null)
        {
            targetRt.localScale = Vector3.one;
        }
        if (frameImg != null)
        {
            frameImg.color = baseColor;
        }
        activePulsesById.Remove(relicId);
    }

    private GameObject CreateRelicIconSlot(RelicSO relic)
    {
        GameObject itemObj;
        Image iconImg;

        if (relicIconPrefab != null)
        {
            itemObj = Instantiate(relicIconPrefab, relicsContainer);
            iconImg = itemObj.GetComponentInChildren<Image>();
        }
        else
        {
            itemObj = new GameObject($"Relic_{relic.GetId()}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            itemObj.transform.SetParent(relicsContainer, false);

            RectTransform rt = itemObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(46f, 46f);

            Image frameBg = itemObj.GetComponent<Image>();
            frameBg.color = GetRarityFrameColor(relic.rarity);

            GameObject iconChild = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconChild.transform.SetParent(itemObj.transform, false);
            RectTransform iconRt = iconChild.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.1f, 0.1f);
            iconRt.anchorMax = new Vector2(0.9f, 0.9f);
            iconRt.offsetMin = Vector2.zero;
            iconRt.offsetMax = Vector2.zero;

            iconImg = iconChild.GetComponent<Image>();
            iconImg.raycastTarget = false;
        }

        if (iconImg != null)
        {
            iconImg.sprite = relic.icon;
            iconImg.preserveAspect = true;
            iconImg.color = relic.icon != null ? Color.white : new Color(1f, 1f, 1f, 0.2f);
        }

        RelicTooltipHandler hover = itemObj.GetComponent<RelicTooltipHandler>();
        if (hover == null) hover = itemObj.AddComponent<RelicTooltipHandler>();
        hover.Setup(this, relic, itemObj.GetComponent<RectTransform>());

        return itemObj;
    }

    private Color GetRarityFrameColor(RelicRarity rarity)
    {
        return rarity switch
        {
            RelicRarity.Common => new Color(0.26f, 0.28f, 0.34f, 0.95f),
            RelicRarity.Rare => new Color(0.16f, 0.34f, 0.56f, 0.95f),
            RelicRarity.Boss => new Color(0.55f, 0.38f, 0.12f, 0.95f),
            _ => new Color(0.24f, 0.24f, 0.30f, 0.95f)
        };
    }

    public void ShowTooltip(RelicSO relic, RectTransform targetRect)
    {
        if (relic == null || tooltipPanel == null || mainCanvas == null) return;

        tooltipText.text = relic.GetTooltipText();
        tooltipPanel.gameObject.SetActive(true);
        tooltipPanel.SetAsLastSibling();

        Vector3[] corners = new Vector3[4];
        targetRect.GetWorldCorners(corners);
        // Esquina inferior izquierda del icono (corners[0])
        Vector3 bottomLeftWorld = corners[0];

        RectTransform canvasRt = mainCanvas.GetComponent<RectTransform>();
        Camera cam = mainCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : mainCanvas.worldCamera;
        Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(cam, bottomLeftWorld);
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, screenPoint, cam, out Vector2 localPos))
        {
            localPos.y -= 8f;
            float maxX = (canvasRt.rect.width * 0.5f) - tooltipPanel.sizeDelta.x - 12f;
            float minX = -(canvasRt.rect.width * 0.5f) + 12f;
            localPos.x = Mathf.Clamp(localPos.x, minX, maxX);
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
}

public class RelicTooltipHandler : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private RelicHUD hud;
    private RelicSO relic;
    private RectTransform targetRect;

    public void Setup(RelicHUD ownerHud, RelicSO relicData, RectTransform rect)
    {
        hud = ownerHud;
        relic = relicData;
        targetRect = rect;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (hud != null && relic != null)
        {
            hud.ShowTooltip(relic, targetRect);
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
