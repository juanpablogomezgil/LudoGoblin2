using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using MoreMountains.Feedbacks;

public class BuildScreenController : MonoBehaviour
{
    private Canvas buildCanvas;
    private TextMeshProUGUI headerStatsText;

    // Vista 1: Mapa de Nodos del Casino-Mazmorra
    private GameObject mapViewRoot;
    private RectTransform mapNodesArea;

    // Vista 2: Editor de Ruleta y Tienda / Forja
    private GameObject buildShopViewRoot;
    private TextMeshProUGUI segmentCountLabel;
    private TextMeshProUGUI inventoryStatusText;
    private TextMeshProUGUI shopHeaderNoteText;
    private Button removeSegmentBtn;
    private Button addSegmentBtn;
    private Button healInnBtn;
    private Button finishBuildOrShopBtn;
    private TextMeshProUGUI finishBuildOrShopLabel;
    private Transform segmentsListContainer;
    private Transform shopListContainer;

    // Modales: Recompensa post-combate, Selector de Mejora/Eliminación y Eventos de Casino
    private GameObject rewardOverlayPanel;
    private GameObject abilityPickerModal;
    private EventPanelUI eventPanelUI;

    private bool isShowingMapView = true;
    private bool isInsideShopNode = false;
    private List<RelicSO> shopRelicOffers = new List<RelicSO>();

    [Header("Feel Feedbacks")]
    public MMF_Player headerPulseFeedback;

    private void Start()
    {
        EnsureEventSystem();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.InitializeCatalogsIfNeeded();
        }

        if (RunMapManager.Instance != null && RunMapManager.Instance.nodes.Count == 0)
        {
            RunMapManager.Instance.GenerateNewMap();
        }

        RefreshShopRelicOffers();

        eventPanelUI = GetComponent<EventPanelUI>();
        if (eventPanelUI == null)
        {
            eventPanelUI = gameObject.AddComponent<EventPanelUI>();
        }

        BuildUI();

        if (FindFirstObjectByType<RelicHUD>() == null)
        {
            gameObject.AddComponent<RelicHUD>();
        }

