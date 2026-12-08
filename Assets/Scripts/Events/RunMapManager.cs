using System;
using System.Collections.Generic;
using UnityEngine;

public enum RoomNodeType
{
    Combat,
    Elite,
    Shop,
    CasinoEvent,
    Boss
}

[Serializable]
public class RoomNode
{
    public int nodeId;
    public int floorIndex; // 0 .. 5 (5 = Jefe Final)
    public int laneIndex;  // 0 .. 2
    public RoomNodeType nodeType;
    public List<int> nextNodeIds = new List<int>();
    public bool isCompleted = false;
}

[Serializable]
public class RunMapSaveState
{
    public List<RoomNode> nodes = new List<RoomNode>();
    public int activeNodeId = -1;
    public int lastCompletedNodeId = -1;
    public bool activeNodePendingCompletion = false;
    public List<string> visitedEventIds = new List<string>();
}

public class RunMapManager : MonoBehaviour
{
    public static RunMapManager Instance { get; private set; }

    public const int TotalFloors = 6; // Pisos 0..4 + Piso 5 (Rey Goblin Brujo)

    [Header("Estado del Mapa de la Run")]
    public List<RoomNode> nodes = new List<RoomNode>();
    public int activeNodeId = -1;
    public int lastCompletedNodeId = -1;
    public bool activeNodePendingCompletion = false;

    [Header("Catálogo de Eventos de Casino")]
    public List<CasinoEventSO> allEventsCatalog = new List<CasinoEventSO>();
    public List<string> visitedEventIds = new List<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoCreateRunMapManager()
    {
        if (Instance == null)
        {
            GameObject go = new GameObject("RunMapManager");
            Instance = go.AddComponent<RunMapManager>();
            DontDestroyOnLoad(go);
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        InitializeEventsCatalogIfNeeded();
        BindWithGameManager();
        if (nodes.Count == 0)
        {
            GenerateNewMap();
        }
    }

    private void Start()
    {
        BindWithGameManager();
    }

    private void BindWithGameManager()
    {
        if (GameManager.Instance == null) return;
        GameManager.Instance.SerializeMapStateCallback = SerializeMapState;
        GameManager.Instance.DeserializeMapStateCallback = DeserializeMapState;
        GameManager.Instance.OnNewRunStartedCallback = GenerateNewMap;
        GameManager.Instance.OnCombatNodeCompletedCallback = CompleteActiveNode;
    }

    public void InitializeEventsCatalogIfNeeded()
    {
        if (allEventsCatalog.Count > 0) return;

#if UNITY_EDITOR
        string[] guids = UnityEditor.AssetDatabase.FindAssets("t:CasinoEventSO", new[] { "Assets/Scripts/Events" });
        foreach (string guid in guids)
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
            CasinoEventSO ev = UnityEditor.AssetDatabase.LoadAssetAtPath<CasinoEventSO>(path);
            if (ev != null && !allEventsCatalog.Contains(ev))
            {
                allEventsCatalog.Add(ev);
            }
        }
#endif

        CasinoEventSO[] resEvents = Resources.LoadAll<CasinoEventSO>("Events");
        if (resEvents != null)
        {
            foreach (CasinoEventSO ev in resEvents)
            {
                if (ev != null && !allEventsCatalog.Exists(x => x.GetId() == ev.GetId()))
                {
                    allEventsCatalog.Add(ev);
                }
            }
        }

        EnsureBuiltInEventsExist();
    }

