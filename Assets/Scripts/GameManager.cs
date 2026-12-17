using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public class ConsumableDiceEntry
{
    public ConsumableDiceSO diceData;
    public int count;

    public string Id => diceData != null ? diceData.GetId() : "";
    public string DisplayName => diceData != null ? diceData.diceName : "Dado Especial";
    public string Description => diceData != null ? diceData.description : "";
    public int Price => diceData != null ? diceData.price : 0;
    public SpecialDiceBonusType BonusType => diceData != null ? diceData.actionType : SpecialDiceBonusType.None;
    public Sprite Icon => diceData != null ? diceData.icon : null;
}

[Serializable]
public class LudoGoblinSaveData
{
    public int currentFloor = 1;
    public int totalFloors = 3;
    public int currentRoom = 1;
    public int maxRooms = 6; // 5 salas por piso + Sala 6 Jefe del Piso
    public int combatsCompleted = 0;
    public string currentEnemyName = "";
    public int playerCurrentHealth = 100;
    public int playerMaxHealth = 100;
    public int gold = 30;
    public int rouletteSegmentCount = 4;
    public bool hasPendingAbilityReward = false;
    public bool isCurrentEncounterElite = false;
    public List<string> ownedAbilityNames = new List<string>();
    public List<bool> ownedAbilityUpgraded = new List<bool>();
    public List<int> equippedInventoryIndices = new List<int>();
    public List<string> equippedAbilityNames = new List<string>();
    public List<int> consumableCounts = new List<int>();
    public List<string> activeRelicIds = new List<string>();
    public string mapStateJson = "";
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public const string MainMenuSceneName = "MainMenuScene";
    public const string BuildSceneName = "BuildScene";
    public const string CombatSceneName = "SampleScene";
    public const int TotalDungeonFloors = 3;

    [Header("Estado de la Run (Roguelike - 3 Pisos)")]
    public int currentFloor = 1;
    public int totalFloors = TotalDungeonFloors;
    public int currentRoom = 1;
    public int maxRooms = 6;
    public int combatsCompleted = 0;
    public int normalCombatsBeforeBoss = 5;
    public int playerCurrentHealth = 100;
    public int playerMaxHealth = 100;
    public int gold = 30;
    [Range(4, 10)] public int rouletteSegmentCount = 4;
    public bool hasPendingAbilityReward = false;
    public bool isCurrentEncounterElite = false;

    public Func<string> SerializeMapStateCallback;
    public Action<string> DeserializeMapStateCallback;
    public Action OnNewRunStartedCallback;
    public Action OnCombatNodeCompletedCallback;
    public Action<int> OnFloorAdvancedCallback;

    [Header("Catálogo, Inventario y Ruleta (Estilo Slay the Spire)")]
    public List<AbilitySO> allAbilitiesCatalog = new List<AbilitySO>();
    public List<AbilitySO> ownedAbilities = new List<AbilitySO>();
    public List<int> equippedInventoryIndices = new List<int>();
    public List<AbilitySO> equippedRouletteAbilities = new List<AbilitySO>();
    public List<AbilitySO> currentRewardChoices = new List<AbilitySO>();

    [Header("Pool de Enemigos (ScriptableObjects)")]
    public List<EnemySO> allEnemiesCatalog = new List<EnemySO>();
    public EnemySO currentEncounterEnemy;

    [Header("Inventario de Dados Consumibles (GDD)")]
    public List<ConsumableDiceEntry> consumableDiceCatalog = new List<ConsumableDiceEntry>();

    public bool LastRunEndedInVictory { get; set; } = false;
    public bool ShowEpilogueOnMenu { get; set; } = false;

    private string SaveFilePath => Path.Combine(Application.persistentDataPath, "ludogoblin_save.json");

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoCreateGameManager()
    {
        if (Instance == null)
        {
            GameObject go = new GameObject("GameManager");
            Instance = go.AddComponent<GameManager>();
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

        InitializeCatalogsIfNeeded();
    }

    public void InitializeCatalogsIfNeeded()
    {
        if (consumableDiceCatalog.Count == 0)
        {
            BuildDefaultConsumableCatalog();
        }

        if (allAbilitiesCatalog.Count == 0)
        {
            BuildDefaultAbilityCatalog();
        }

        if (allEnemiesCatalog.Count == 0)
        {
            BuildDefaultEnemyCatalog();
        }

        SyncEquippedRouletteSize();
    }

    private void BuildDefaultConsumableCatalog()
    {
        consumableDiceCatalog.Clear();
        List<ConsumableDiceSO> loadedDice = new List<ConsumableDiceSO>();

#if UNITY_EDITOR
        string[] editorGuids = UnityEditor.AssetDatabase.FindAssets("t:ConsumableDiceSO", new[] { "Assets/Scripts/ConsumableDice" });
        foreach (string guid in editorGuids)
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
            ConsumableDiceSO diceSO = UnityEditor.AssetDatabase.LoadAssetAtPath<ConsumableDiceSO>(path);
            if (diceSO != null && !loadedDice.Contains(diceSO))
            {
                loadedDice.Add(diceSO);
            }
        }
#endif

        ConsumableDiceSO[] resourceDice = Resources.LoadAll<ConsumableDiceSO>("ConsumableDice");
        if (resourceDice != null && resourceDice.Length > 0)
        {
            foreach (ConsumableDiceSO diceSO in resourceDice)
            {
                if (diceSO != null && !loadedDice.Exists(x => x.GetId() == diceSO.GetId()))
                {
                    loadedDice.Add(diceSO);
                }
            }
        }

        EnsureConsumableInList(loadedDice, "iron_basic", "Dado de Hierro",
            "Genera 1d6 y otorga el valor salido como Armadura al usarse.",
            false, 6, 0, SpecialDiceBonusType.IronArmor, true, 0, 15, 1);

        EnsureConsumableInList(loadedDice, "iron_master", "Dado Hierro Maestro",
            "Genera 1d20 y otorga el valor salido como Armadura al usarse.",
            false, 20, 0, SpecialDiceBonusType.IronArmor, true, 0, 35, 0);

        EnsureConsumableInList(loadedDice, "heal_basic", "Dado Curación Básico",
            "Genera un dado de valor 1 que cura al jugador al usarse.",
            true, 6, 1, SpecialDiceBonusType.HealBasic, true, 0, 12, 1);

        EnsureConsumableInList(loadedDice, "heal_superior", "Dado Curación Superior",
            "Genera 1d12, cura el valor salido y elimina efectos negativos.",
            false, 12, 0, SpecialDiceBonusType.HealSuperiorCleanse, true, 0, 30, 0);

        EnsureConsumableInList(loadedDice, "poison_basic", "Dado Veneno Básico",
            "Genera un dado de valor 3 que envenena al enemigo al usarse.",
            true, 6, 3, SpecialDiceBonusType.PoisonEnemy, true, 0, 15, 1);

        EnsureConsumableInList(loadedDice, "poison_superior", "Dado Veneno Superior",
            "Genera 1d12 y envenena al enemigo con el valor que ha salido.",
            false, 12, 0, SpecialDiceBonusType.PoisonEnemy, true, 0, 32, 0);

        foreach (ConsumableDiceSO diceSO in loadedDice)
        {
            consumableDiceCatalog.Add(new ConsumableDiceEntry
            {
                diceData = diceSO,
                count = diceSO.startingCount
            });
        }
    }

