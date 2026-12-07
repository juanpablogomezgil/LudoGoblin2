using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class BuildScreenController : MonoBehaviour
{
    private Canvas buildCanvas;
    private TextMeshProUGUI headerStatsText;
    private TextMeshProUGUI segmentCountLabel;
    private TextMeshProUGUI inventoryStatusText;
    private Button removeSegmentBtn;
    private Button addSegmentBtn;
    private Transform segmentsListContainer;
    private Transform shopListContainer;
    private GameObject rewardOverlayPanel;
    private List<RelicSO> shopRelicOffers = new List<RelicSO>();

    private void Start()
    {
        EnsureEventSystem();
        if (GameManager.Instance != null)
        {
            GameManager.Instance.InitializeCatalogsIfNeeded();
            GameManager.Instance.SaveRun();
        }
        if (RelicManager.Instance != null)
        {
            shopRelicOffers = RelicManager.Instance.GetAvailableShopRelics(2);
        }
        BuildUI();
        if (FindFirstObjectByType<RelicHUD>() == null)
        {
            gameObject.AddComponent<RelicHUD>();
        }
        RefreshAll();
    }

    private void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
        }
    }

    private void BuildUI()
    {
        buildCanvas = FindFirstObjectByType<Canvas>();
        if (buildCanvas == null)
        {
            GameObject canvasObj = new GameObject("BuildCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            buildCanvas = canvasObj.GetComponent<Canvas>();
            buildCanvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
        }

        // Fondo general
        GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bgObj.transform.SetParent(buildCanvas.transform, false);
        RectTransform bgRt = bgObj.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        bgObj.GetComponent<Image>().color = new Color(0.11f, 0.09f, 0.16f, 1f);

        // Cabecera
        headerStatsText = CreateText(bgObj.transform, "PANTALLA DE BUILD Y TIENDA", new Vector2(0f, 470f), new Vector2(1600f, 70f), 32f, new Color(1f, 0.86f, 0.3f, 1f));

        // Columna Izquierda: Editor de Segmentos de la Ruleta (Variable 4 a 10, recomendado 6 a 8)
        GameObject leftPanel = CreatePanel(bgObj.transform, "RouletteBuildPanel", new Vector2(-430f, 10f), new Vector2(880f, 760f), new Color(0.16f, 0.14f, 0.22f, 0.96f));
        CreateText(leftPanel.transform, "<b>CONFIGURACIÓN DE LA RULETA DE HABILIDADES</b>\n<size=75%>Haz clic en cualquier segmento para rotar la habilidad equipada</size>",
            new Vector2(0f, 330f), new Vector2(820f, 65f), 22f, Color.white);

        // Selector de número de segmentos variable (4 inicial hasta máximo 10, limitado por el inventario)
        segmentCountLabel = CreateText(leftPanel.transform, "Segmentos: 4/10", new Vector2(0f, 265f), new Vector2(360f, 45f), 20f, new Color(0.6f, 0.9f, 1f, 1f));
        removeSegmentBtn = CreateButton(leftPanel.transform, "- Segmento", new Vector2(-260f, 265f), new Vector2(150f, 42f), new Color(0.55f, 0.3f, 0.3f, 1f), () => ChangeSegmentCount(-1));
        addSegmentBtn = CreateButton(leftPanel.transform, "+ Segmento", new Vector2(260f, 265f), new Vector2(150f, 42f), new Color(0.3f, 0.55f, 0.35f, 1f), () => ChangeSegmentCount(1));

        GameObject segContainerObj = new GameObject("SegmentsList", typeof(RectTransform), typeof(VerticalLayoutGroup));
        segContainerObj.transform.SetParent(leftPanel.transform, false);
        RectTransform segRt = segContainerObj.GetComponent<RectTransform>();
        segRt.anchoredPosition = new Vector2(0f, -20f);
        segRt.sizeDelta = new Vector2(820f, 480f);

        VerticalLayoutGroup vlgLeft = segContainerObj.GetComponent<VerticalLayoutGroup>();
        vlgLeft.spacing = 8f;
        vlgLeft.padding = new RectOffset(10, 10, 6, 6);
        vlgLeft.childControlWidth = true;
        vlgLeft.childControlHeight = true;
        vlgLeft.childForceExpandWidth = true;
        vlgLeft.childForceExpandHeight = true;
        segmentsListContainer = segContainerObj.transform;

        inventoryStatusText = CreateText(leftPanel.transform, "Inventario sin equipar: Ninguno", new Vector2(0f, -325f), new Vector2(820f, 70f), 16f, new Color(0.85f, 0.9f, 1f, 1f));

        // Columna Derecha: Tienda de Dados Consumibles y Curación de Posada
        GameObject rightPanel = CreatePanel(bgObj.transform, "ShopPanel", new Vector2(450f, 10f), new Vector2(820f, 760f), new Color(0.16f, 0.14f, 0.22f, 0.96f));
        CreateText(rightPanel.transform, "<b>TIENDA DEL CASINO (DADOS ESPECIALES)</b>\n<size=75%>Compra dados consumibles para invocarlos en momentos críticos</size>",
            new Vector2(0f, 330f), new Vector2(780f, 65f), 22f, Color.white);

        GameObject shopContainerObj = new GameObject("ShopList", typeof(RectTransform), typeof(VerticalLayoutGroup));
        shopContainerObj.transform.SetParent(rightPanel.transform, false);
        RectTransform shopRt = shopContainerObj.GetComponent<RectTransform>();
        shopRt.anchoredPosition = new Vector2(0f, -20f);
        shopRt.sizeDelta = new Vector2(760f, 580f);

        VerticalLayoutGroup vlgRight = shopContainerObj.GetComponent<VerticalLayoutGroup>();
        vlgRight.spacing = 10f;
        vlgRight.padding = new RectOffset(10, 10, 6, 6);
        vlgRight.childControlWidth = true;
        vlgRight.childControlHeight = true;
        vlgRight.childForceExpandWidth = true;
        vlgRight.childForceExpandHeight = true;
        shopListContainer = shopContainerObj.transform;

        // Botones Inferiores: Curar en el Casino / Iniciar Combate / Menú Principal
        CreateButton(bgObj.transform, "Restaurar +25 HP (15 Oro)", new Vector2(-420f, -450f), new Vector2(340f, 62f), new Color(0.25f, 0.58f, 0.45f, 1f), () =>
        {
            if (GameManager.Instance != null && GameManager.Instance.gold >= 15 && GameManager.Instance.playerCurrentHealth < GameManager.Instance.playerMaxHealth)
            {
                GameManager.Instance.gold -= 15;
                GameManager.Instance.playerCurrentHealth = Mathf.Min(GameManager.Instance.playerMaxHealth, GameManager.Instance.playerCurrentHealth + 25);
                AudioManager.Instance?.PlayHealSound();
                GameManager.Instance.SaveRun();
                RefreshAll();
            }
        });

        CreateButton(bgObj.transform, "¡INICIAR COMBATE! (Entrar a la Sala)", new Vector2(60f, -450f), new Vector2(460f, 66f), new Color(0.22f, 0.72f, 0.32f, 1f), () =>
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SaveRun();
                GameManager.Instance.LoadSceneSafe(GameManager.CombatSceneName, GameManager.CombatSceneName);
            }
        });

        CreateButton(bgObj.transform, "Guardar y Salir al Menú", new Vector2(560f, -450f), new Vector2(320f, 62f), new Color(0.45f, 0.35f, 0.55f, 1f), () =>
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SaveRun();
                GameManager.Instance.LoadSceneSafe(GameManager.MainMenuSceneName, GameManager.CombatSceneName);
            }
        });
    }

    private void ChangeSegmentCount(int delta)
    {
        if (GameManager.Instance == null) return;
        GameManager gm = GameManager.Instance;
        int maxAllowed = Mathf.Min(10, gm.ownedAbilities.Count);
        gm.rouletteSegmentCount = Mathf.Clamp(gm.rouletteSegmentCount + delta, Mathf.Min(4, maxAllowed), maxAllowed);
        gm.SyncEquippedRouletteSize();
        gm.SaveRun();
        RefreshAll();
    }

    private void CycleSegmentAbility(int segmentIndex)
    {
        if (GameManager.Instance == null) return;
        if (GameManager.Instance.SwapSegmentWithNextUnequipped(segmentIndex))
        {
            GameManager.Instance.SaveRun();
            RefreshAll();
        }
    }

    private void BuyConsumable(int index)
    {
        if (GameManager.Instance == null) return;
        var shop = GameManager.Instance.consumableDiceCatalog;
        if (index < 0 || index >= shop.Count) return;

        ConsumableDiceEntry item = shop[index];
        if (GameManager.Instance.gold < item.Price) return;

        GameManager.Instance.gold -= item.Price;
        item.count++;
        AudioManager.Instance?.PlayShopBuySound();
        GameManager.Instance.SaveRun();
        RefreshAll();
    }

    private void RefreshAll()
    {
        if (GameManager.Instance == null) return;
        GameManager gm = GameManager.Instance;

        EnemySO nextEnemySO = gm.SelectEncounterEnemy();
        string nextEnemy = nextEnemySO != null
            ? (nextEnemySO.enemyType == EnemyType.Boss ? $"{nextEnemySO.enemyName} (JEFE FINAL)" : nextEnemySO.enemyName)
            : (gm.IsBossCombat() ? "JEFE DEL CASINO" : "Enemigo Aleatorio");

        if (headerStatsText != null)
        {
            headerStatsText.text =
                $"<b>ANTESALA DE BUILD — PRÓXIMA SALA {gm.currentRoom}/{gm.maxRooms}: {nextEnemy}</b>\n" +
                $"<size=75%><color=#66FF66>HP Kael: {gm.playerCurrentHealth}/{gm.playerMaxHealth}</color>   |   <color=#FFD700>Oro disponible: {gm.gold}</color></size>";
        }

        if (segmentCountLabel != null)
        {
            segmentCountLabel.text = $"Segmentos: <b>{gm.rouletteSegmentCount}/10</b>  <size=75%>(Inventario: {gm.ownedAbilities.Count})</size>";
        }

        if (removeSegmentBtn != null)
        {
            removeSegmentBtn.interactable = gm.rouletteSegmentCount > 4;
        }

        if (addSegmentBtn != null)
        {
            addSegmentBtn.interactable = gm.rouletteSegmentCount < 10 && gm.rouletteSegmentCount < gm.ownedAbilities.Count;
        }

        List<int> unequippedIndices = gm.GetUnequippedInventoryIndices();
        bool hasUnequipped = unequippedIndices.Count > 0;
        if (inventoryStatusText != null)
        {
            if (hasUnequipped)
            {
                List<string> names = new List<string>();
                foreach (int idx in unequippedIndices)
                {
                    if (gm.ownedAbilities[idx] != null) names.Add(gm.ownedAbilities[idx].abilityName);
                }
                inventoryStatusText.text = $"<b>Inventario sin equipar ({names.Count}):</b> <color=#88EEFF>{string.Join(", ", names)}</color>\n<size=85%>Haz clic en un segmento de arriba para intercambiarlo por una habilidad de tu inventario.</size>";
            }
            else
            {
                inventoryStatusText.text = "<color=#B8B8C8>Inventario sin equipar: Ninguna habilidad extra (todas tus habilidades están equipadas en la ruleta).</color>";
            }
        }

        // Reconstruir lista de segmentos de la ruleta
        foreach (Transform child in segmentsListContainer) Destroy(child.gameObject);
        for (int i = 0; i < gm.equippedRouletteAbilities.Count; i++)
        {
            int segIndex = i;
            AbilitySO ab = gm.equippedRouletteAbilities[i];
            string abName = ab != null ? ab.abilityName : "Vacío";
            string abDesc = ab != null ? $"{ab.GetRequirementSummary()} — {ab.description}" : "";
            string swapTag = hasUnequipped ? "  [Cambiar]" : "";
            Sprite abIcon = ab != null ? ab.icon : null;

            Button segBtn = CreateButton(segmentsListContainer,
                $"Segmento #{i + 1}: <color=#FFE066>{abName}</color>  <size=78%>({abDesc})</size>{swapTag}",
                Vector2.zero, new Vector2(780f, 50f), new Color(0.24f, 0.22f, 0.34f, 1f),
                () => CycleSegmentAbility(segIndex));
            segBtn.interactable = hasUnequipped;

            if (abIcon != null && segBtn != null)
            {
                GameObject iconObj = new GameObject("AbilityIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
                iconObj.transform.SetParent(segBtn.transform, false);
                LayoutElement le = iconObj.GetComponent<LayoutElement>();
                le.ignoreLayout = true;

                RectTransform iconRt = iconObj.GetComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(0f, 0.5f);
                iconRt.anchorMax = new Vector2(0f, 0.5f);
                iconRt.pivot = new Vector2(0.5f, 0.5f);
                iconRt.anchoredPosition = new Vector2(28f, 0f);
                iconRt.sizeDelta = new Vector2(38f, 38f);

                Image img = iconObj.GetComponent<Image>();
                img.sprite = abIcon;
                img.preserveAspect = true;
                img.raycastTarget = false;
            }
        }

        // Reconstruir tienda de dados consumibles
        foreach (Transform child in shopListContainer) Destroy(child.gameObject);
        for (int i = 0; i < gm.consumableDiceCatalog.Count; i++)
        {
            int itemIndex = i;
            ConsumableDiceEntry entry = gm.consumableDiceCatalog[i];
            bool canAfford = gm.gold >= entry.Price;
            string statsSummary = entry.diceData != null
                ? $"{entry.diceData.GetDiceRollSummary()} | {entry.diceData.GetActionSummary()}"
                : entry.Description;

            Button b = CreateButton(shopListContainer,
                $"<color=#88EEFF>{entry.DisplayName}</color> (Tienes: x{entry.count}) — <color=#FFD700>{entry.Price} Oro</color>\n<size=72%>{statsSummary}</size>\n<size=70%><color=#D8D8D8>{entry.Description}</color></size>",
                Vector2.zero, new Vector2(740f, 82f),
                canAfford ? new Color(0.22f, 0.36f, 0.48f, 1f) : new Color(0.25f, 0.22f, 0.25f, 0.7f),
                () => BuyConsumable(itemIndex));
            b.interactable = canAfford;

            // Desplazar texto a la derecha para dejar espacio al icono del dado
            TextMeshProUGUI btnText = b.GetComponentInChildren<TextMeshProUGUI>();
            if (btnText != null)
            {
                RectTransform txtRt = btnText.GetComponent<RectTransform>();
                txtRt.anchorMin = Vector2.zero;
                txtRt.anchorMax = Vector2.one;
                txtRt.offsetMin = new Vector2(82f, 4f);
                txtRt.offsetMax = new Vector2(-12f, -4f);
                btnText.alignment = TextAlignmentOptions.MidlineLeft;
            }

            // Contenedor de imagen del dado en la tienda
            Sprite diceIcon = entry.Icon;
            GameObject iconObj = new GameObject("ShopDiceIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
            iconObj.transform.SetParent(b.transform, false);
            iconObj.GetComponent<LayoutElement>().ignoreLayout = true;

            RectTransform iconRt = iconObj.GetComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0f, 0.5f);
            iconRt.anchorMax = new Vector2(0f, 0.5f);
            iconRt.pivot = new Vector2(0.5f, 0.5f);
            iconRt.anchoredPosition = new Vector2(42f, 0f);
            iconRt.sizeDelta = new Vector2(56f, 56f);

            Image img = iconObj.GetComponent<Image>();
            img.sprite = diceIcon;
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.color = diceIcon != null
                ? (canAfford ? Color.white : new Color(0.65f, 0.65f, 0.65f, 0.7f))
                : new Color(1f, 1f, 1f, 0.12f);
        }

        // Reliquias disponibles en la tienda
        if (RelicManager.Instance != null && shopRelicOffers.Count > 0)
        {
            foreach (RelicSO relic in shopRelicOffers)
            {
                if (relic == null || RelicManager.Instance.HasRelic(relic)) continue;
                bool canAffordRelic = gm.gold >= relic.shopPrice;
                string rColor = relic.GetRarityColorHex();

                Button rb = CreateButton(shopListContainer,
                    $"<color={rColor}>[Reliquia] {relic.relicName}</color> ({relic.rarity}) — <color=#FFD700>{relic.shopPrice} Oro</color>\n<size=72%><color=#D8D8D8>{relic.description}</color></size>",
                    Vector2.zero, new Vector2(740f, 74f),
                    canAffordRelic ? new Color(0.32f, 0.24f, 0.42f, 1f) : new Color(0.25f, 0.22f, 0.25f, 0.7f),
                    () =>
                    {
                        if (RelicManager.Instance.TryBuyRelic(relic))
                        {
                            RefreshAll();
                        }
                    });
                rb.interactable = canAffordRelic;

                TextMeshProUGUI rTxt = rb.GetComponentInChildren<TextMeshProUGUI>();
                if (rTxt != null)
                {
                    RectTransform txtRt = rTxt.GetComponent<RectTransform>();
                    txtRt.anchorMin = Vector2.zero;
                    txtRt.anchorMax = Vector2.one;
                    txtRt.offsetMin = new Vector2(82f, 4f);
                    txtRt.offsetMax = new Vector2(-12f, -4f);
                    rTxt.alignment = TextAlignmentOptions.MidlineLeft;
                }

                GameObject iconObj = new GameObject("ShopRelicIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
                iconObj.transform.SetParent(rb.transform, false);
                iconObj.GetComponent<LayoutElement>().ignoreLayout = true;

                RectTransform iconRt = iconObj.GetComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(0f, 0.5f);
                iconRt.anchorMax = new Vector2(0f, 0.5f);
                iconRt.pivot = new Vector2(0.5f, 0.5f);
                iconRt.anchoredPosition = new Vector2(42f, 0f);
                iconRt.sizeDelta = new Vector2(52f, 52f);

                Image img = iconObj.GetComponent<Image>();
                img.sprite = relic.icon;
                img.preserveAspect = true;
                img.raycastTarget = false;
                img.color = relic.icon != null
                    ? (canAffordRelic ? Color.white : new Color(0.65f, 0.65f, 0.65f, 0.7f))
                    : new Color(1f, 1f, 1f, 0.12f);
            }
        }

        RefreshRewardModal();
    }

    private void RefreshRewardModal()
    {
        if (rewardOverlayPanel != null)
        {
            Destroy(rewardOverlayPanel);
            rewardOverlayPanel = null;
        }

        GameManager gm = GameManager.Instance;
        if (gm == null || !gm.hasPendingAbilityReward || gm.currentRewardChoices.Count == 0 || buildCanvas == null)
        {
            return;
        }

        rewardOverlayPanel = new GameObject("AbilityRewardOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        rewardOverlayPanel.transform.SetParent(buildCanvas.transform, false);
        rewardOverlayPanel.transform.SetAsLastSibling();

        RectTransform overlayRt = rewardOverlayPanel.GetComponent<RectTransform>();
        overlayRt.anchorMin = Vector2.zero;
        overlayRt.anchorMax = Vector2.one;
        overlayRt.offsetMin = Vector2.zero;
        overlayRt.offsetMax = Vector2.zero;
        rewardOverlayPanel.GetComponent<Image>().color = new Color(0.04f, 0.03f, 0.08f, 0.88f);

        GameObject modalBox = CreatePanel(rewardOverlayPanel.transform, "RewardModalBox", Vector2.zero, new Vector2(1380f, 640f), new Color(0.14f, 0.12f, 0.22f, 0.98f));

        CreateText(modalBox.transform,
            "<b>¡RECOMPENSA DE COMBATE!</b>\n<size=70%>Elige 1 de las 3 habilidades generadas al azar para añadirla a tu colección</size>",
            new Vector2(0f, 255f), new Vector2(1260f, 90f), 30f, new Color(1f, 0.86f, 0.3f, 1f));

        GameObject cardsRow = new GameObject("RewardCardsRow", typeof(RectTransform), typeof(HorizontalLayoutGroup));
        cardsRow.transform.SetParent(modalBox.transform, false);
        RectTransform rowRt = cardsRow.GetComponent<RectTransform>();
        rowRt.anchoredPosition = new Vector2(0f, -5f);
        rowRt.sizeDelta = new Vector2(1280f, 380f);

        HorizontalLayoutGroup hlg = cardsRow.GetComponent<HorizontalLayoutGroup>();
        hlg.spacing = 24f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = true;
        hlg.childForceExpandHeight = true;

        bool canExpandSegment = gm.rouletteSegmentCount < 10;

        for (int i = 0; i < gm.currentRewardChoices.Count; i++)
        {
            AbilitySO choice = gm.currentRewardChoices[i];
            if (choice == null) continue;

            GameObject card = new GameObject($"RewardCard_{i}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            card.transform.SetParent(cardsRow.transform, false);
            card.GetComponent<Image>().color = new Color(0.22f, 0.19f, 0.32f, 1f);

            // Icono
            Sprite icon = choice.icon != null ? choice.icon : AbilityIconFactory.GetIconForAbility(choice);
            if (icon != null)
            {
                GameObject iconObj = new GameObject("CardIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                iconObj.transform.SetParent(card.transform, false);
                RectTransform iconRt = iconObj.GetComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(0.5f, 1f);
                iconRt.anchorMax = new Vector2(0.5f, 1f);
                iconRt.pivot = new Vector2(0.5f, 1f);
                iconRt.anchoredPosition = new Vector2(0f, -18f);
                iconRt.sizeDelta = new Vector2(72f, 72f);

                Image img = iconObj.GetComponent<Image>();
                img.sprite = icon;
                img.preserveAspect = true;
                img.raycastTarget = false;
            }

            CreateText(card.transform,
                $"<color=#FFE066><b>{choice.abilityName}</b></color>\n<size=78%><color=#88EEFF>{choice.GetRequirementSummary()}</color></size>\n<size=78%><color=#99FF99>{choice.GetEffectSummary()}</color></size>\n\n<size=74%>{choice.description}</size>",
                new Vector2(0f, -20f), new Vector2(360f, 190f), 20f, Color.white);

            if (canExpandSegment)
            {
                CreateButton(card.transform, "Añadir y +1 Segmento", new Vector2(0f, -125f), new Vector2(320f, 44f), new Color(0.22f, 0.65f, 0.35f, 1f), () =>
                {
                    gm.ClaimAbilityReward(choice, expandSegmentIfPossible: true);
                    RefreshAll();
                });

                CreateButton(card.transform, "Solo Guardar en Inventario", new Vector2(0f, -175f), new Vector2(320f, 38f), new Color(0.28f, 0.42f, 0.60f, 1f), () =>
                {
                    gm.ClaimAbilityReward(choice, expandSegmentIfPossible: false);
                    RefreshAll();
                });
            }
            else
            {
                CreateButton(card.transform, "Añadir al Inventario", new Vector2(0f, -145f), new Vector2(320f, 48f), new Color(0.28f, 0.42f, 0.60f, 1f), () =>
                {
                    gm.ClaimAbilityReward(choice, expandSegmentIfPossible: false);
                    RefreshAll();
                });
            }
        }

        CreateButton(modalBox.transform, "Omitir Recompensa", new Vector2(0f, -255f), new Vector2(280f, 46f), new Color(0.45f, 0.25f, 0.28f, 1f), () =>
        {
            gm.ClaimAbilityReward(null, expandSegmentIfPossible: false);
            RefreshAll();
        });
    }

    private GameObject CreatePanel(Transform parent, string name, Vector2 pos, Vector2 size, Color color)
    {
        GameObject panel = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(parent, false);
        RectTransform rt = panel.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        panel.GetComponent<Image>().color = color;
        return panel;
    }

    private TextMeshProUGUI CreateText(Transform parent, string text, Vector2 pos, Vector2 size, float fontSize, Color color)
    {
        GameObject obj = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.fontSize = fontSize;
        tmp.color = color;
        return tmp;
    }

    private Button CreateButton(Transform parent, string label, Vector2 pos, Vector2 size, Color bgColor, UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = new GameObject("Button", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(parent, false);
        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        btnObj.GetComponent<Image>().color = bgColor;
        Button btn = btnObj.GetComponent<Button>();
        btn.onClick.AddListener(() => AudioManager.Instance?.PlayButtonClick());
        btn.onClick.AddListener(onClick);

        CreateText(btnObj.transform, label, Vector2.zero, size, 17f, Color.white);
        return btn;
    }
}