    private void EnsureBuiltInEventsExist()
    {
        if (!allEventsCatalog.Exists(e => e != null && e.GetId() == "event_wheel_of_souls"))
        {
            CasinoEventSO ev1 = ScriptableObject.CreateInstance<CasinoEventSO>();
            ev1.name = "Event_WheelOfSouls";
            ev1.eventId = "event_wheel_of_souls";
            ev1.eventTitle = "El Altar del Dado Carmesí";
            ev1.narrativeDescription =
                "En un rincón oscuro del casino encuentras un pedestal de terciopelo con un dado manchado de sangre.\n" +
                "Una inscripción goblin promete una reliquia prohibida a quien saque 4 o más... pero drenará tu vitalidad si fallas.";
            ev1.choices = new List<EventChoice>
            {
                new EventChoice
                {
                    choiceLabel = "Tirar 1d6 (4+: Ganas 1 Reliquia aleatoria | 1-3: Pierdes 10 HP)",
                    isDiceGamble = true,
                    minRollForSuccess = 4,
                    successOutcome = CasinoEventOutcomeType.GrantRandomRelic,
                    successAmount = 1,
                    successResultText = "¡El dado brilla con fuego verde! El compartimento secreto del altar revela un tesoro del casino.",
                    failOutcome = CasinoEventOutcomeType.LoseHP,
                    failAmount = 10,
                    failResultText = "El dado muestra un número bajo y espinas arcanas brotan del pedestal hiriendo a Kael."
                },
                new EventChoice
                {
                    choiceLabel = "Recoger las monedas sueltas del borde (+15 Oro) y marcharse",
                    isDiceGamble = false,
                    successOutcome = CasinoEventOutcomeType.GainGold,
                    successAmount = 15,
                    successResultText = "Decides no tentar al altar y guardas un puñado de fichas de oro olvidadas."
                }
            };
            allEventsCatalog.Add(ev1);
        }

        if (!allEventsCatalog.Exists(e => e != null && e.GetId() == "event_goblin_blacksmith"))
        {
            CasinoEventSO ev2 = ScriptableObject.CreateInstance<CasinoEventSO>();
            ev2.name = "Event_GoblinBlacksmith";
            ev2.eventId = "event_goblin_blacksmith";
            ev2.eventTitle = "El Forjador de Ruletas";
            ev2.narrativeDescription =
                "Un viejo artesano goblin ofrece templar una de las piezas de tu ruleta mágica.\n" +
                "«Págame 20 monedas por un trabajo limpio... o juégatelo conmigo a un 1d6», dice riendo.";
            ev2.choices = new List<EventChoice>
            {
                new EventChoice
                {
                    choiceLabel = "Pagar 20 Oro: Mejorar 1 habilidad al azar a versión '+'",
                    goldCost = 20,
                    requiresUpgradeableAbility = true,
                    isDiceGamble = false,
                    successOutcome = CasinoEventOutcomeType.UpgradeRandomAbility,
                    successResultText = "El artesano pule las runas de tu habilidad con maestría impecable."
                },
                new EventChoice
                {
                    choiceLabel = "Apostar gratis 1d6 (4+: Mejora 1 habilidad a '+' | 1-3: Pierdes 10 HP)",
                    requiresUpgradeableAbility = true,
                    isDiceGamble = true,
                    minRollForSuccess = 4,
                    successOutcome = CasinoEventOutcomeType.UpgradeRandomAbility,
                    successResultText = "¡Ganaste la apuesta! El goblin refunfuña pero mejora tu habilidad sin cobrarte.",
                    failOutcome = CasinoEventOutcomeType.LoseHP,
                    failAmount = 10,
                    failResultText = "Chispas malditas saltan del yunque al perder la tirada, quemando a Kael."
                },
                new EventChoice
                {
                    choiceLabel = "Seguir adelante sin tocar la ruleta",
                    isDiceGamble = false,
                    successOutcome = CasinoEventOutcomeType.None,
                    successResultText = "Te despides del herrero y continúas avanzando por la mazmorra."
                }
            };
            allEventsCatalog.Add(ev2);
        }

        if (!allEventsCatalog.Exists(e => e != null && e.GetId() == "event_card_incinerator"))
        {
            CasinoEventSO ev3 = ScriptableObject.CreateInstance<CasinoEventSO>();
            ev3.name = "Event_CardIncinerator";
            ev3.eventId = "event_card_incinerator";
            ev3.eventTitle = "El Purificador de Azar";
            ev3.narrativeDescription =
                "Un autómata tragaperras emite llamas violetas capaces de fundir habilidades sobrantes de tu colección para hacer tu ruleta más consistente.";
            ev3.choices = new List<EventChoice>
            {
                new EventChoice
                {
                    choiceLabel = "Insertar 15 Oro: Eliminar 1 habilidad básica de tu inventario",
                    goldCost = 15,
                    requiresRemovableAbility = true,
                    isDiceGamble = false,
                    successOutcome = CasinoEventOutcomeType.RemoveAbilityFromDeck,
                    successResultText = "El autómata incinera la pieza sobrante, afinando las probabilidades de tu ruleta."
                },
                new EventChoice
                {
                    choiceLabel = "Extraer energía vital (+28 Oro a cambio de 8 HP)",
                    isDiceGamble = false,
                    successOutcome = CasinoEventOutcomeType.GainGoldAndLoseHP,
                    successAmount = 28,
                    successSecondaryAmount = 8,
                    successResultText = "La máquina escupe una lluvia de fichas doradas tras absorber un poco de tu energía."
                },
                new EventChoice
                {
                    choiceLabel = "Descansar junto al calor arcano (+14 HP)",
                    isDiceGamble = false,
                    successOutcome = CasinoEventOutcomeType.HealHP,
                    successAmount = 14,
                    successResultText = "Aprovechas la calma de la sala para vendar tus heridas."
                }
            };
            allEventsCatalog.Add(ev3);
        }

        if (!allEventsCatalog.Exists(e => e != null && e.GetId() == "event_high_roller_table"))
        {
            CasinoEventSO ev4 = ScriptableObject.CreateInstance<CasinoEventSO>();
            ev4.name = "Event_HighRollerTable";
            ev4.eventId = "event_high_roller_table";
            ev4.eventTitle = "Mesa VIP de los Tahúres";
            ev4.narrativeDescription =
                "Tres fantasmas de antiguos jugadores apuestan dados de platino sobre una mesa flotante.\n" +
                "Sobre el tapete brilla un codiciado Dado de Hierro Maestro (1d20).";
            ev4.choices = new List<EventChoice>
            {
                new EventChoice
                {
                    choiceLabel = "Tirar 1d6 por el Dado Maestro (4+: Ganas Dado Hierro Maestro d20 | 1-3: -12 Oro)",
                    isDiceGamble = true,
                    minRollForSuccess = 4,
                    successOutcome = CasinoEventOutcomeType.GrantMasterIronDice,
                    successResultText = "¡Tirada magistral! Los espectros aplauden mientras recoges el Dado de Hierro Maestro (1d20).",
                    failOutcome = CasinoEventOutcomeType.LoseGold,
                    failAmount = 12,
                    failResultText = "Los espectros se ríen y se cobran fichas de tu bolsa."
                },
                new EventChoice
                {
                    choiceLabel = "Tirar 1d6 por el Bote de Oro (3+: +35 Oro | 1-2: -10 HP)",
                    isDiceGamble = true,
                    minRollForSuccess = 3,
                    successOutcome = CasinoEventOutcomeType.GainGold,
                    successAmount = 35,
                    successResultText = "¡Te llevas el bote acumulado de la mesa!",
                    failOutcome = CasinoEventOutcomeType.LoseHP,
                    failAmount = 10,
                    failResultText = "Un escalofrío espectral atraviesa a Kael al fallar la tirada."
                },
                new EventChoice
                {
                    choiceLabel = "Abandonar la sala VIP sin apostar",
                    isDiceGamble = false,
                    successOutcome = CasinoEventOutcomeType.None,
                    successResultText = "Sales con prudencia antes de que los espectros cierren las puertas."
                }
            };
            allEventsCatalog.Add(ev4);
        }
    }