    private void EnsureConsumableInList(
        List<ConsumableDiceSO> list, string id, string diceName, string desc,
        bool isFixed, int sides, int fixedVal, SpecialDiceBonusType actionType,
        bool useDiceValAsAmount, int actionAmt, int price, int startingCount)
    {
        if (list.Exists(d => d != null && (d.GetId() == id || d.diceName == diceName)))
        {
            return;
        }

        ConsumableDiceSO diceSO = ScriptableObject.CreateInstance<ConsumableDiceSO>();
        diceSO.name = id;
        diceSO.id = id;
        diceSO.diceName = diceName;
        diceSO.description = desc;
        diceSO.isFixedValue = isFixed;
        diceSO.diceSides = sides;
        diceSO.fixedValue = fixedVal;
        diceSO.actionType = actionType;
        diceSO.useDiceValueAsActionAmount = useDiceValAsAmount;
        diceSO.actionAmount = actionAmt;
        diceSO.price = price;
        diceSO.startingCount = startingCount;
        list.Add(diceSO);
    }

    private void BuildDefaultEnemyCatalog()
    {
        allEnemiesCatalog.Clear();

#if UNITY_EDITOR
        string[] editorGuids = UnityEditor.AssetDatabase.FindAssets("t:EnemySO", new[] { "Assets/Scripts/Enemies" });
        foreach (string guid in editorGuids)
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
            EnemySO editorEnemy = UnityEditor.AssetDatabase.LoadAssetAtPath<EnemySO>(path);
            if (editorEnemy != null && !allEnemiesCatalog.Contains(editorEnemy))
            {
                allEnemiesCatalog.Add(editorEnemy);
            }
        }
#endif

        EnemySO[] resourceEnemies = Resources.LoadAll<EnemySO>("Enemies");
        if (resourceEnemies != null && resourceEnemies.Length > 0)
        {
            foreach (EnemySO enemy in resourceEnemies)
            {
                if (enemy != null && !allEnemiesCatalog.Exists(e => e.enemyName == enemy.enemyName || e.name == enemy.name))
                {
                    allEnemiesCatalog.Add(enemy);
                }
            }
        }

        // Aseguramos todo el catálogo de enemigos Normales, Élites y Jefes de los 3 Pisos
        EnsureEnemyInCatalog("Esbirro Goblin", EnemyType.Normal, 24, 0, new List<EnemyAction>
        {
            new EnemyAction { actionName = "Tajada de Daga", actionType = EnemyActionType.Attack, value = 6, weight = 65 },
            new EnemyAction { actionName = "Guardia Cobarde", actionType = EnemyActionType.Defend, value = 5, weight = 25 },
            new EnemyAction { actionName = "Dardo Sucio", actionType = EnemyActionType.Poison, value = 2, poisonStacks = 2, weight = 10 }
        });

        EnsureEnemyInCatalog("Guardia del Casino", EnemyType.Normal, 32, 4, new List<EnemyAction>
        {
            new EnemyAction { actionName = "Porrazo de Ficha", actionType = EnemyActionType.Attack, value = 8, weight = 55 },
            new EnemyAction { actionName = "Escudo de Latón", actionType = EnemyActionType.Defend, value = 7, weight = 35 },
            new EnemyAction { actionName = "Golpe Aturdidor", actionType = EnemyActionType.Attack, value = 5, weight = 10 }
        });

        EnsureEnemyInCatalog("Chamán Goblin", EnemyType.Normal, 28, 0, new List<EnemyAction>
        {
            new EnemyAction { actionName = "Maldición Tóxica", actionType = EnemyActionType.Poison, value = 4, poisonStacks = 4, weight = 45 },
            new EnemyAction { actionName = "Rayo de Azar", actionType = EnemyActionType.Attack, value = 7, weight = 35 },
            new EnemyAction { actionName = "Velo Arcano", actionType = EnemyActionType.Defend, value = 6, weight = 20 }
        });