        // Si había un nodo de Tienda o Evento pendiente al recargar partida, lo retomamos
        ResumePendingNonCombatNodeIfAny();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.SaveRun();
        }

        RefreshAll();
    }

    private void RefreshShopRelicOffers()
    {
        if (RelicManager.Instance != null)
        {
            shopRelicOffers = RelicManager.Instance.GetAvailableShopRelics(2);
        }
    }

    private void ResumePendingNonCombatNodeIfAny()
    {
        if (RunMapManager.Instance == null || !RunMapManager.Instance.activeNodePendingCompletion)
        {
            isShowingMapView = true;
            isInsideShopNode = false;
            return;
        }

        RoomNode active = RunMapManager.Instance.GetNode(RunMapManager.Instance.activeNodeId);
        if (active == null)
        {
            isShowingMapView = true;
            isInsideShopNode = false;
            return;
        }

        if (active.nodeType == RoomNodeType.Shop)
        {
            isInsideShopNode = true;
            isShowingMapView = false;
        }
        else if (active.nodeType == RoomNodeType.CasinoEvent)
        {
            isShowingMapView = true;
            isInsideShopNode = false;
            OpenCasinoEventForActiveNode();
        }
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
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        // Fondo general
        GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bgObj.transform.SetParent(buildCanvas.transform, false);
        RectTransform bgRt = bgObj.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        bgObj.GetComponent<Image>().color = new Color(0.10f, 0.08f, 0.15f, 1f);

        // Cabecera compartida (HP, Oro, Piso actual)
        headerStatsText = CreateText(bgObj.transform, "CASINO-MAZMORRA DEL REY GOBLIN", new Vector2(0f, 472f), new Vector2(1500f, 74f), 30f, new Color(1f, 0.86f, 0.3f, 1f));
        if (headerPulseFeedback == null && headerStatsText != null)
        {
            headerPulseFeedback = FeelFeedbackFactory.CreatePunchScalePlayer(gameObject, headerStatsText.transform, 1.08f, 0.18f, "Feel_ShopHeaderPulse");
        }

        BuildMapViewUI(bgObj.transform);
        BuildRouletteAndShopViewUI(bgObj.transform);
    }

    // =========================================================================
    // VISTA 1: MAPA DE NODOS / SELECCIÓN DE SALAS
    // =========================================================================
    private void BuildMapViewUI(Transform parent)
    {
        mapViewRoot = new GameObject("MapViewRoot", typeof(RectTransform));
        mapViewRoot.transform.SetParent(parent, false);
        RectTransform rootRt = mapViewRoot.GetComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        GameObject mapFrame = CreatePanel(mapViewRoot.transform, "MapBoardPanel", new Vector2(0f, 12f), new Vector2(1740f, 740f), new Color(0.14f, 0.12f, 0.21f, 0.96f));
        Outline outline = mapFrame.AddComponent<Outline>();
        outline.effectColor = new Color(0.75f, 0.60f, 0.22f, 0.65f);
        outline.effectDistance = new Vector2(2f, -2f);

        CreateText(mapFrame.transform,
            "<b>MAPA DEL CASINO-MAZMORRA (3 PISOS) — ELIGE TU PRÓXIMA SALA</b>\n" +
            "<size=72%><color=#CCCCCC>⚔ Combate Normal   |   <color=#FFB84D>💀 Élite (+Oro y Reliquia)</color>   |   <color=#66FF99>💰 Tienda y Forja</color>   |   <color=#DDA0FF>🎲 Evento de Casino (?)</color>   |   <color=#FF6666>👑 Jefe de Piso (Avanza de Piso)</color></color></size>",
            new Vector2(0f, 320f), new Vector2(1640f, 68f), 23f, Color.white);

        GameObject nodesAreaObj = new GameObject("MapNodesArea", typeof(RectTransform));
        nodesAreaObj.transform.SetParent(mapFrame.transform, false);
        mapNodesArea = nodesAreaObj.GetComponent<RectTransform>();
        mapNodesArea.anchoredPosition = new Vector2(0f, -25f);
        mapNodesArea.sizeDelta = new Vector2(1640f, 580f);

        // Botones inferiores del Mapa
        CreateButton(mapViewRoot.transform, "⚙ Editar Ruleta / Inventario y Antesala", new Vector2(-230f, -450f), new Vector2(470f, 62f), new Color(0.24f, 0.44f, 0.68f, 1f), () =>
        {
            isInsideShopNode = false;
            isShowingMapView = false;
            RefreshAll();
        });

        CreateButton(mapViewRoot.transform, "Guardar y Salir al Menú Principal", new Vector2(310f, -450f), new Vector2(380f, 62f), new Color(0.45f, 0.32f, 0.52f, 1f), () =>
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SaveRun();
                GameManager.Instance.LoadSceneSafe(GameManager.MainMenuSceneName, GameManager.CombatSceneName);
            }
        });
    }

    // =========================================================================
    // VISTA 2: EDITOR DE RULETA, TIENDA Y FORJA DE MEJORAS (+)
    // =========================================================================
    private void BuildRouletteAndShopViewUI(Transform parent)
    {
        buildShopViewRoot = new GameObject("BuildShopViewRoot", typeof(RectTransform));
        buildShopViewRoot.transform.SetParent(parent, false);
        RectTransform rootRt = buildShopViewRoot.GetComponent<RectTransform>();
        rootRt.anchorMin = Vector2.zero;
        rootRt.anchorMax = Vector2.one;
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        // Columna Izquierda: Editor de Segmentos de la Ruleta
        GameObject leftPanel = CreatePanel(buildShopViewRoot.transform, "RouletteBuildPanel", new Vector2(-435f, 12f), new Vector2(870f, 750f), new Color(0.16f, 0.14f, 0.22f, 0.96f));
        CreateText(leftPanel.transform, "<b>CONFIGURACIÓN DE LA RULETA DE HABILIDADES</b>\n<size=74%>Haz clic en un segmento para intercambiarlo con tu inventario</size>",
            new Vector2(0f, 326f), new Vector2(820f, 62f), 21f, Color.white);

        segmentCountLabel = CreateText(leftPanel.transform, "Segmentos: 4/10", new Vector2(0f, 262f), new Vector2(360f, 44f), 20f, new Color(0.6f, 0.9f, 1f, 1f));
        removeSegmentBtn = CreateButton(leftPanel.transform, "- Segmento", new Vector2(-260f, 262f), new Vector2(150f, 40f), new Color(0.55f, 0.3f, 0.3f, 1f), () => ChangeSegmentCount(-1));
        addSegmentBtn = CreateButton(leftPanel.transform, "+ Segmento", new Vector2(260f, 262f), new Vector2(150f, 40f), new Color(0.3f, 0.55f, 0.35f, 1f), () => ChangeSegmentCount(1));

        GameObject segContainerObj = new GameObject("SegmentsList", typeof(RectTransform), typeof(VerticalLayoutGroup));
        segContainerObj.transform.SetParent(leftPanel.transform, false);
        RectTransform segRt = segContainerObj.GetComponent<RectTransform>();
        segRt.anchoredPosition = new Vector2(0f, -18f);
        segRt.sizeDelta = new Vector2(815f, 470f);

        VerticalLayoutGroup vlgLeft = segContainerObj.GetComponent<VerticalLayoutGroup>();
        vlgLeft.spacing = 7f;
        vlgLeft.padding = new RectOffset(10, 10, 6, 6);
        vlgLeft.childControlWidth = true;
        vlgLeft.childControlHeight = true;
        vlgLeft.childForceExpandWidth = true;
        vlgLeft.childForceExpandHeight = true;
        segmentsListContainer = segContainerObj.transform;

        inventoryStatusText = CreateText(leftPanel.transform, "Inventario sin equipar: Ninguno", new Vector2(0f, -318f), new Vector2(820f, 68f), 15.5f, new Color(0.85f, 0.9f, 1f, 1f));

        // Columna Derecha: Tienda y Forja de Mejoras (+)
        GameObject rightPanel = CreatePanel(buildShopViewRoot.transform, "ShopPanel", new Vector2(450f, 12f), new Vector2(830f, 750f), new Color(0.16f, 0.14f, 0.22f, 0.96f));
        shopHeaderNoteText = CreateText(rightPanel.transform,
            "<b>TIENDA Y FORJA DEL CASINO</b>\n<size=74%>Mejora habilidades (+), compra dados especiales o adquiere reliquias</size>",
            new Vector2(0f, 326f), new Vector2(780f, 62f), 21f, Color.white);

        GameObject shopContainerObj = new GameObject("ShopList", typeof(RectTransform), typeof(VerticalLayoutGroup));
        shopContainerObj.transform.SetParent(rightPanel.transform, false);
        RectTransform shopRt = shopContainerObj.GetComponent<RectTransform>();
        shopRt.anchoredPosition = new Vector2(0f, -28f);
        shopRt.sizeDelta = new Vector2(775f, 605f);

        VerticalLayoutGroup vlgRight = shopContainerObj.GetComponent<VerticalLayoutGroup>();
        vlgRight.spacing = 8f;
        vlgRight.padding = new RectOffset(8, 8, 4, 4);
        vlgRight.childControlWidth = true;
        vlgRight.childControlHeight = true;
        vlgRight.childForceExpandWidth = true;
        vlgRight.childForceExpandHeight = true;
        shopListContainer = shopContainerObj.transform;

        // Botones Inferiores
        healInnBtn = CreateButton(buildShopViewRoot.transform, "Restaurar +25 HP (15 Oro)", new Vector2(-460f, -450f), new Vector2(330f, 60f), new Color(0.25f, 0.58f, 0.45f, 1f), () =>
        {
            if (!IsShopCurrentlyOpen()) return;
            if (GameManager.Instance != null && GameManager.Instance.gold >= 15 && GameManager.Instance.playerCurrentHealth < GameManager.Instance.playerMaxHealth)
            {
                GameManager.Instance.gold -= 15;
                GameManager.Instance.playerCurrentHealth = Mathf.Min(GameManager.Instance.playerMaxHealth, GameManager.Instance.playerCurrentHealth + 25);
                AudioManager.Instance?.PlayHealSound();
                headerPulseFeedback?.PlayFeedbacks();
                GameManager.Instance.SaveRun();
                RefreshAll();
            }
        });

        finishBuildOrShopBtn = CreateButton(buildShopViewRoot.transform, "<< Volver al Mapa de Salas", new Vector2(55f, -450f), new Vector2(460f, 64f), new Color(0.22f, 0.70f, 0.34f, 1f), () =>
        {
            if (isInsideShopNode && RunMapManager.Instance != null)
            {
                RunMapManager.Instance.CompleteActiveNode();
            }
            isInsideShopNode = false;
            isShowingMapView = true;
            if (GameManager.Instance != null) GameManager.Instance.SaveRun();
            RefreshAll();
        });
        finishBuildOrShopLabel = finishBuildOrShopBtn.GetComponentInChildren<TextMeshProUGUI>();

        CreateButton(buildShopViewRoot.transform, "Guardar y Salir al Menú", new Vector2(560f, -450f), new Vector2(310f, 60f), new Color(0.45f, 0.35f, 0.55f, 1f), () =>
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SaveRun();
                GameManager.Instance.LoadSceneSafe(GameManager.MainMenuSceneName, GameManager.CombatSceneName);
            }
        });
    }

    private bool IsShopCurrentlyOpen()
    {
        // La tienda está abierta cuando entras en un nodo Shop, o en la antesala inicial antes del Piso 1
        bool isInitialLobby = RunMapManager.Instance != null && RunMapManager.Instance.lastCompletedNodeId < 0;
        return isInsideShopNode || isInitialLobby;
    }

    // =========================================================================
    // INTERACCIÓN CON NODOS DEL MAPA
    // =========================================================================
    private void OnMapNodeClicked(RoomNode node)
    {
        if (node == null || RunMapManager.Instance == null || GameManager.Instance == null) return;
        if (!RunMapManager.Instance.IsNodeSelectable(node)) return;

        GameManager gm = GameManager.Instance;
        RunMapManager.Instance.SelectNode(node);

        switch (node.nodeType)
        {
            case RoomNodeType.Combat:
            {
                gm.isCurrentEncounterElite = false;
                SelectEnemyOfCategory(isBoss: false, isElite: false);
                gm.SaveRun();
                gm.LoadSceneSafe(GameManager.CombatSceneName, GameManager.CombatSceneName);
                break;
            }
            case RoomNodeType.Elite:
            {
                gm.isCurrentEncounterElite = true;
                SelectEnemyOfCategory(isBoss: false, isElite: true);
                gm.SaveRun();
                gm.LoadSceneSafe(GameManager.CombatSceneName, GameManager.CombatSceneName);
                break;
            }
            case RoomNodeType.Boss:
            {
                gm.isCurrentEncounterElite = false;
                SelectEnemyOfCategory(isBoss: true, isElite: false);
                gm.SaveRun();
                gm.LoadSceneSafe(GameManager.CombatSceneName, GameManager.CombatSceneName);
                break;
            }
            case RoomNodeType.Shop:
            {
                RefreshShopRelicOffers();
                isInsideShopNode = true;
                isShowingMapView = false;
                gm.SaveRun();
                RefreshAll();
                break;
            }
            case RoomNodeType.CasinoEvent:
            {
                gm.SaveRun();
                OpenCasinoEventForActiveNode();
                break;
            }
        }
    }

    private void SelectEnemyOfCategory(bool isBoss, bool isElite)
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;
        gm.SelectEnemyForNode(isBoss, isElite);
    }

    private void OpenCasinoEventForActiveNode()
    {
        if (RunMapManager.Instance == null || eventPanelUI == null || buildCanvas == null) return;

        CasinoEventSO chosenEvent = RunMapManager.Instance.PickRandomCasinoEvent();
        if (chosenEvent == null)
        {
            RunMapManager.Instance.CompleteActiveNode();
            RefreshAll();
            return;
        }

        eventPanelUI.ShowEvent(buildCanvas, chosenEvent, () =>
        {
            if (RunMapManager.Instance != null)
            {
                RunMapManager.Instance.CompleteActiveNode();
            }
            if (GameManager.Instance != null)
            {
                GameManager.Instance.SaveRun();
            }
            RefreshAll();
        });
    }

    // =========================================================================
    // ACCIONES DE RULETA, TIENDA Y FORJA (+)
    // =========================================================================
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
        if (!IsShopCurrentlyOpen() || GameManager.Instance == null) return;
        var shop = GameManager.Instance.consumableDiceCatalog;
        if (index < 0 || index >= shop.Count) return;

        ConsumableDiceEntry item = shop[index];
        if (GameManager.Instance.gold < item.Price) return;

        GameManager.Instance.gold -= item.Price;
        item.count++;
        AudioManager.Instance?.PlayShopBuySound();
        headerPulseFeedback?.PlayFeedbacks();
        GameManager.Instance.SaveRun();
        RefreshAll();
    }

    private void OpenAbilityPickerModal(bool isUpgradeMode, int goldCost)
    {
        if (abilityPickerModal != null)
        {
            Destroy(abilityPickerModal);
            abilityPickerModal = null;
        }

        GameManager gm = GameManager.Instance;
        if (gm == null || buildCanvas == null) return;

        List<AbilitySO> candidates = isUpgradeMode
            ? gm.GetUpgradeableAbilities()
            : new List<AbilitySO>(gm.ownedAbilities);

        if (candidates.Count == 0) return;

        abilityPickerModal = new GameObject("AbilityForgePickerModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        abilityPickerModal.transform.SetParent(buildCanvas.transform, false);
        abilityPickerModal.transform.SetAsLastSibling();

        RectTransform overlayRt = abilityPickerModal.GetComponent<RectTransform>();
        overlayRt.anchorMin = Vector2.zero;
        overlayRt.anchorMax = Vector2.one;
        overlayRt.offsetMin = Vector2.zero;
        overlayRt.offsetMax = Vector2.zero;
        abilityPickerModal.GetComponent<Image>().color = new Color(0.03f, 0.02f, 0.07f, 0.90f);

        GameObject box = CreatePanel(abilityPickerModal.transform, "PickerBox", Vector2.zero, new Vector2(980f, 680f), new Color(0.14f, 0.12f, 0.22f, 0.99f));

        string header = isUpgradeMode
            ? $"<color=#55FF66><b>⚒ FORJA DEL CASINO — MEJORAR HABILIDAD A '+' ({goldCost} Oro)</b></color>\n<size=72%>Selecciona qué habilidad quieres potenciar permanentemente en esta run</size>"
            : $"<color=#FF9966><b>🔥 PURIFICADOR — ELIMINAR HABILIDAD ({goldCost} Oro)</b></color>\n<size=72%>Selecciona qué habilidad quieres retirar de tu colección</size>";

        CreateText(box.transform, header, new Vector2(0f, 278f), new Vector2(900f, 74f), 25f, Color.white);

        GameObject listObj = new GameObject("CandidatesList", typeof(RectTransform), typeof(VerticalLayoutGroup));
        listObj.transform.SetParent(box.transform, false);
        RectTransform listRt = listObj.GetComponent<RectTransform>();
        listRt.anchoredPosition = new Vector2(0f, -15f);
        listRt.sizeDelta = new Vector2(880f, 470f);

        VerticalLayoutGroup vlg = listObj.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 8f;
        vlg.childAlignment = TextAnchor.UpperCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;

        foreach (AbilitySO candidate in candidates)
        {
            if (candidate == null) continue;
            AbilitySO target = candidate;
            string dispName = target.GetDisplayName(richText: true);
            string previewLine = isUpgradeMode
                ? $"Actual: {target.GetRequirementSummary()} | {target.GetEffectSummary()}  <color=#55FF66>→ Mejorar a {target.GetBaseAbilityName()}+</color>"
                : $"{target.GetRequirementSummary()} | {target.GetEffectSummary()}";

            Button itemBtn = CreateButton(listObj.transform,
                $"<b>{dispName}</b>  —  <size=80%>{previewLine}</size>",
                Vector2.zero, new Vector2(860f, 54f),
                isUpgradeMode ? new Color(0.18f, 0.34f, 0.24f, 1f) : new Color(0.36f, 0.20f, 0.22f, 1f),
                () =>
                {
                    if (gm.gold < goldCost) return;
                    bool ok = isUpgradeMode
                        ? gm.UpgradeAbility(target)
                        : gm.RemoveAbilityFromInventory(target);

                    if (ok)
                    {
                        gm.gold -= goldCost;
                        AudioManager.Instance?.PlayShopBuySound();
                        gm.SaveRun();
                    }
                    Destroy(abilityPickerModal);
                    abilityPickerModal = null;
                    RefreshAll();
                });

            if (itemBtn.TryGetComponent(out LayoutElement le))
            {
                le.preferredHeight = 52f;
            }
            else
            {
                itemBtn.gameObject.AddComponent<LayoutElement>().preferredHeight = 52f;
            }
        }

        CreateButton(box.transform, "Cancelar", new Vector2(0f, -285f), new Vector2(260f, 48f), new Color(0.38f, 0.32f, 0.46f, 1f), () =>
        {
            Destroy(abilityPickerModal);
            abilityPickerModal = null;
        });
    }

    // =========================================================================
    // REFRESCO DE INTERFAZ
    // =========================================================================
    private void RefreshAll()
    {
        if (GameManager.Instance == null) return;
        GameManager gm = GameManager.Instance;

        int activeDungeonFloor = Mathf.Clamp(gm.currentFloor, 1, GameManager.TotalDungeonFloors);
        int currentStageDisplay = 1;
        if (RunMapManager.Instance != null && RunMapManager.Instance.lastCompletedNodeId >= 0)
        {
            RoomNode lastNode = RunMapManager.Instance.GetNode(RunMapManager.Instance.lastCompletedNodeId);
            if (lastNode != null) currentStageDisplay = Mathf.Min(RunMapManager.StagesPerFloor, lastNode.floorIndex + 2);
        }

        if (headerStatsText != null)
        {
            string floorSubtitle = RunMapManager.GetFloorSubtitle(activeDungeonFloor);
            string modeLabel = isShowingMapView
                ? $"PISO {activeDungeonFloor}/{GameManager.TotalDungeonFloors}: {floorSubtitle.ToUpperInvariant()} — SALA {currentStageDisplay}/{RunMapManager.StagesPerFloor}"
                : (isInsideShopNode ? $"TIENDA Y FORJA (PISO {activeDungeonFloor}/{GameManager.TotalDungeonFloors})" : $"EDITOR DE RULETA E INVENTARIO (PISO {activeDungeonFloor}/{GameManager.TotalDungeonFloors})");

            headerStatsText.text =
                $"<b>{modeLabel}</b>\n" +
                $"<size=74%><color=#66FF66>HP Kael: {gm.playerCurrentHealth}/{gm.playerMaxHealth}</color>   |   " +
                $"<color=#FFD700>Oro: {gm.gold}</color>   |   " +
                $"<color=#88EEFF>Ruleta: {gm.rouletteSegmentCount} seg. ({gm.ownedAbilities.Count} cartas)</color></size>";
        }

        if (mapViewRoot != null) mapViewRoot.SetActive(isShowingMapView);
        if (buildShopViewRoot != null) buildShopViewRoot.SetActive(!isShowingMapView);

        if (isShowingMapView)
        {
            RefreshMapNodesUI();
        }
        else
        {
            RefreshBuildAndShopUI();
        }

        RefreshRewardModal();
    }

    private void RefreshMapNodesUI()
    {
        if (mapNodesArea == null || RunMapManager.Instance == null) return;

        foreach (Transform child in mapNodesArea)
        {
            Destroy(child.gameObject);
        }

        RunMapManager map = RunMapManager.Instance;
        Dictionary<int, Vector2> nodePositions = new Dictionary<int, Vector2>();

        // Distribución horizontal de los 6 pisos (-670 a +670) y 3 carriles verticales (+175, 0, -175)
        float startX = -670f;
        float stepX = 1340f / Mathf.Max(1, RunMapManager.TotalFloors - 1);

        int activeFloor = GameManager.Instance != null ? Mathf.Clamp(GameManager.Instance.currentFloor, 1, GameManager.TotalDungeonFloors) : 1;

        for (int f = 0; f < RunMapManager.StagesPerFloor; f++)
        {
            float fx = startX + (f * stepX);
            string stageTitle = f == RunMapManager.StagesPerFloor - 1
                ? (activeFloor >= GameManager.TotalDungeonFloors ? "JEFE FINAL" : $"JEFE PISO {activeFloor}")
                : $"SALA {f + 1}";
            CreateText(mapNodesArea, $"<color=#A8A2C0><b>{stageTitle}</b></color>", new Vector2(fx, 260f), new Vector2(180f, 32f), 16f, Color.white);
        }

        foreach (RoomNode node in map.nodes)
        {
            if (node == null) continue;
            float x = startX + (node.floorIndex * stepX);
            float y = (1 - node.laneIndex) * 165f - 10f;
            nodePositions[node.nodeId] = new Vector2(x, y);
        }

        // 1. Dibujar líneas conectoras entre pisos primero (quedan detrás de los botones)
        foreach (RoomNode src in map.nodes)
        {
            if (src == null || !nodePositions.TryGetValue(src.nodeId, out Vector2 p1)) continue;
            bool isFromLastCompleted = src.nodeId == map.lastCompletedNodeId;

            foreach (int dstId in src.nextNodeIds)
            {
                if (!nodePositions.TryGetValue(dstId, out Vector2 p2)) continue;
                RoomNode dst = map.GetNode(dstId);
                bool activePath = isFromLastCompleted && dst != null && !dst.isCompleted;
                bool completedPath = src.isCompleted && dst != null && dst.isCompleted;

                Color lineCol = activePath
                    ? new Color(1f, 0.86f, 0.28f, 0.92f)
                    : (completedPath ? new Color(0.35f, 0.85f, 0.45f, 0.70f) : new Color(0.45f, 0.42f, 0.58f, 0.38f));
                CreateMapConnectionLine(mapNodesArea, p1, p2, activePath ? 5f : 3f, lineCol);
            }
        }

        // 2. Dibujar tarjetas/botones de cada Nodo
        foreach (RoomNode node in map.nodes)
        {
            if (node == null || !nodePositions.TryGetValue(node.nodeId, out Vector2 pos)) continue;

            RoomNode captured = node;
            bool selectable = map.IsNodeSelectable(captured);
            bool completed = captured.isCompleted;

            GetNodeVisualStyle(captured.nodeType, out string iconTag, out string typeTitle, out Color baseColor);

            Color finalColor = completed
                ? new Color(0.16f, 0.34f, 0.20f, 0.85f)
                : (selectable ? baseColor : new Color(baseColor.r * 0.48f, baseColor.g * 0.48f, baseColor.b * 0.48f, 0.70f));

            string statusLine = completed
                ? "<color=#66FF88><size=75%>✓ Completado</size></color>"
                : (selectable ? "<color=#FFE066><size=75%>▶ Entrar</size></color>" : "<color=#9999AA><size=70%>Bloqueado</size></color>");

            Vector2 size = captured.nodeType == RoomNodeType.Boss ? new Vector2(198f, 112f) : new Vector2(174f, 96f);

            Button btn = CreateButton(mapNodesArea,
                $"<size=118%><b>{iconTag}</b></size>\n<b>{typeTitle}</b>\n{statusLine}",
                pos, size, finalColor,
                () => OnMapNodeClicked(captured));

            btn.interactable = selectable;

            Outline nodeOutline = btn.gameObject.AddComponent<Outline>();
            if (selectable)
            {
                nodeOutline.effectColor = new Color(1f, 0.90f, 0.32f, 1f);
                nodeOutline.effectDistance = new Vector2(3f, -3f);
            }
            else if (completed)
            {
                nodeOutline.effectColor = new Color(0.35f, 0.90f, 0.48f, 0.75f);
                nodeOutline.effectDistance = new Vector2(1.5f, -1.5f);
            }
            else
            {
                nodeOutline.effectColor = new Color(0f, 0f, 0f, 0.5f);
            }
        }
    }

    private void GetNodeVisualStyle(RoomNodeType type, out string iconTag, out string title, out Color color)
    {
        switch (type)
        {
            case RoomNodeType.Combat:
                iconTag = "⚔";
                title = "Combate";
                color = new Color(0.28f, 0.34f, 0.52f, 1f);
                break;
            case RoomNodeType.Elite:
                iconTag = "💀";
                title = "Élite";
                color = new Color(0.56f, 0.28f, 0.16f, 1f);
                break;
            case RoomNodeType.Shop:
                iconTag = "💰";
                title = "Tienda";
                color = new Color(0.18f, 0.48f, 0.34f, 1f);
                break;
            case RoomNodeType.CasinoEvent:
                iconTag = "🎲 ?";
                title = "Evento Casino";
                color = new Color(0.44f, 0.24f, 0.58f, 1f);
                break;
            case RoomNodeType.Boss:
            {
                int floorNum = GameManager.Instance != null ? GameManager.Instance.currentFloor : 1;
                iconTag = "👑";
                title = floorNum >= GameManager.TotalDungeonFloors ? "REY GOBLIN" : $"JEFE PISO {floorNum}";
                color = new Color(0.64f, 0.16f, 0.20f, 1f);
                break;
            }
            default:
                iconTag = "•";
                title = "Sala";
                color = new Color(0.3f, 0.3f, 0.35f, 1f);
                break;
        }
    }

    private void CreateMapConnectionLine(Transform parent, Vector2 p1, Vector2 p2, float thickness, Color color)
    {
        GameObject lineObj = new GameObject("MapPathLine", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        lineObj.transform.SetParent(parent, false);

        Vector2 dir = p2 - p1;
        float dist = dir.magnitude;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        RectTransform rt = lineObj.GetComponent<RectTransform>();
        rt.anchoredPosition = (p1 + p2) * 0.5f;
        rt.sizeDelta = new Vector2(dist, thickness);
        rt.localRotation = Quaternion.Euler(0f, 0f, angle);

        Image img = lineObj.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
    }

    private void RefreshBuildAndShopUI()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        bool shopOpen = IsShopCurrentlyOpen();

        if (finishBuildOrShopLabel != null)
        {
            finishBuildOrShopLabel.text = isInsideShopNode
                ? "<b>Finalizar Tienda y Volver al Mapa >></b>"
                : "<b><< Volver al Mapa de Salas</b>";
        }

        if (healInnBtn != null)
        {
            healInnBtn.interactable = shopOpen && gm.gold >= 15 && gm.playerCurrentHealth < gm.playerMaxHealth;
        }

        if (shopHeaderNoteText != null)
        {
            shopHeaderNoteText.text = shopOpen
                ? "<b>TIENDA Y FORJA DEL CASINO (ABIERTA)</b>\n<size=72%>Mejora habilidades (+), compra dados consumibles o reliquias</size>"
                : "<b>TIENDA DEL CASINO (SOLO CONSULTA)</b>\n<size=72%><color=#FFCC77>Visita un nodo 💰 Tienda en el Mapa para comprar o forjar mejoras</color></size>";
        }

        if (segmentCountLabel != null)
        {
            segmentCountLabel.text = $"Segmentos: <b>{gm.rouletteSegmentCount}/10</b>  <size=75%>(Inventario: {gm.ownedAbilities.Count})</size>";
        }

        if (removeSegmentBtn != null) removeSegmentBtn.interactable = gm.rouletteSegmentCount > 4;
        if (addSegmentBtn != null) addSegmentBtn.interactable = gm.rouletteSegmentCount < 10 && gm.rouletteSegmentCount < gm.ownedAbilities.Count;

        List<int> unequippedIndices = gm.GetUnequippedInventoryIndices();
        bool hasUnequipped = unequippedIndices.Count > 0;
        if (inventoryStatusText != null)
        {
            if (hasUnequipped)
            {
                List<string> names = new List<string>();
                foreach (int idx in unequippedIndices)
                {
                    if (gm.ownedAbilities[idx] != null) names.Add(gm.ownedAbilities[idx].GetDisplayName(richText: true));
                }
                inventoryStatusText.text = $"<b>Inventario sin equipar ({names.Count}):</b> <color=#88EEFF>{string.Join(", ", names)}</color>\n<size=84%>Haz clic en un segmento de arriba para intercambiarlo.</size>";
            }
            else
            {
                inventoryStatusText.text = "<color=#B8B8C8>Inventario sin equipar: Ninguna habilidad extra (todas equipadas en la ruleta).</color>";
            }
        }

        // Lista de segmentos de la ruleta
        foreach (Transform child in segmentsListContainer) Destroy(child.gameObject);
        for (int i = 0; i < gm.equippedRouletteAbilities.Count; i++)
        {
            int segIndex = i;
            AbilitySO ab = gm.equippedRouletteAbilities[i];
            string abName = ab != null ? ab.GetDisplayName(richText: true) : "Vacío";
            string abDesc = ab != null ? $"{ab.GetRequirementSummary()} — {ab.GetEffectSummary()}" : "";
            string swapTag = hasUnequipped ? "  [Cambiar]" : "";
            Sprite abIcon = ab != null ? AbilityIconFactory.ResolveDisplayIcon(ab) : null;

            Button segBtn = CreateButton(segmentsListContainer,
                $"Seg. #{i + 1}: <color=#FFE066>{abName}</color>  <size=76%>({abDesc})</size>{swapTag}",
                Vector2.zero, new Vector2(780f, 48f), new Color(0.24f, 0.22f, 0.34f, 1f),
                () => CycleSegmentAbility(segIndex));
            segBtn.interactable = hasUnequipped;

            if (abIcon != null && segBtn != null)
            {
                GameObject iconObj = new GameObject("AbilityIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
                iconObj.transform.SetParent(segBtn.transform, false);
                iconObj.GetComponent<LayoutElement>().ignoreLayout = true;

                RectTransform iconRt = iconObj.GetComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(0f, 0.5f);
                iconRt.anchorMax = new Vector2(0f, 0.5f);
                iconRt.pivot = new Vector2(0.5f, 0.5f);
                iconRt.anchoredPosition = new Vector2(26f, 0f);
                iconRt.sizeDelta = new Vector2(36f, 36f);

                Image img = iconObj.GetComponent<Image>();
                img.sprite = abIcon;
                img.preserveAspect = true;
                img.raycastTarget = false;
            }
        }

        // Lista de Tienda y Forja
        foreach (Transform child in shopListContainer) Destroy(child.gameObject);

        // 1. Servicios de Forja y Purificación de Habilidades (Prompt 3)
        const int upgradeCost = 25;
        bool canUpgradeAny = shopOpen && gm.gold >= upgradeCost && gm.GetUpgradeableAbilities().Count > 0;
        Button upgBtn = CreateButton(shopListContainer,
            $"<color=#55FF66><b>⚒ Forjar Mejora '+' en Habilidad</b></color> — <color=#FFD700>{upgradeCost} Oro</color>\n<size=73%>Potencia daño/escudo y reduce requisitos de 1 habilidad que elijas</size>",
            Vector2.zero, new Vector2(745f, 62f),
            canUpgradeAny ? new Color(0.18f, 0.42f, 0.26f, 1f) : new Color(0.24f, 0.22f, 0.26f, 0.65f),
            () => OpenAbilityPickerModal(isUpgradeMode: true, goldCost: upgradeCost));
        upgBtn.interactable = canUpgradeAny;

        const int removeCost = 20;
        bool canRemoveAny = shopOpen && gm.gold >= removeCost && gm.ownedAbilities.Count > 4;
        Button remBtn = CreateButton(shopListContainer,
            $"<color=#FFAA66><b>🔥 Eliminar 1 Habilidad de tu Colección</b></color> — <color=#FFD700>{removeCost} Oro</color>\n<size=73%>Afina tu ruleta retirando habilidades básicas (mínimo 4 cartas)</size>",
            Vector2.zero, new Vector2(745f, 58f),
            canRemoveAny ? new Color(0.42f, 0.22f, 0.22f, 1f) : new Color(0.24f, 0.22f, 0.26f, 0.65f),
            () => OpenAbilityPickerModal(isUpgradeMode: false, goldCost: removeCost));
        remBtn.interactable = canRemoveAny;

        // 2. Dados Consumibles
        for (int i = 0; i < gm.consumableDiceCatalog.Count; i++)
        {
            int itemIndex = i;
            ConsumableDiceEntry entry = gm.consumableDiceCatalog[i];
            bool canAfford = shopOpen && gm.gold >= entry.Price;
            string statsSummary = entry.diceData != null
                ? $"{entry.diceData.GetDiceRollSummary()} | {entry.diceData.GetActionSummary()}"
                : entry.Description;

            Button b = CreateButton(shopListContainer,
                $"<color=#88EEFF>{entry.DisplayName}</color> (x{entry.count}) — <color=#FFD700>{entry.Price} Oro</color>\n<size=72%>{statsSummary}</size>",
                Vector2.zero, new Vector2(745f, 64f),
                canAfford ? new Color(0.22f, 0.36f, 0.48f, 1f) : new Color(0.25f, 0.22f, 0.25f, 0.65f),
                () => BuyConsumable(itemIndex));
            b.interactable = canAfford;

            AttachLeftShopIcon(b, entry.Icon, 46f, canAfford);
        }

        // 3. Reliquias en oferta
        if (RelicManager.Instance != null && shopRelicOffers.Count > 0)
        {
            foreach (RelicSO relic in shopRelicOffers)
            {
                if (relic == null || RelicManager.Instance.HasRelic(relic)) continue;
                bool canAffordRelic = shopOpen && gm.gold >= relic.shopPrice;
                string rColor = relic.GetRarityColorHex();

                Button rb = CreateButton(shopListContainer,
                    $"<color={rColor}>[Reliquia] {relic.relicName}</color> ({relic.rarity}) — <color=#FFD700>{relic.shopPrice} Oro</color>\n<size=71%><color=#D8D8D8>{relic.description}</color></size>",
                    Vector2.zero, new Vector2(745f, 66f),
                    canAffordRelic ? new Color(0.32f, 0.24f, 0.42f, 1f) : new Color(0.25f, 0.22f, 0.25f, 0.65f),
                    () =>
                    {
                        if (!IsShopCurrentlyOpen()) return;
                        if (RelicManager.Instance.TryBuyRelic(relic))
                        {
                            RefreshAll();
                        }
                    });
                rb.interactable = canAffordRelic;

                AttachLeftShopIcon(rb, relic.icon, 44f, canAffordRelic);
            }
        }
    }

    private void AttachLeftShopIcon(Button btn, Sprite iconSprite, float iconSize, bool interactableVisual)
    {
        if (btn == null) return;

        TextMeshProUGUI btnText = btn.GetComponentInChildren<TextMeshProUGUI>();
        if (btnText != null)
        {
            RectTransform txtRt = btnText.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(72f, 3f);
            txtRt.offsetMax = new Vector2(-12f, -3f);
            btnText.alignment = TextAlignmentOptions.MidlineLeft;
        }

        GameObject iconObj = new GameObject("ShopIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(LayoutElement));
        iconObj.transform.SetParent(btn.transform, false);
        iconObj.GetComponent<LayoutElement>().ignoreLayout = true;

        RectTransform iconRt = iconObj.GetComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0f, 0.5f);
        iconRt.anchorMax = new Vector2(0f, 0.5f);
        iconRt.pivot = new Vector2(0.5f, 0.5f);
        iconRt.anchoredPosition = new Vector2(36f, 0f);
        iconRt.sizeDelta = new Vector2(iconSize, iconSize);

        Image img = iconObj.GetComponent<Image>();
        img.sprite = iconSprite;
        img.preserveAspect = true;
        img.raycastTarget = false;
        img.color = iconSprite != null
            ? (interactableVisual ? Color.white : new Color(0.65f, 0.65f, 0.65f, 0.7f))
            : new Color(1f, 1f, 1f, 0.12f);
    }

    // =========================================================================
    // MODAL DE RECOMPENSA POST-COMBATE (AÑADIR CARTA O MEJORAR EXISTENTE '+')
    // =========================================================================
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
        rewardOverlayPanel.GetComponent<Image>().color = new Color(0.04f, 0.03f, 0.08f, 0.90f);

        GameObject modalBox = CreatePanel(rewardOverlayPanel.transform, "RewardModalBox", Vector2.zero, new Vector2(1380f, 650f), new Color(0.14f, 0.12f, 0.22f, 0.98f));

        CreateText(modalBox.transform,
            "<b>¡RECOMPENSA DE COMBATE!</b>\n<size=70%>Elige 1 de las 3 habilidades para tu colección, o mejora (+) una de tus habilidades actuales</size>",
            new Vector2(0f, 260f), new Vector2(1280f, 86f), 29f, new Color(1f, 0.86f, 0.3f, 1f));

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

            Sprite icon = AbilityIconFactory.ResolveDisplayIcon(choice);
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
                $"<color=#FFE066><b>{choice.GetDisplayName(richText: true)}</b></color>\n<size=78%><color=#88EEFF>{choice.GetRequirementSummary()}</color></size>\n<size=78%><color=#99FF99>{choice.GetEffectSummary()}</color></size>\n\n<size=74%>{choice.description}</size>",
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

        bool hasUpgradeable = gm.GetUpgradeableAbilities().Count > 0;
        Button upgradeRewardBtn = CreateButton(modalBox.transform,
            "⚒ Mejorar 1 Habilidad Actual a '+' (en vez de carta nueva)",
            new Vector2(-190f, -262f), new Vector2(490f, 48f),
            hasUpgradeable ? new Color(0.20f, 0.56f, 0.32f, 1f) : new Color(0.26f, 0.26f, 0.30f, 0.6f),
            () =>
            {
                gm.UpgradeRandomAbility();
                gm.ClaimAbilityReward(null, expandSegmentIfPossible: false);
                AudioManager.Instance?.PlayVictorySound();
                RefreshAll();
            });
        upgradeRewardBtn.interactable = hasUpgradeable;

        CreateButton(modalBox.transform, "Omitir Recompensa", new Vector2(260f, -262f), new Vector2(280f, 48f), new Color(0.45f, 0.25f, 0.28f, 1f), () =>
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

        CreateText(btnObj.transform, label, Vector2.zero, size, 16.5f, Color.white);
        return btn;
    }
}