    public void GenerateNewMap()
    {
        nodes.Clear();
        visitedEventIds.Clear();
        activeNodeId = -1;
        lastCompletedNodeId = -1;
        activeNodePendingCompletion = false;

        int nextId = 0;
        List<List<RoomNode>> floors = new List<List<RoomNode>>();

        // Piso 0: 2 Combates iniciales
        floors.Add(CreateFloorNodes(0, ref nextId, new[] { (0, RoomNodeType.Combat), (2, RoomNodeType.Combat) }));

        // Piso 1: Combate, Evento de Casino, Combate/Tienda
        RoomNodeType[] f1 = ShuffleTypes(RoomNodeType.Combat, RoomNodeType.CasinoEvent, RoomNodeType.Combat);
        floors.Add(CreateFloorNodes(1, ref nextId, new[] { (0, f1[0]), (1, f1[1]), (2, f1[2]) }));

        // Piso 2: Élite, Evento de Casino, Tienda
        RoomNodeType[] f2 = ShuffleTypes(RoomNodeType.Elite, RoomNodeType.CasinoEvent, RoomNodeType.Shop);
        floors.Add(CreateFloorNodes(2, ref nextId, new[] { (0, f2[0]), (1, f2[1]), (2, f2[2]) }));

        // Piso 3: Combate, Élite, Evento de Casino
        RoomNodeType[] f3 = ShuffleTypes(RoomNodeType.Combat, RoomNodeType.Elite, RoomNodeType.CasinoEvent);
        floors.Add(CreateFloorNodes(3, ref nextId, new[] { (0, f3[0]), (1, f3[1]), (2, f3[2]) }));

        // Piso 4 (Antesala al Jefe): Tienda y Evento de Casino
        RoomNodeType[] f4 = ShuffleTypes(RoomNodeType.Shop, RoomNodeType.CasinoEvent);
        floors.Add(CreateFloorNodes(4, ref nextId, new[] { (0, f4[0]), (2, f4[1]) }));

        // Piso 5: Jefe Final (Rey Goblin Brujo)
        floors.Add(CreateFloorNodes(5, ref nextId, new[] { (1, RoomNodeType.Boss) }));

        // Conectar pisos adyacentes sin dejar nodos huérfanos
        for (int f = 0; f < floors.Count - 1; f++)
        {
            ConnectAdjacentFloors(floors[f], floors[f + 1]);
        }
    }