        EnsureEnemyInCatalog("Tahúr Callejero", EnemyType.Normal, 26, 0, new List<EnemyAction>
        {
            new EnemyAction { actionName = "Lanzamiento de Ficha", actionType = EnemyActionType.Attack, value = 7, weight = 50 },
            new EnemyAction { actionName = "Trampa de Manga", actionType = EnemyActionType.AttackAndStatus, value = 5, weight = 30,
                statusEffects = new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Weakness, durationOrStacks = 1 } } },
            new EnemyAction { actionName = "Finta Rápida", actionType = EnemyActionType.Defend, value = 5, weight = 20 }
        });

        EnsureEnemyInCatalog("Alquimista de Fichas", EnemyType.Normal, 30, 0, new List<EnemyAction>
        {
            new EnemyAction { actionName = "Frasco Corrosivo", actionType = EnemyActionType.AttackAndPoison, value = 4, poisonStacks = 3, weight = 45 },
            new EnemyAction { actionName = "Humo Ácido", actionType = EnemyActionType.Debuff, value = 0, weight = 30,
                statusEffects = new List<StatusEffect>
                {
                    new StatusEffect { effectType = StatusEffectType.Vulnerability, durationOrStacks = 1 },
                    new StatusEffect { effectType = StatusEffectType.Weakness, durationOrStacks = 1 }
                } },
            new EnemyAction { actionName = "Barrera de Vidrio", actionType = EnemyActionType.Defend, value = 7, weight = 25 }
        });

        EnsureEnemyInCatalog("Autómata Tragaperras", EnemyType.Normal, 36, 4, new List<EnemyAction>
        {
            new EnemyAction { actionName = "Premio Mortal", actionType = EnemyActionType.Attack, value = 10, weight = 45 },
            new EnemyAction { actionName = "Chorro de Monedas", actionType = EnemyActionType.AttackAndStatus, value = 7, weight = 30,
                statusEffects = new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Vulnerability, durationOrStacks = 1 } } },
            new EnemyAction { actionName = "Chasis Blindado", actionType = EnemyActionType.Defend, value = 9, weight = 25 }
        });

        EnsureEnemyInCatalog("Asesino de Terciopelo", EnemyType.Normal, 34, 0, new List<EnemyAction>
        {
            new EnemyAction { actionName = "Estocada Silenciosa", actionType = EnemyActionType.Attack, value = 11, weight = 45 },
            new EnemyAction { actionName = "Hoja Envenenada", actionType = EnemyActionType.AttackAndPoison, value = 6, poisonStacks = 4, weight = 35 },
            new EnemyAction { actionName = "Paso Sombrío", actionType = EnemyActionType.Defend, value = 6, weight = 20 }
        });

        EnsureEnemyInCatalog("Brujo de Dados Rotos", EnemyType.Normal, 38, 2, new List<EnemyAction>
        {
            new EnemyAction { actionName = "Maldición del Uno", actionType = EnemyActionType.AttackAndStatus, value = 8, weight = 40,
                statusEffects = new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Weakness, durationOrStacks = 2 } } },
            new EnemyAction { actionName = "Descarga de Azar", actionType = EnemyActionType.Attack, value = 11, weight = 35 },
            new EnemyAction { actionName = "Pacto Oscuro", actionType = EnemyActionType.Defend, value = 8, weight = 25 }
        });

        // Enemigos Élite dedicados
        EnsureEnemyInCatalog("Verdugo de la Banca", EnemyType.Elite, 54, 5, new List<EnemyAction>
        {
            new EnemyAction { actionName = "Hachazo Recaudador", actionType = EnemyActionType.Attack, value = 13, weight = 45 },
            new EnemyAction { actionName = "Sentencia de Deuda", actionType = EnemyActionType.AttackAndStatus, value = 8, weight = 30,
                statusEffects = new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Vulnerability, durationOrStacks = 2 } } },
            new EnemyAction { actionName = "Muro de Hierro", actionType = EnemyActionType.Defend, value = 11, weight = 25 }
        });

        EnsureEnemyInCatalog("Reina de Espadas", EnemyType.Elite, 50, 0, new List<EnemyAction>
        {
            new EnemyAction { actionName = "Danza de Estocadas", actionType = EnemyActionType.AttackAndPoison, value = 11, poisonStacks = 3, weight = 45 },
            new EnemyAction { actionName = "Mirada Imperial", actionType = EnemyActionType.Debuff, value = 0, weight = 25,
                statusEffects = new List<StatusEffect>
                {
                    new StatusEffect { effectType = StatusEffectType.Weakness, durationOrStacks = 2 },
                    new StatusEffect { effectType = StatusEffectType.Vulnerability, durationOrStacks = 1 }
                } },
            new EnemyAction { actionName = "Parada Real", actionType = EnemyActionType.Defend, value = 10, weight = 30 }
        });

        EnsureEnemyInCatalog("Quimera Tragaperras", EnemyType.Elite, 60, 6, new List<EnemyAction>
        {
            new EnemyAction { actionName = "Triple Siete Salvaje", actionType = EnemyActionType.Attack, value = 15, weight = 40 },
            new EnemyAction { actionName = "Aliento Tóxico", actionType = EnemyActionType.AttackAndPoison, value = 7, poisonStacks = 4, weight = 35 },
            new EnemyAction { actionName = "Engranaje Dorado", actionType = EnemyActionType.Defend, value = 12, weight = 25 }
        });

        EnsureEnemyInCatalog("Inquisidor de Obsidiana", EnemyType.Elite, 56, 4, new List<EnemyAction>
        {
            new EnemyAction { actionName = "Maza del Juicio", actionType = EnemyActionType.Attack, value = 14, weight = 45 },
            new EnemyAction { actionName = "Cadenas de Azar", actionType = EnemyActionType.AttackAndStatus, value = 9, weight = 30,
                statusEffects = new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Weakness, durationOrStacks = 2 } } },
            new EnemyAction { actionName = "Égida Oscura", actionType = EnemyActionType.Defend, value = 12, weight = 25 }
        });

        // Jefes de los 3 Pisos (Piso 1: Barón Tragaperras | Piso 2: Gólem de Ruleta / Archiduquesa del Azar | Piso 3: Rey Goblin Brujo)
        EnsureEnemyInCatalog("Barón Tragaperras", EnemyType.Boss, 68, 6, new List<EnemyAction>
        {
            new EnemyAction { actionName = "Jackpot Demoledor", actionType = EnemyActionType.Attack, value = 12, weight = 45 },
            new EnemyAction { actionName = "Impuesto de Sangre", actionType = EnemyActionType.AttackAndStatus, value = 8, weight = 30,
                statusEffects = new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Vulnerability, durationOrStacks = 2 } } },
            new EnemyAction { actionName = "Caja Fuerte", actionType = EnemyActionType.Defend, value = 10, weight = 25 }
        });

        EnsureEnemyInCatalog("Archiduquesa del Azar", EnemyType.Boss, 82, 8, new List<EnemyAction>
        {
            new EnemyAction { actionName = "Abanico de Navajas", actionType = EnemyActionType.AttackAndPoison, value = 11, poisonStacks = 3, weight = 40 },
            new EnemyAction { actionName = "Decreto de Ruina", actionType = EnemyActionType.AttackAndStatus, value = 10, weight = 35,
                statusEffects = new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Weakness, durationOrStacks = 2 } } },
            new EnemyAction { actionName = "Trono Blindado", actionType = EnemyActionType.Defend, value = 12, weight = 25 }
        });

        EnsureEnemyInCatalog("Rey Goblin Brujo", EnemyType.Boss, 76, 6, new List<EnemyAction>
        {
            new EnemyAction { actionName = "Cetro del Destino", actionType = EnemyActionType.Attack, value = 13, weight = 45 },
            new EnemyAction { actionName = "Poción de Bancarrota", actionType = EnemyActionType.AttackAndPoison, value = 9, poisonStacks = 4, weight = 30 },
            new EnemyAction { actionName = "Bóveda Blindada", actionType = EnemyActionType.Defend, value = 11, weight = 25 }
        });
    }

    private void EnsureEnemyInCatalog(string name, EnemyType type, int hp, int shield, List<EnemyAction> actions)
    {
        if (allEnemiesCatalog.Exists(e => e != null && (e.enemyName == name || e.name == name)))
        {
            return;
        }
        allEnemiesCatalog.Add(CreateRuntimeEnemy(name, type, hp, shield, actions));
    }

    private EnemySO CreateRuntimeEnemy(string name, EnemyType type, int hp, int shield, List<EnemyAction> actions)
    {
        EnemySO enemy = ScriptableObject.CreateInstance<EnemySO>();
        enemy.name = name;
        enemy.enemyName = name;
        enemy.enemyType = type;
        enemy.maxHealth = hp;
        enemy.baseShield = shield;
        enemy.moves = actions;
        enemy.SPUM = Resources.Load<GameObject>("Units/SPUM_GoblinNormal1");
        return enemy;
    }

    public bool IsBossCombat()
    {
        return currentRoom >= maxRooms;
    }

    public EnemySO SelectEncounterEnemy(bool forceReselect = false)
    {
        InitializeCatalogsIfNeeded();

        if (!forceReselect && currentEncounterEnemy != null)
        {
            return currentEncounterEnemy;
        }

        return SelectEnemyForNode(IsBossCombat(), isCurrentEncounterElite);
    }

    public EnemySO SelectEnemyForNode(bool isBoss, bool isElite)
    {
        InitializeCatalogsIfNeeded();

        List<EnemySO> pool;
        if (isBoss)
        {
            pool = GetBossPoolForFloor(currentFloor);
        }
        else if (isElite)
        {
            pool = allEnemiesCatalog.FindAll(e => e != null && e.enemyType == EnemyType.Elite);
            if (pool.Count == 0)
            {
                pool = allEnemiesCatalog.FindAll(e => e != null && e.enemyType == EnemyType.Normal);
            }
        }
        else
        {
            pool = allEnemiesCatalog.FindAll(e => e != null && e.enemyType == EnemyType.Normal);
        }

        if (pool == null || pool.Count == 0)
        {
            pool = allEnemiesCatalog.FindAll(e => e != null);
        }
        if (pool.Count == 0) return null;

        if (pool.Count > 1 && currentEncounterEnemy != null)
        {
            List<EnemySO> filtered = pool.FindAll(e => e != currentEncounterEnemy);
            if (filtered.Count > 0) pool = filtered;
        }

        currentEncounterEnemy = pool[UnityEngine.Random.Range(0, pool.Count)];
        Debug.Log($"[GameManager] Piso {currentFloor}/{totalFloors} - Enemigo seleccionado ({currentEncounterEnemy.enemyType}): {currentEncounterEnemy.enemyName}");
        return currentEncounterEnemy;
    }

    private List<EnemySO> GetBossPoolForFloor(int floor)
    {
        List<EnemySO> allBosses = allEnemiesCatalog.FindAll(e => e != null && e.enemyType == EnemyType.Boss);
        if (allBosses.Count == 0) return allBosses;

        if (floor >= TotalDungeonFloors)
        {
            // Piso 3: El Jefe Final es siempre el Rey Goblin Brujo
            List<EnemySO> finalBoss = allBosses.FindAll(b => b.enemyName.Contains("Rey Goblin") || b.name.Contains("ReyGoblin"));
            if (finalBoss.Count > 0) return finalBoss;
        }
        else if (floor == 1)
        {
            List<EnemySO> floor1Boss = allBosses.FindAll(b => b.enemyName.Contains("Barón") || b.enemyName.Contains("Baron"));
            if (floor1Boss.Count > 0) return floor1Boss;
        }
        else if (floor == 2)
        {
            List<EnemySO> floor2Boss = allBosses.FindAll(b =>
                b.enemyName.Contains("Gólem") || b.enemyName.Contains("Golem") || b.enemyName.Contains("Archiduquesa"));
            if (floor2Boss.Count > 0) return floor2Boss;
        }

        // Si no hay coincidencia específica, cualquier jefe distinto al Rey Goblin Brujo antes del Piso 3
        List<EnemySO> nonFinal = allBosses.FindAll(b => !b.enemyName.Contains("Rey Goblin"));
        return (floor < TotalDungeonFloors && nonFinal.Count > 0) ? nonFinal : allBosses;
    }

    private void BuildDefaultAbilityCatalog()
    {
        allAbilitiesCatalog.Clear();

#if UNITY_EDITOR
        // 0. En el Editor de Unity, cargamos directamente los ScriptableObjects desde Assets/Scripts/Abilities
        //    para que cualquier imagen (icon) que asignen en el Inspector se vea al instante sin pasos extra.
        string[] editorGuids = UnityEditor.AssetDatabase.FindAssets("t:AbilitySO", new[] { "Assets/Scripts/Abilities" });
        foreach (string guid in editorGuids)
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
            AbilitySO editorAb = UnityEditor.AssetDatabase.LoadAssetAtPath<AbilitySO>(path);
            if (editorAb != null && !allAbilitiesCatalog.Contains(editorAb))
            {
                allAbilitiesCatalog.Add(editorAb);
            }
        }
