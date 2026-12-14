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
    public int currentFloor = 1;
    public List<RoomNode> nodes = new List<RoomNode>();
    public int activeNodeId = -1;
    public int lastCompletedNodeId = -1;
    public bool activeNodePendingCompletion = false;
    public List<string> visitedEventIds = new List<string>();
}

public class RunMapManager : MonoBehaviour
{
    public static RunMapManager Instance { get; private set; }

    public const int TotalDungeonFloors = 3; // 3 Pisos en total (se avanza de piso al derrotar al Boss)
    public const int StagesPerFloor = 6;     // 5 salas por piso + Sala 6 (Jefe del Piso)
    public const int TotalFloors = StagesPerFloor;

    [Header("Estado del Mapa de la Run (3 Pisos)")]
    public int currentFloor = 1;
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
        GameManager.Instance.OnNewRunStartedCallback = StartNewThreeFloorRun;
        GameManager.Instance.OnCombatNodeCompletedCallback = CompleteActiveNode;
        GameManager.Instance.OnFloorAdvancedCallback = AdvanceToFloor;
    }

    public static string GetFloorSubtitle(int floor)
    {
        return floor switch
        {
            1 => "Salones Bajos",
            2 => "Bóvedas VIP",
            3 => "Trono del Rey Goblin",
            _ => $"Nivel {floor}"
        };
    }

    public void StartNewThreeFloorRun()
    {
        currentFloor = 1;
        visitedEventIds.Clear();
        GenerateMapForFloor(1);
    }

    public void AdvanceToFloor(int nextFloor)
    {
        currentFloor = Mathf.Clamp(nextFloor, 1, TotalDungeonFloors);
        GenerateMapForFloor(currentFloor);
        Debug.Log($"[RunMapManager] ¡Avanzando al Piso {currentFloor}/{TotalDungeonFloors} ({GetFloorSubtitle(currentFloor)})!");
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

        if (!allEventsCatalog.Exists(e => e != null && e.GetId() == "event_mercury_fountain"))
        {
            CasinoEventSO ev5 = ScriptableObject.CreateInstance<CasinoEventSO>();
            ev5.name = "Event_MercuryFountain";
            ev5.eventId = "event_mercury_fountain";
            ev5.eventTitle = "La Fuente de Mercurio";
            ev5.narrativeDescription =
                "En el centro de una rotonda silenciosa brota mercurio encantado de una estatua de gárgola.\n" +
                "Los gladiadores del casino aseguran que beber de ella fortalece el cuerpo para siempre... si sobrevives al trago.";
            ev5.choices = new List<EventChoice>
            {
                new EventChoice
                {
                    choiceLabel = "Beber de la copa dorada 1d6 (3+: +12 Vida Máxima | 1-2: -9 HP)",
                    isDiceGamble = true,
                    minRollForSuccess = 3,
                    successOutcome = CasinoEventOutcomeType.IncreaseMaxHP,
                    successAmount = 12,
                    successResultText = "¡Un calor plateado recorre tus venas fortaleciendo tu vitalidad máxima!",
                    failOutcome = CasinoEventOutcomeType.LoseHP,
                    failAmount = 9,
                    failResultText = "El mercurio resulta demasiado pesado y te provoca una fuerte quemadura interna."
                },
                new EventChoice
                {
                    choiceLabel = "Lavar tus heridas con cautela (+20 HP)",
                    isDiceGamble = false,
                    successOutcome = CasinoEventOutcomeType.HealHP,
                    successAmount = 20,
                    successResultText = "El vapor arcano cierra tus heridas sin correr riesgos innecesarios."
                },
                new EventChoice
                {
                    choiceLabel = "Recoger las monedas del fondo (+18 Oro)",
                    isDiceGamble = false,
                    successOutcome = CasinoEventOutcomeType.GainGold,
                    successAmount = 18,
                    successResultText = "Rescatas un puñado de fichas hundidas por apostadores supersticiosos."
                }
            };
            allEventsCatalog.Add(ev5);
        }

        if (!allEventsCatalog.Exists(e => e != null && e.GetId() == "event_goblin_loan_shark"))
        {
            CasinoEventSO ev6 = ScriptableObject.CreateInstance<CasinoEventSO>();
            ev6.name = "Event_GoblinLoanShark";
            ev6.eventId = "event_goblin_loan_shark";
            ev6.eventTitle = "El Prestamista de Terciopelo";
            ev6.narrativeDescription =
                "Tras una ventanilla de barrotes dorados, un banquero goblin te ofrece crédito instantáneo o estuches cerrados de dados especiales.";
            ev6.choices = new List<EventChoice>
            {
                new EventChoice
                {
                    choiceLabel = "Firmar pagaré de sangre (+45 Oro a cambio de -12 HP)",
                    isDiceGamble = false,
                    successOutcome = CasinoEventOutcomeType.GainGoldAndLoseHP,
                    successAmount = 45,
                    successSecondaryAmount = 12,
                    successResultText = "Estampas tu firma con una gota de sangre y recibes una bolsa repleta de oro."
                },
                new EventChoice
                {
                    choiceLabel = "Pagar 18 Oro: Recibir +2 Dados Consumibles aleatorios",
                    goldCost = 18,
                    isDiceGamble = false,
                    successOutcome = CasinoEventOutcomeType.GrantRandomConsumableDice,
                    successAmount = 2,
                    successResultText = "Abres el estuche lacrado y guardas dos dados especiales en tu cinturón."
                },
                new EventChoice
                {
                    choiceLabel = "Rechazar sus condiciones y continuar",
                    isDiceGamble = false,
                    successOutcome = CasinoEventOutcomeType.None,
                    successResultText = "Ignoras la sonrisa del banquero y sigues tu camino."
                }
            };
            allEventsCatalog.Add(ev6);
        }

        if (!allEventsCatalog.Exists(e => e != null && e.GetId() == "event_mirror_roulette"))
        {
            CasinoEventSO ev7 = ScriptableObject.CreateInstance<CasinoEventSO>();
            ev7.name = "Event_MirrorRoulette";
            ev7.eventId = "event_mirror_roulette";
            ev7.eventTitle = "La Galería de los Espejos";
            ev7.narrativeDescription =
                "Tu reflejo en un espejo alto sostiene una versión radiante de tu propia ruleta mágica y te reta a sincronizar el giro.";
            ev7.choices = new List<EventChoice>
            {
                new EventChoice
                {
                    choiceLabel = "Sincronizar giro con 1d6 (4+: Mejora 1 habilidad a '+' | 1-3: -12 Oro)",
                    requiresUpgradeableAbility = true,
                    isDiceGamble = true,
                    minRollForSuccess = 4,
                    successOutcome = CasinoEventOutcomeType.UpgradeRandomAbility,
                    successResultText = "¡El reflejo se funde con tu ruleta y potencia una de tus habilidades!",
                    failOutcome = CasinoEventOutcomeType.LoseGold,
                    failAmount = 12,
                    failResultText = "Tu reflejo sonríe y arrebata varias monedas de tu bolsa a través del cristal."
                },
                new EventChoice
                {
                    choiceLabel = "Ofrecer 25 Oro al espejo: Obtener 1 Reliquia aleatoria",
                    goldCost = 25,
                    isDiceGamble = false,
                    successOutcome = CasinoEventOutcomeType.GrantRandomRelic,
                    successAmount = 1,
                    successResultText = "Las monedas atraviesan la superficie líquida y emerge una reliquia encantada."
                },
                new EventChoice
                {
                    choiceLabel = "Tomar un fragmento de cristal (+1 Dado Consumible aleatorio)",
                    isDiceGamble = false,
                    successOutcome = CasinoEventOutcomeType.GrantRandomConsumableDice,
                    successAmount = 1,
                    successResultText = "El cristal se condensa en un dado consumible listo para el combate."
                }
            };
            allEventsCatalog.Add(ev7);
        }

        if (!allEventsCatalog.Exists(e => e != null && e.GetId() == "event_poison_alchemist"))
        {
            CasinoEventSO ev8 = ScriptableObject.CreateInstance<CasinoEventSO>();
            ev8.name = "Event_PoisonAlchemist";
            ev8.eventId = "event_poison_alchemist";
            ev8.eventTitle = "Destilería Clandestina";
            ev8.narrativeDescription =
                "Oculto tras máquinas averiadas descubres el laboratorio de un alquimista que destila toxinas y tónicos para los guardias de élite.";
            ev8.choices = new List<EventChoice>
            {
                new EventChoice
                {
                    choiceLabel = "Beber tónico experimental 1d6 (3+: +10 Vida Máxima | 1-2: -10 HP)",
                    isDiceGamble = true,
                    minRollForSuccess = 3,
                    successOutcome = CasinoEventOutcomeType.IncreaseMaxHP,
                    successAmount = 10,
                    successResultText = "¡El brebaje vigoriza tu constitución permanentemente!",
                    failOutcome = CasinoEventOutcomeType.LoseHP,
                    failAmount = 10,
                    failResultText = "Toses humo verdoso cuando la mezcla resulta ser un lote inestable."
                },
                new EventChoice
                {
                    choiceLabel = "Saquear dados alquímicos (+2 Dados Consumibles aleatorios)",
                    isDiceGamble = false,
                    successOutcome = CasinoEventOutcomeType.GrantRandomConsumableDice,
                    successAmount = 2,
                    successResultText = "Encuentras un par de dados impregnados de magia alquímica sobre la mesa."
                },
                new EventChoice
                {
                    choiceLabel = "Vender reactivos sobrantes (+20 Oro)",
                    isDiceGamble = false,
                    successOutcome = CasinoEventOutcomeType.GainGold,
                    successAmount = 20,
                    successResultText = "Cambias los frascos intactos por veinte monedas de oro en el mercado negro."
                }
            };
            allEventsCatalog.Add(ev8);
        }

        if (!allEventsCatalog.Exists(e => e != null && e.GetId() == "event_double_lock_chest"))
        {
            CasinoEventSO ev9 = ScriptableObject.CreateInstance<CasinoEventSO>();
            ev9.name = "Event_DoubleLockChest";
            ev9.eventId = "event_double_lock_chest";
            ev9.eventTitle = "El Cofre de Doble Cerradura";
            ev9.narrativeDescription =
                "Un arcón acorazado de la cámara del tesoro yace sin vigilancia. Tiene un cajón auxiliar abierto y un compartimento real protegido con agujas.";
            ev9.choices = new List<EventChoice>
            {
                new EventChoice
                {
                    choiceLabel = "Forzar cerradura real con 1d6 (4+: 1 Reliquia aleatoria | 1-3: -11 HP)",
                    isDiceGamble = true,
                    minRollForSuccess = 4,
                    successOutcome = CasinoEventOutcomeType.GrantRandomRelic,
                    successAmount = 1,
                    successResultText = "¡Clic perfecto! Desactivas la trampa y extraes una reliquia de gran valor.",
                    failOutcome = CasinoEventOutcomeType.LoseHP,
                    failAmount = 11,
                    failResultText = "Una aguja envenenada salta del cerrojo antes de cerrarse de golpe."
                },
                new EventChoice
                {
                    choiceLabel = "Vaciar el cajón auxiliar seguro (+22 Oro)",
                    isDiceGamble = false,
                    successOutcome = CasinoEventOutcomeType.GainGold,
                    successAmount = 22,
                    successResultText = "Te embolsas las fichas del cajón abierto sin activar ningún mecanismo."
                },
                new EventChoice
                {
                    choiceLabel = "Usar ficha maestra (-10 Oro): +2 Dados Consumibles aleatorios",
                    goldCost = 10,
                    isDiceGamble = false,
                    successOutcome = CasinoEventOutcomeType.GrantRandomConsumableDice,
                    successAmount = 2,
                    successResultText = "Insertas una ficha en la ranura lateral y caen dos dados especiales."
                }
            };
            allEventsCatalog.Add(ev9);
        }
    }

    public void GenerateNewMap()
    {
        int targetFloor = GameManager.Instance != null
            ? Mathf.Clamp(GameManager.Instance.currentFloor, 1, TotalDungeonFloors)
            : Mathf.Clamp(currentFloor, 1, TotalDungeonFloors);
        GenerateMapForFloor(targetFloor);
    }

    public void GenerateMapForFloor(int floorNumber)
    {
        currentFloor = Mathf.Clamp(floorNumber, 1, TotalDungeonFloors);
        nodes.Clear();
        activeNodeId = -1;
        lastCompletedNodeId = -1;
        activeNodePendingCompletion = false;

        int nextId = 0;
        List<List<RoomNode>> stages = new List<List<RoomNode>>();

        if (currentFloor == 1)
        {
            // PISO 1 (Salones Bajos): introducción progresiva hasta el Jefe del Piso 1
            stages.Add(CreateFloorNodes(0, ref nextId, new[] { (0, RoomNodeType.Combat), (2, RoomNodeType.Combat) }));

            RoomNodeType[] s1 = ShuffleTypes(RoomNodeType.Combat, RoomNodeType.CasinoEvent, RoomNodeType.Combat);
            stages.Add(CreateFloorNodes(1, ref nextId, new[] { (0, s1[0]), (1, s1[1]), (2, s1[2]) }));

            RoomNodeType[] s2 = ShuffleTypes(RoomNodeType.Elite, RoomNodeType.CasinoEvent, RoomNodeType.Shop);
            stages.Add(CreateFloorNodes(2, ref nextId, new[] { (0, s2[0]), (1, s2[1]), (2, s2[2]) }));

            RoomNodeType[] s3 = ShuffleTypes(RoomNodeType.Combat, RoomNodeType.Elite, RoomNodeType.CasinoEvent);
            stages.Add(CreateFloorNodes(3, ref nextId, new[] { (0, s3[0]), (1, s3[1]), (2, s3[2]) }));
        }
        else if (currentFloor == 2)
        {
            // PISO 2 (Bóvedas VIP): 3 entradas y mayor presencia de Élites y Eventos
            RoomNodeType[] s0 = ShuffleTypes(RoomNodeType.Combat, RoomNodeType.CasinoEvent, RoomNodeType.Combat);
            stages.Add(CreateFloorNodes(0, ref nextId, new[] { (0, s0[0]), (1, s0[1]), (2, s0[2]) }));

            RoomNodeType[] s1 = ShuffleTypes(RoomNodeType.Combat, RoomNodeType.Elite, RoomNodeType.CasinoEvent);
            stages.Add(CreateFloorNodes(1, ref nextId, new[] { (0, s1[0]), (1, s1[1]), (2, s1[2]) }));

            RoomNodeType[] s2 = ShuffleTypes(RoomNodeType.Shop, RoomNodeType.Elite, RoomNodeType.CasinoEvent);
            stages.Add(CreateFloorNodes(2, ref nextId, new[] { (0, s2[0]), (1, s2[1]), (2, s2[2]) }));

            RoomNodeType[] s3 = ShuffleTypes(RoomNodeType.Combat, RoomNodeType.Elite, RoomNodeType.Combat);
            stages.Add(CreateFloorNodes(3, ref nextId, new[] { (0, s3[0]), (1, s3[1]), (2, s3[2]) }));
        }
        else
        {
            // PISO 3 (Trono del Rey Goblin): asalto final de alto riesgo y alta recompensa
            RoomNodeType[] s0 = ShuffleTypes(RoomNodeType.Combat, RoomNodeType.Combat, RoomNodeType.CasinoEvent);
            stages.Add(CreateFloorNodes(0, ref nextId, new[] { (0, s0[0]), (1, s0[1]), (2, s0[2]) }));

            RoomNodeType[] s1 = ShuffleTypes(RoomNodeType.Elite, RoomNodeType.Combat, RoomNodeType.CasinoEvent);
            stages.Add(CreateFloorNodes(1, ref nextId, new[] { (0, s1[0]), (1, s1[1]), (2, s1[2]) }));

            RoomNodeType[] s2 = ShuffleTypes(RoomNodeType.Shop, RoomNodeType.Elite, RoomNodeType.CasinoEvent);
            stages.Add(CreateFloorNodes(2, ref nextId, new[] { (0, s2[0]), (1, s2[1]), (2, s2[2]) }));

            RoomNodeType[] s3 = ShuffleTypes(RoomNodeType.Elite, RoomNodeType.Combat, RoomNodeType.Elite);
            stages.Add(CreateFloorNodes(3, ref nextId, new[] { (0, s3[0]), (1, s3[1]), (2, s3[2]) }));
        }

        // Sala 5 (Antesala al Jefe del Piso): Tienda y Evento de Casino
        RoomNodeType[] s4 = ShuffleTypes(RoomNodeType.Shop, RoomNodeType.CasinoEvent);
        stages.Add(CreateFloorNodes(4, ref nextId, new[] { (0, s4[0]), (2, s4[1]) }));

        // Sala 6: Jefe del Piso (al vencerlo avanzas al siguiente Piso, o ganas la run en el Piso 3)
        stages.Add(CreateFloorNodes(5, ref nextId, new[] { (1, RoomNodeType.Boss) }));

        // Conectar salas adyacentes sin dejar nodos huérfanos
        for (int f = 0; f < stages.Count - 1; f++)
        {
            ConnectAdjacentFloors(stages[f], stages[f + 1]);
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
            currentFloor = currentFloor,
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
                currentFloor = Mathf.Clamp(state.currentFloor > 0 ? state.currentFloor : (GameManager.Instance != null ? GameManager.Instance.currentFloor : 1), 1, TotalDungeonFloors);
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