    private List<RoomNode> CreateFloorNodes(int floorIdx, ref int nextId, (int lane, RoomNodeType type)[] specs)
    {
        List<RoomNode> list = new List<RoomNode>();
        foreach (var spec in specs)
        {
            RoomNode node = new RoomNode
            {
                nodeId = nextId++,
                floorIndex = floorIdx,
                laneIndex = spec.lane,
                nodeType = spec.type
            };
            nodes.Add(node);
            list.Add(node);
        }
        return list;
    }

    private RoomNodeType[] ShuffleTypes(params RoomNodeType[] arr)
    {
        for (int i = 0; i < arr.Length; i++)
        {
            int j = UnityEngine.Random.Range(i, arr.Length);
            (arr[i], arr[j]) = (arr[j], arr[i]);
        }
        return arr;
    }

    private void ConnectAdjacentFloors(List<RoomNode> currentFloor, List<RoomNode> nextFloor)
    {
        if (currentFloor.Count == 0 || nextFloor.Count == 0) return;

        // Cada nodo del piso actual se conecta al nodo más cercano por carril (y opcionalmente a un vecino adyacente)
        foreach (RoomNode src in currentFloor)
        {
            RoomNode closest = nextFloor[0];
            int bestDist = Mathf.Abs(src.laneIndex - closest.laneIndex);
            for (int i = 1; i < nextFloor.Count; i++)
            {
                int d = Mathf.Abs(src.laneIndex - nextFloor[i].laneIndex);
                if (d < bestDist)
                {
                    bestDist = d;
                    closest = nextFloor[i];
                }
            }
            if (!src.nextNodeIds.Contains(closest.nodeId))
            {
                src.nextNodeIds.Add(closest.nodeId);
            }

            // Añadir bifurcación táctica a carriles cercanos (distancia <= 1)
            foreach (RoomNode candidate in nextFloor)
            {
                if (candidate != closest && Mathf.Abs(src.laneIndex - candidate.laneIndex) <= 1)
                {
                    if (!src.nextNodeIds.Contains(candidate.nodeId))
                    {
                        src.nextNodeIds.Add(candidate.nodeId);
                    }
                }
            }
        }

        // Garantizar que todo nodo del siguiente piso tenga al menos una entrada desde el piso actual
        foreach (RoomNode dst in nextFloor)
        {
            bool hasIncoming = currentFloor.Exists(s => s.nextNodeIds.Contains(dst.nodeId));
            if (!hasIncoming)
            {
                RoomNode closestSrc = currentFloor[0];
                int bestDist = Mathf.Abs(closestSrc.laneIndex - dst.laneIndex);
                for (int i = 1; i < currentFloor.Count; i++)
                {
                    int d = Mathf.Abs(currentFloor[i].laneIndex - dst.laneIndex);
                    if (d < bestDist)
                    {
                        bestDist = d;
                        closestSrc = currentFloor[i];
                    }
                }
                closestSrc.nextNodeIds.Add(dst.nodeId);
            }
        }
    }