#endif

        // 1. Cargamos también todos los AbilitySO existentes en Assets/Resources/Abilities (para builds compiladas)
        AbilitySO[] resourceAbilities = Resources.LoadAll<AbilitySO>("Abilities");
        if (resourceAbilities != null && resourceAbilities.Length > 0)
        {
            foreach (AbilitySO ab in resourceAbilities)
            {
                if (ab != null && !allAbilitiesCatalog.Exists(x => x.abilityName == ab.abilityName || x.name == ab.name))
                {
                    allAbilitiesCatalog.Add(ab);
                }
            }
        }

        // 2. También recopilamos cualquier AbilitySO ya referenciado en la escena (por ejemplo en RouletteManager)
        RouletteManager rm = FindFirstObjectByType<RouletteManager>();
        if (rm != null && rm.playerDeck != null)
        {
            foreach (AbilitySO ab in rm.playerDeck)
            {
                if (ab != null && !allAbilitiesCatalog.Exists(x => x.abilityName == ab.abilityName || x.name == ab.name))
                {
                    allAbilitiesCatalog.Add(ab);
                }
            }
        }

        Sprite fallbackIcon = null;
        foreach (AbilitySO ab in allAbilitiesCatalog)
        {
            if (ab != null && ab.icon != null)
            {
                fallbackIcon = ab.icon;
                break;
            }
        }

        // 3. Si falta alguna habilidad base del GDD, la añadimos como respaldo
        EnsureAbilityInCatalog("Ataque Base", "Inflige 3 de daño más la suma de dados (Req: Suma >= 6).", fallbackIcon,
            RequirementType.MinimumValue, 6, 2, true, 3, false, 0, false, 0, null);

        EnsureAbilityInCatalog("Golpe Doble", "Suma 7 o más con hasta 2 dados para infligir la suma como daño.", fallbackIcon,
            RequirementType.MinimumValue, 7, 2, true, 0, false, 0, false, 0, null);

        EnsureAbilityInCatalog("Escudo Férreo", "Otorga Escudo igual al valor del dado + 3 (Req: Suma >= 4).", fallbackIcon,
            RequirementType.MinimumValue, 4, 2, false, 0, false, 0, true, 3, null);

        EnsureAbilityInCatalog("Curación Arcana", "Recupera HP igual al dado + 3 (Req: Suma >= 3).", fallbackIcon,
            RequirementType.MinimumValue, 3, 1, false, 0, true, 3, false, 0, null);

        EnsureAbilityInCatalog("Daga Venenosa", "Inflige 3 de daño y aplica 3 cargas de Veneno (Req: Dado <= 4).", fallbackIcon,
            RequirementType.MaximumValue, 4, 1, false, 3, false, 0, false, 0,
            new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Poison, durationOrStacks = 3 } });

        EnsureAbilityInCatalog("Bola de Fuego", "Inflige 6 + suma de dados y aplica 2 de Vulnerabilidad (Req: Suma >= 9).", fallbackIcon,
            RequirementType.MinimumValue, 9, 2, true, 6, false, 0, false, 0,
            new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Vulnerability, durationOrStacks = 2 } });

        EnsureAbilityInCatalog("Apuesta Letal", "Si la suma es exactamente 7, inflige 16 de daño y Debilidad.", fallbackIcon,
            RequirementType.SumExactly, 7, 2, false, 16, false, 0, false, 0,
            new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Weakness, durationOrStacks = 2 } });

        EnsureAbilityInCatalog("Martillo de Casino", "Si sacas un 6 exacto, inflige 8 de daño y Aturde 1 turno.", fallbackIcon,
            RequirementType.ExactValue, 6, 1, false, 8, false, 0, false, 0,
            new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Stun, durationOrStacks = 1 } });

        // Nuevas Habilidades con Sinergias (Escudo->Daño, Catalizador de Veneno, Tempo +Dados, Robo de Vida, Parejas, Paridad y Dados Bajos)
        AbilitySO bastion = EnsureAbilityInCatalog("Embate de Bastión",
            "Otorga +3 de Escudo e inflige 4 de daño más todo tu Escudo actual (Req: Dado >= 4).", fallbackIcon,
            RequirementType.MinimumValue, 4, 1, false, 4, false, 0, false, 3, null);
        if (bastion != null) bastion.addCurrentShieldToDamage = true;

        AbilitySO catalyst = EnsureAbilityInCatalog("Catalizador Tóxico",
            "Aplica 2 de Veneno e inflige 3 de daño + 2 por cada carga de Veneno del enemigo (Req: Dado <= 5).", fallbackIcon,
            RequirementType.MaximumValue, 5, 1, false, 3, false, 0, false, 0,
            new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Poison, durationOrStacks = 2 } });
        if (catalyst != null) catalyst.damagePerEnemyPoisonStack = 2;

        AbilitySO croupierTrick = EnsureAbilityInCatalog("Truco de Crupier",
            "Aprovecha un dado bajo (<= 3): inflige 4 de daño y genera +2 dados (d6) nuevos en el Dadopool.", fallbackIcon,
            RequirementType.MaximumValue, 3, 1, false, 4, false, 0, false, 0, null);
        if (croupierTrick != null) croupierTrick.bonusDiceGrantedOnExecute = 2;

        AbilitySO crimsonPact = EnsureAbilityInCatalog("Pacto Carmesí",
            "Con Suma IMPAR >= 5, inflige 5 + suma de dados y roba un 50% como curación.", fallbackIcon,
            RequirementType.OddSum, 5, 2, true, 5, false, 0, false, 0, null);
        if (crimsonPact != null) crimsonPact.lifestealFromDamage = true;

        EnsureAbilityInCatalog("Pareja Real",
            "Coloca 2 dados del mismo valor: inflige 12 + suma de dados, gana +5 Escudo y Aturde 1 turno.", fallbackIcon,
            RequirementType.MatchingPair, 2, 2, true, 12, false, 0, false, 5,
            new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Stun, durationOrStacks = 1 } });

        EnsureAbilityInCatalog("Ruleta Rusa",
            "Convierte un 1 exacto en un disparo crítico: inflige 14 de daño y aplica 2 de Vulnerabilidad.", fallbackIcon,
            RequirementType.ExactValue, 1, 1, false, 14, false, 0, false, 0,
            new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Vulnerability, durationOrStacks = 2 } });

        EnsureAbilityInCatalog("Barrera de Espejos",
            "Con Suma PAR >= 4, otorga 4 + suma de dados como Escudo y aplica 2 de Debilidad.", fallbackIcon,
            RequirementType.EvenSum, 4, 2, false, 0, false, 0, true, 4,
            new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Weakness, durationOrStacks = 2 } });

        EnsureAbilityInCatalog("Tormenta de Fichas",
            "Acumula Suma >= 11 con hasta 3 dados: inflige 8 + suma de dados y aplica Veneno y Vulnerabilidad.", fallbackIcon,
            RequirementType.MinimumValue, 11, 3, true, 8, false, 0, false, 0,
            new List<StatusEffect>
            {
                new StatusEffect { effectType = StatusEffectType.Poison, durationOrStacks = 2 },
                new StatusEffect { effectType = StatusEffectType.Vulnerability, durationOrStacks = 1 }
            });
    }

    private AbilitySO EnsureAbilityInCatalog(
        string name, string desc, Sprite fallbackIcon,
        RequirementType req, int targetVal, int maxSlots,
        bool useDmg, int baseDmg, bool useHeal, int baseHeal, bool useShield, int baseShield,
        List<StatusEffect> effects)
    {
        AbilitySO existing = allAbilitiesCatalog.Find(a => a != null && (a.abilityName == name || a.name == name));
        if (existing != null)
        {
            return existing;
        }

        AbilitySO ab = CreateAbility(name, desc, req, targetVal, maxSlots, useDmg, baseDmg, useHeal, baseHeal, useShield, baseShield);
        ab.icon = fallbackIcon;
        if (effects != null)
        {
            ab.statusEffects.AddRange(effects);
        }
        allAbilitiesCatalog.Add(ab);
        return ab;
    }

    private AbilitySO CreateAbility(
        string name, string desc,
        RequirementType req, int targetVal, int maxSlots,
        bool useDmg, int baseDmg, bool useHeal, int baseHeal, bool useShield, int baseShield)
    {
        AbilitySO ab = ScriptableObject.CreateInstance<AbilitySO>();
        ab.name = name;
        ab.abilityName = name;
        ab.description = desc;
        ab.requirement = req;
        ab.targetValue = targetVal;
        ab.maxDiceSlots = maxSlots;
        ab.useDiceValueAsDamage = useDmg;
        ab.baseDamageAmount = baseDmg;
        ab.useDiceValueAsHeal = useHeal;
        ab.healAmount = baseHeal;
        ab.useDiceValueAsShield = useShield;
        ab.shieldAmount = baseShield;
        return ab;
    }

    public void SyncEquippedRouletteSize()
    {
        if (allAbilitiesCatalog.Count == 0) return;
        if (ownedAbilities.Count == 0)
        {
            InitializeStarterInventory();
        RelicManager.Instance?.ClearActiveRelics();
            return;
        }

        int maxAllowedSegments = Mathf.Min(10, ownedAbilities.Count);
        rouletteSegmentCount = Mathf.Clamp(rouletteSegmentCount, Mathf.Min(4, maxAllowedSegments), maxAllowedSegments);

        // Limpiar índices inválidos o duplicados para garantizar que cada carta/habilidad es única en la ruleta
        HashSet<int> used = new HashSet<int>();
        for (int i = equippedInventoryIndices.Count - 1; i >= 0; i--)
        {
            int idx = equippedInventoryIndices[i];
            if (idx < 0 || idx >= ownedAbilities.Count || ownedAbilities[idx] == null || !used.Add(idx))
            {
                equippedInventoryIndices.RemoveAt(i);
            }
        }

        while (equippedInventoryIndices.Count < rouletteSegmentCount)
        {
            int freeIdx = -1;
            for (int i = 0; i < ownedAbilities.Count; i++)
            {
                if (!used.Contains(i) && ownedAbilities[i] != null)
                {
                    freeIdx = i;
                    break;
                }
            }
            if (freeIdx < 0) break;
            equippedInventoryIndices.Add(freeIdx);
            used.Add(freeIdx);
        }

        while (equippedInventoryIndices.Count > rouletteSegmentCount)
        {
            equippedInventoryIndices.RemoveAt(equippedInventoryIndices.Count - 1);
        }

        equippedRouletteAbilities.Clear();
        foreach (int idx in equippedInventoryIndices)
        {
            equippedRouletteAbilities.Add(ownedAbilities[idx]);
        }
    }

    public void InitializeStarterInventory()
    {
        ownedAbilities.Clear();
        equippedInventoryIndices.Clear();
        equippedRouletteAbilities.Clear();

        AbilitySO baseAttack = allAbilitiesCatalog.Find(a => a != null &&
            (a.abilityName.Contains("Ataque Base") || a.name.Contains("BaseAttack")));
        if (baseAttack == null && allAbilitiesCatalog.Count > 0) baseAttack = allAbilitiesCatalog[0];

        AbilitySO shieldAbility = allAbilitiesCatalog.Find(a => a != null &&
            (a.abilityName.Contains("Escudo") || a.name.Contains("Escudo")));
        if (shieldAbility == null && allAbilitiesCatalog.Count > 0) shieldAbility = allAbilitiesCatalog[0];

        // El jugador empieza con 4 segmentos: 3 de ataque básico y 1 de escudo (siempre clones en memoria)
        for (int i = 0; i < 3; i++)
        {
            if (baseAttack != null) ownedAbilities.Add(baseAttack.CreateRuntimeClone());
        }
        if (shieldAbility != null) ownedAbilities.Add(shieldAbility.CreateRuntimeClone());

        rouletteSegmentCount = 4;
        for (int i = 0; i < ownedAbilities.Count; i++)
        {
            equippedInventoryIndices.Add(i);
        }

        SyncEquippedRouletteSize();
    }

    public List<AbilitySO> GetUpgradeableAbilities()
    {
        List<AbilitySO> list = new List<AbilitySO>();
        foreach (AbilitySO ab in ownedAbilities)
        {
            if (ab != null && !ab.isUpgraded)
            {
                list.Add(ab);
            }
        }
        return list;
    }

    /// <summary>
    /// Mejora una habilidad del inventario/ruleta en tiempo de ejecución sin modificar el asset en disco.
    /// </summary>
    public bool UpgradeAbility(AbilitySO targetAbility)
    {
        if (targetAbility == null) return false;

        int invIdx = ownedAbilities.IndexOf(targetAbility);
        if (invIdx < 0)
        {
            invIdx = ownedAbilities.FindIndex(a => a != null && !a.isUpgraded && a.GetBaseAbilityName() == targetAbility.GetBaseAbilityName());
        }

        if (invIdx >= 0)
        {
            AbilitySO runtimeInstance = ownedAbilities[invIdx];
#if UNITY_EDITOR
            if (UnityEditor.AssetDatabase.Contains(runtimeInstance))
            {
                runtimeInstance = runtimeInstance.CreateRuntimeClone();
                ownedAbilities[invIdx] = runtimeInstance;
            }
#endif
            if (!runtimeInstance.ApplyUpgrade()) return false;
            targetAbility = runtimeInstance;
        }
        else
        {
            if (!targetAbility.ApplyUpgrade()) return false;
        }

        SyncEquippedRouletteSize();
        RouletteManager rm = FindFirstObjectByType<RouletteManager>();
        if (rm != null)
        {
            rm.playerDeck = new List<AbilitySO>(equippedRouletteAbilities);
            rm.PopulateSlicesFromDeck();
        }

        SaveRun();
        Debug.Log($"[UpgradeSystem] Habilidad mejorada a: {targetAbility.abilityName}");
        return true;
    }

    public AbilitySO UpgradeRandomAbility()
    {
        List<AbilitySO> candidates = GetUpgradeableAbilities();
        if (candidates.Count == 0) return null;

        AbilitySO chosen = candidates[UnityEngine.Random.Range(0, candidates.Count)];
        return UpgradeAbility(chosen) ? chosen : null;
    }

    /// <summary>
    /// Elimina una habilidad del inventario/ruleta manteniendo siempre un mínimo de 4 segmentos.
    /// </summary>
    public bool RemoveAbilityFromInventory(AbilitySO targetAbility)
    {
        if (targetAbility == null || ownedAbilities.Count <= 4) return false;

        int invIdx = ownedAbilities.IndexOf(targetAbility);
        if (invIdx < 0) return false;

        ownedAbilities.RemoveAt(invIdx);
        for (int i = equippedInventoryIndices.Count - 1; i >= 0; i--)
        {
            if (equippedInventoryIndices[i] == invIdx)
            {
                equippedInventoryIndices.RemoveAt(i);
            }
            else if (equippedInventoryIndices[i] > invIdx)
            {
                equippedInventoryIndices[i]--;
            }
        }

        rouletteSegmentCount = Mathf.Clamp(rouletteSegmentCount, 4, Mathf.Min(10, ownedAbilities.Count));
        SyncEquippedRouletteSize();
        SaveRun();
        return true;
    }

    public List<int> GetUnequippedInventoryIndices()
    {
        HashSet<int> equippedSet = new HashSet<int>(equippedInventoryIndices);
        List<int> unequipped = new List<int>();
        for (int i = 0; i < ownedAbilities.Count; i++)
        {
            if (!equippedSet.Contains(i) && ownedAbilities[i] != null)
            {
                unequipped.Add(i);
            }
        }
        return unequipped;
    }

    public bool SwapSegmentWithNextUnequipped(int segmentIndex)
    {
        if (segmentIndex < 0 || segmentIndex >= equippedInventoryIndices.Count) return false;
        List<int> unequipped = GetUnequippedInventoryIndices();
        if (unequipped.Count == 0) return false;

        int currentInvIdx = equippedInventoryIndices[segmentIndex];
        int chosenInvIdx = unequipped[0];
        foreach (int candidate in unequipped)
        {
            if (candidate > currentInvIdx)
            {
                chosenInvIdx = candidate;
                break;
            }
        }

        equippedInventoryIndices[segmentIndex] = chosenInvIdx;
        SyncEquippedRouletteSize();
        return true;
    }

    public void GenerateAbilityRewardChoices(int count = 3)
    {
        InitializeCatalogsIfNeeded();
        currentRewardChoices.Clear();

        List<AbilitySO> pool = allAbilitiesCatalog.FindAll(a => a != null);
        if (pool.Count == 0) return;

        // Barajamos una copia para ofrecer 3 habilidades distintas al azar
        for (int i = 0; i < pool.Count; i++)
        {
            int swapIdx = UnityEngine.Random.Range(i, pool.Count);
            (pool[i], pool[swapIdx]) = (pool[swapIdx], pool[i]);
        }

        int finalCount = Mathf.Min(count, pool.Count);
        for (int i = 0; i < finalCount; i++)
        {
            currentRewardChoices.Add(pool[i]);
        }

        hasPendingAbilityReward = currentRewardChoices.Count > 0;
    }

    public void ClaimAbilityReward(AbilitySO chosenAbility, bool expandSegmentIfPossible)
    {
        if (chosenAbility != null)
        {
            AbilitySO runtimeClone = chosenAbility.CreateRuntimeClone();
            ownedAbilities.Add(runtimeClone);
            int newIndex = ownedAbilities.Count - 1;

            if (expandSegmentIfPossible && rouletteSegmentCount < 10 && rouletteSegmentCount < ownedAbilities.Count)
            {
                rouletteSegmentCount++;
                equippedInventoryIndices.Add(newIndex);
            }
        }

        hasPendingAbilityReward = false;
        currentRewardChoices.Clear();
        SyncEquippedRouletteSize();
        SaveRun();
    }

    public void StartNewRun()
    {
        InitializeCatalogsIfNeeded();
        currentFloor = 1;
        totalFloors = TotalDungeonFloors;
        currentRoom = 1;
        combatsCompleted = 0;
        maxRooms = normalCombatsBeforeBoss + 1; // 5 salas + 1 Jefe por cada uno de los 3 Pisos
        playerMaxHealth = 100;
        playerCurrentHealth = 100;
        gold = 30;
        hasPendingAbilityReward = false;
        isCurrentEncounterElite = false;
        currentRewardChoices.Clear();
        ShowEpilogueOnMenu = false;
        currentEncounterEnemy = null;

        InitializeStarterInventory();
        RelicManager.Instance?.ClearActiveRelics();

        // Resetear dados consumibles iniciales
        for (int i = 0; i < consumableDiceCatalog.Count; i++)
        {
            ConsumableDiceEntry entry = consumableDiceCatalog[i];
            entry.count = entry.diceData != null ? entry.diceData.startingCount : 0;
        }

        OnNewRunStartedCallback?.Invoke();
        SelectEncounterEnemy(forceReselect: true);
        SaveRun();
    }

    public void PrepareQuickCombat()
    {
        InitializeCatalogsIfNeeded();
        currentFloor = Mathf.Clamp(currentFloor, 1, TotalDungeonFloors);
        isCurrentEncounterElite = false;
        currentEncounterEnemy = null;
        SelectEnemyForNode(isBoss: false, isElite: false);
    }

    public void OnCombatVictory(int remainingPlayerHp)
    {
        playerCurrentHealth = Mathf.Clamp(remainingPlayerHp, 1, playerMaxHealth);
        bool wasBossEncounter = currentEncounterEnemy != null && currentEncounterEnemy.enemyType == EnemyType.Boss;
        bool wasEliteEncounter = (isCurrentEncounterElite || (currentEncounterEnemy != null && currentEncounterEnemy.enemyType == EnemyType.Elite)) && !wasBossEncounter;

        int goldReward = 25 + (currentRoom * 8) + ((currentFloor - 1) * 10) + (wasEliteEncounter ? 20 : 0) + (wasBossEncounter ? 35 : 0);
        gold += goldReward;

        isCurrentEncounterElite = false;
        combatsCompleted++;

        if (wasEliteEncounter)
        {
            RelicManager.Instance?.RewardBossRelic(includeBossRarity: false);
        }

        OnCombatNodeCompletedCallback?.Invoke();

        if (wasBossEncounter)
        {
            RelicManager.Instance?.RewardBossRelic(includeBossRarity: true);

            if (currentFloor < TotalDungeonFloors)
            {
                // ¡Jefe del Piso derrotado! Avanzamos al siguiente Piso (1 -> 2, 2 -> 3)
                currentFloor++;
                currentRoom = 1;
                playerCurrentHealth = Mathf.Min(playerMaxHealth, playerCurrentHealth + 15);
                currentEncounterEnemy = null;

                OnFloorAdvancedCallback?.Invoke(currentFloor);
                SelectEnemyForNode(isBoss: false, isElite: false);
                GenerateAbilityRewardChoices(3);
                SaveRun();
                LoadSceneSafe(BuildSceneName, CombatSceneName);
            }
            else
            {
                // ¡Derrotado el Jefe Final del Piso 3 (Rey Goblin Brujo)! Victoria total de la partida
                DeleteSaveFile();
                currentEncounterEnemy = null;
                LastRunEndedInVictory = true;
                ShowEpilogueOnMenu = true;
                LoadSceneSafe(MainMenuSceneName, CombatSceneName);
            }
        }
        else
        {
            currentRoom = Mathf.Min(maxRooms, currentRoom + 1);
            SelectEnemyForNode(isBoss: false, isElite: false);
            GenerateAbilityRewardChoices(3);
            SaveRun();
            LoadSceneSafe(BuildSceneName, CombatSceneName);
        }
    }

    public void OnCombatDefeatPermadeath()
    {
        // Permadeath: borra el guardado y muestra el epílogo de derrota
        DeleteSaveFile();
        LastRunEndedInVictory = false;
        ShowEpilogueOnMenu = true;
        LoadSceneSafe(MainMenuSceneName, CombatSceneName);
    }

    public void LoadSceneSafe(string preferredSceneName, string fallbackSceneName)
    {
        if (Application.CanStreamedLevelBeLoaded(preferredSceneName))
        {
            SceneManager.LoadScene(preferredSceneName);
        }
        else
        {
            SceneManager.LoadScene(fallbackSceneName);
        }
    }

    public bool HasSavedRun()
    {
        return File.Exists(SaveFilePath);
    }

    public void SaveRun()
    {
        try
        {
            LudoGoblinSaveData data = new LudoGoblinSaveData
            {
                currentFloor = currentFloor,
                totalFloors = totalFloors,
                currentRoom = currentRoom,
                maxRooms = maxRooms,
                combatsCompleted = combatsCompleted,
                currentEnemyName = currentEncounterEnemy != null ? currentEncounterEnemy.enemyName : "",
                playerCurrentHealth = playerCurrentHealth,
                playerMaxHealth = playerMaxHealth,
                gold = gold,
                rouletteSegmentCount = rouletteSegmentCount,
                hasPendingAbilityReward = hasPendingAbilityReward,
                isCurrentEncounterElite = isCurrentEncounterElite,
                mapStateJson = SerializeMapStateCallback != null ? SerializeMapStateCallback.Invoke() : ""
            };

            foreach (AbilitySO ab in ownedAbilities)
            {
                data.ownedAbilityNames.Add(ab != null ? ab.GetBaseAbilityName() : "");
                data.ownedAbilityUpgraded.Add(ab != null && ab.isUpgraded);
            }

            data.equippedInventoryIndices.AddRange(equippedInventoryIndices);

            foreach (AbilitySO ab in equippedRouletteAbilities)
            {
                data.equippedAbilityNames.Add(ab != null ? ab.GetBaseAbilityName() : "");
            }

            foreach (ConsumableDiceEntry entry in consumableDiceCatalog)
            {
                data.consumableCounts.Add(entry.count);
            }

            if (RelicManager.Instance != null)
            {
                data.activeRelicIds = RelicManager.Instance.GetActiveRelicIds();
            }

            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(SaveFilePath, json);
            Debug.Log($"[SaveSystem] Partida guardada en Sala {currentRoom} (Oro: {gold}, HP: {playerCurrentHealth}/{playerMaxHealth}).");
        }
        catch (Exception e)
        {
            Debug.LogWarning($"No se pudo guardar la partida: {e.Message}");
        }
    }

    public bool LoadRun()
    {
        if (!HasSavedRun()) return false;

        try
        {
            InitializeCatalogsIfNeeded();
            string json = File.ReadAllText(SaveFilePath);
            LudoGoblinSaveData data = JsonUtility.FromJson<LudoGoblinSaveData>(json);
            if (data == null) return false;

            currentFloor = Mathf.Clamp(data.currentFloor > 0 ? data.currentFloor : 1, 1, TotalDungeonFloors);
            totalFloors = TotalDungeonFloors;
            currentRoom = data.currentRoom;
            maxRooms = data.maxRooms > 0 ? data.maxRooms : normalCombatsBeforeBoss + 1;
            combatsCompleted = data.combatsCompleted;
            playerCurrentHealth = data.playerCurrentHealth;
            playerMaxHealth = data.playerMaxHealth;
            gold = data.gold;
            rouletteSegmentCount = Mathf.Clamp(data.rouletteSegmentCount, 4, 10);
            hasPendingAbilityReward = data.hasPendingAbilityReward;
            isCurrentEncounterElite = data.isCurrentEncounterElite;
            if (hasPendingAbilityReward && currentRewardChoices.Count == 0)
            {
                GenerateAbilityRewardChoices(3);
            }

            DeserializeMapStateCallback?.Invoke(data.mapStateJson);

            currentEncounterEnemy = !string.IsNullOrEmpty(data.currentEnemyName)
                ? allEnemiesCatalog.Find(e => e != null && e.enemyName == data.currentEnemyName)
                : null;
            if (currentEncounterEnemy == null)
            {
                SelectEncounterEnemy(forceReselect: true);
            }

            ownedAbilities.Clear();
            equippedInventoryIndices.Clear();
            if (data.ownedAbilityNames != null && data.ownedAbilityNames.Count > 0)
            {
                for (int i = 0; i < data.ownedAbilityNames.Count; i++)
                {
                    string abName = data.ownedAbilityNames[i];
                    string cleanName = abName != null && abName.EndsWith("+") ? abName.Substring(0, abName.Length - 1).TrimEnd() : abName;
                    AbilitySO match = allAbilitiesCatalog.Find(a => a != null && (a.GetBaseAbilityName() == cleanName || a.abilityName == cleanName));
                    if (match != null)
                    {
                        AbilitySO clone = match.CreateRuntimeClone();
                        bool wasUpgraded = (data.ownedAbilityUpgraded != null && i < data.ownedAbilityUpgraded.Count && data.ownedAbilityUpgraded[i])
                                           || (abName != null && abName.EndsWith("+"));
                        if (wasUpgraded)
                        {
                            clone.ApplyUpgrade();
                        }
                        ownedAbilities.Add(clone);
                    }
                }
                if (data.equippedInventoryIndices != null)
                {
                    equippedInventoryIndices.AddRange(data.equippedInventoryIndices);
                }
            }
            else
            {
                // Compatibilidad con guardados anteriores
                foreach (string abName in data.equippedAbilityNames)
                {
                    string cleanName = abName != null && abName.EndsWith("+") ? abName.Substring(0, abName.Length - 1).TrimEnd() : abName;
                    AbilitySO match = allAbilitiesCatalog.Find(a => a != null && (a.GetBaseAbilityName() == cleanName || a.abilityName == cleanName));
                    if (match != null)
                    {
                        AbilitySO clone = match.CreateRuntimeClone();
                        if (abName != null && abName.EndsWith("+")) clone.ApplyUpgrade();
                        ownedAbilities.Add(clone);
                        equippedInventoryIndices.Add(ownedAbilities.Count - 1);
                    }
                }
            }
            SyncEquippedRouletteSize();

            for (int i = 0; i < consumableDiceCatalog.Count && i < data.consumableCounts.Count; i++)
            {
                consumableDiceCatalog[i].count = data.consumableCounts[i];
            }

            if (RelicManager.Instance != null)
            {
                RelicManager.Instance.LoadActiveRelicsByIds(data.activeRelicIds);
            }

            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Error al cargar partida: {e.Message}");
            return false;
        }
    }

    public void DeleteSaveFile()
    {
        if (File.Exists(SaveFilePath))
        {
            File.Delete(SaveFilePath);
            Debug.Log("[SaveSystem] Guardado eliminado (Permadeath / Fin de Run).");
        }
    }
}