    public RoomNode GetNode(int id)
    {
        return nodes.Find(n => n != null && n.nodeId == id);
    }

    public bool IsNodeSelectable(RoomNode node)
    {
        if (node == null || node.isCompleted) return false;

        if (activeNodePendingCompletion && node.nodeId == activeNodeId)
        {
            return true;
        }

        if (lastCompletedNodeId < 0)
        {
            return node.floorIndex == 0;
        }

        RoomNode lastNode = GetNode(lastCompletedNodeId);
        if (lastNode == null)
        {
            return node.floorIndex == 0;
        }

        return lastNode.nextNodeIds.Contains(node.nodeId);
    }

    public void SelectNode(RoomNode node)
    {
        if (node == null) return;
        activeNodeId = node.nodeId;
        activeNodePendingCompletion = true;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.currentRoom = node.floorIndex + 1;
            GameManager.Instance.maxRooms = TotalFloors;
        }
    }

    public void CompleteActiveNode()
    {
        if (activeNodeId < 0) return;
        RoomNode node = GetNode(activeNodeId);
        if (node != null)
        {
            node.isCompleted = true;
            lastCompletedNodeId = node.nodeId;
        }
        activeNodePendingCompletion = false;
        activeNodeId = -1;
    }

    public CasinoEventSO PickRandomCasinoEvent()
    {
        InitializeEventsCatalogIfNeeded();
        if (allEventsCatalog.Count == 0) return null;

        List<CasinoEventSO> unvisited = allEventsCatalog.FindAll(e => e != null && !visitedEventIds.Contains(e.GetId()));
        if (unvisited.Count == 0)
        {
            visitedEventIds.Clear();
            unvisited = allEventsCatalog.FindAll(e => e != null);
        }

        CasinoEventSO chosen = unvisited[UnityEngine.Random.Range(0, unvisited.Count)];
        if (chosen != null && !visitedEventIds.Contains(chosen.GetId()))
        {
            visitedEventIds.Add(chosen.GetId());
        }
        return chosen;
    }

    public string SerializeMapState()
    {
        RunMapSaveState state = new RunMapSaveState
        {
            nodes = new List<RoomNode>(nodes),
            activeNodeId = activeNodeId,
            lastCompletedNodeId = lastCompletedNodeId,
            activeNodePendingCompletion = activeNodePendingCompletion,
            visitedEventIds = new List<string>(visitedEventIds)
        };
        return JsonUtility.ToJson(state);
    }

    public void DeserializeMapState(string json)
    {
        if (string.IsNullOrEmpty(json))
        {
            GenerateNewMap();
            return;
        }

        try
        {
            RunMapSaveState state = JsonUtility.FromJson<RunMapSaveState>(json);
            if (state != null && state.nodes != null && state.nodes.Count > 0)
            {
                nodes = state.nodes;
                activeNodeId = state.activeNodeId;
                lastCompletedNodeId = state.lastCompletedNodeId;
                activeNodePendingCompletion = state.activeNodePendingCompletion;
                visitedEventIds = state.visitedEventIds ?? new List<string>();
                return;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[RunMapManager] No se pudo restaurar el mapa guardado, generando uno nuevo: {e.Message}");
        }

        GenerateNewMap();
    }
}
