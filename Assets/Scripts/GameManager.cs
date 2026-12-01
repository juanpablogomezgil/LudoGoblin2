using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public class ConsumableDiceEntry
{
    public string id;
    public string displayName;
    public string description;
    public int sides; // 0 = valor fijo
    public int fixedValue;
    public SpecialDiceBonusType bonusType;
    public int price;
    public int count;
}

[Serializable]
public class LudoGoblinSaveData
{
    public int currentRoom = 1;
    public int maxRooms = 6; // Salas 1-5 esbirros normales, Sala 6 Jefe (Tras 5 combates)
    public int combatsCompleted = 0;
    public string currentEnemyName = "";
    public int playerCurrentHealth = 100;
    public int playerMaxHealth = 100;
    public int gold = 30;
    public int rouletteSegmentCount = 8;
    public List<string> equippedAbilityNames = new List<string>();
    public List<int> consumableCounts = new List<int>();
}

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public const string MainMenuSceneName = "MainMenuScene";
    public const string BuildSceneName = "BuildScene";
    public const string CombatSceneName = "SampleScene";

    [Header("Estado de la Run (Roguelike)")]
    public int currentRoom = 1;
    public int maxRooms = 6;
    public int combatsCompleted = 0;
    public int normalCombatsBeforeBoss = 5;
    public int playerCurrentHealth = 100;
    public int playerMaxHealth = 100;
    public int gold = 30;
    [Range(4, 10)] public int rouletteSegmentCount = 8;

    [Header("Catálogo y Build de Habilidades")]
    public List<AbilitySO> allAbilitiesCatalog = new List<AbilitySO>();
    public List<AbilitySO> equippedRouletteAbilities = new List<AbilitySO>();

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
            consumableDiceCatalog = new List<ConsumableDiceEntry>
            {
                new ConsumableDiceEntry
                {
                    id = "iron_basic",
                    displayName = "Dado de Hierro",
                    description = "Genera 1d6 y otorga el valor salido como Armadura al usarse.",
                    sides = 6,
                    fixedValue = 0,
                    bonusType = SpecialDiceBonusType.IronArmor,
                    price = 15,
                    count = 1
                },
                new ConsumableDiceEntry
                {
                    id = "iron_master",
                    displayName = "Dado Hierro Maestro",
                    description = "Genera 1d20 y otorga el valor salido como Armadura al usarse.",
                    sides = 20,
                    fixedValue = 0,
                    bonusType = SpecialDiceBonusType.IronArmor,
                    price = 35,
                    count = 0
                },
                new ConsumableDiceEntry
                {
                    id = "heal_basic",
                    displayName = "Dado Curación Básico",
                    description = "Genera un dado de valor 1 que cura al jugador al usarse.",
                    sides = 0,
                    fixedValue = 1,
                    bonusType = SpecialDiceBonusType.HealBasic,
                    price = 12,
                    count = 1
                },
                new ConsumableDiceEntry
                {
                    id = "heal_superior",
                    displayName = "Dado Curación Superior",
                    description = "Genera 1d12, cura el valor salido y elimina efectos negativos.",
                    sides = 12,
                    fixedValue = 0,
                    bonusType = SpecialDiceBonusType.HealSuperiorCleanse,
                    price = 30,
                    count = 0
                },
                new ConsumableDiceEntry
                {
                    id = "poison_basic",
                    displayName = "Dado Veneno Básico",
                    description = "Genera un dado de valor 3 que envenena al enemigo al usarse.",
                    sides = 0,
                    fixedValue = 3,
                    bonusType = SpecialDiceBonusType.PoisonEnemy,
                    price = 15,
                    count = 1
                },
                new ConsumableDiceEntry
                {
                    id = "poison_superior",
                    displayName = "Dado Veneno Superior",
                    description = "Genera 1d12 y envenena al enemigo con el valor que ha salido.",
                    sides = 12,
                    fixedValue = 0,
                    bonusType = SpecialDiceBonusType.PoisonEnemy,
                    price = 32,
                    count = 0
                }
            };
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

        // Respaldo en runtime si todavía no existen assets en la carpeta
        if (!allEnemiesCatalog.Exists(e => e != null && e.enemyType == EnemyType.Normal))
        {
            allEnemiesCatalog.Add(CreateRuntimeEnemy("Esbirro Goblin", EnemyType.Normal, 24, 0, new List<EnemyAction>
            {
                new EnemyAction { actionName = "Tajada de Daga", actionType = EnemyActionType.Attack, value = 6, weight = 65 },
                new EnemyAction { actionName = "Guardia Cobarde", actionType = EnemyActionType.Defend, value = 5, weight = 25 },
                new EnemyAction { actionName = "Dardo Sucio", actionType = EnemyActionType.Poison, value = 2, poisonStacks = 2, weight = 10 }
            }));

            allEnemiesCatalog.Add(CreateRuntimeEnemy("Guardia del Casino", EnemyType.Normal, 32, 4, new List<EnemyAction>
            {
                new EnemyAction { actionName = "Porrazo de Ficha", actionType = EnemyActionType.Attack, value = 8, weight = 55 },
                new EnemyAction { actionName = "Escudo de Latón", actionType = EnemyActionType.Defend, value = 7, weight = 35 },
                new EnemyAction { actionName = "Golpe Aturdidor", actionType = EnemyActionType.Attack, value = 5, weight = 10 }
            }));

            allEnemiesCatalog.Add(CreateRuntimeEnemy("Chamán Goblin", EnemyType.Normal, 28, 0, new List<EnemyAction>
            {
                new EnemyAction { actionName = "Maldición Tóxica", actionType = EnemyActionType.Poison, value = 4, poisonStacks = 4, weight = 45 },
                new EnemyAction { actionName = "Rayo de Azar", actionType = EnemyActionType.Attack, value = 7, weight = 35 },
                new EnemyAction { actionName = "Velo Arcano", actionType = EnemyActionType.Defend, value = 6, weight = 20 }
            }));
        }

        if (!allEnemiesCatalog.Exists(e => e != null && e.enemyType == EnemyType.Boss))
        {
            allEnemiesCatalog.Add(CreateRuntimeEnemy("Rey Goblin Brujo", EnemyType.Boss, 70, 6, new List<EnemyAction>
            {
                new EnemyAction { actionName = "Cetro del Destino", actionType = EnemyActionType.Attack, value = 12, weight = 45 },
                new EnemyAction { actionName = "Poción de Bancarrota", actionType = EnemyActionType.AttackAndPoison, value = 8, poisonStacks = 4, weight = 30 },
                new EnemyAction { actionName = "Bóveda Blindada", actionType = EnemyActionType.Defend, value = 10, weight = 25 }
            }));
        }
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
        return enemy;
    }

    public bool IsBossCombat()
    {
        return combatsCompleted >= normalCombatsBeforeBoss;
    }

    public EnemySO SelectEncounterEnemy(bool forceReselect = false)
    {
        InitializeCatalogsIfNeeded();

        if (!forceReselect && currentEncounterEnemy != null)
        {
            return currentEncounterEnemy;
        }

        bool bossEncounter = IsBossCombat();
        EnemyType targetType = bossEncounter ? EnemyType.Boss : EnemyType.Normal;

        List<EnemySO> pool = allEnemiesCatalog.FindAll(e => e != null && e.enemyType == targetType);
        if (pool.Count == 0)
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
        Debug.Log($"[GameManager] Enemigo seleccionado ({(bossEncounter ? "BOSS" : "Normal")} - Combates completados: {combatsCompleted}): {currentEncounterEnemy.enemyName}");
        return currentEncounterEnemy;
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
    }

    private void EnsureAbilityInCatalog(
        string name, string desc, Sprite fallbackIcon,
        RequirementType req, int targetVal, int maxSlots,
        bool useDmg, int baseDmg, bool useHeal, int baseHeal, bool useShield, int baseShield,
        List<StatusEffect> effects)
    {
        if (allAbilitiesCatalog.Exists(a => a != null && (a.abilityName == name || a.name == name)))
        {
            return;
        }

        AbilitySO ab = CreateAbility(name, desc, req, targetVal, maxSlots, useDmg, baseDmg, useHeal, baseHeal, useShield, baseShield);
        ab.icon = fallbackIcon;
        if (effects != null)
        {
            ab.statusEffects.AddRange(effects);
        }
        allAbilitiesCatalog.Add(ab);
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
        rouletteSegmentCount = Mathf.Clamp(rouletteSegmentCount, 4, 10);
        if (allAbilitiesCatalog.Count == 0) return;

        while (equippedRouletteAbilities.Count < rouletteSegmentCount)
        {
            AbilitySO nextAb = allAbilitiesCatalog[equippedRouletteAbilities.Count % allAbilitiesCatalog.Count];
            equippedRouletteAbilities.Add(nextAb);
        }

        while (equippedRouletteAbilities.Count > rouletteSegmentCount)
        {
            equippedRouletteAbilities.RemoveAt(equippedRouletteAbilities.Count - 1);
        }
    }

    public void StartNewRun()
    {
        InitializeCatalogsIfNeeded();
        currentRoom = 1;
        combatsCompleted = 0;
        maxRooms = normalCombatsBeforeBoss + 1; // 5 combates normales + 1 Jefe
        playerMaxHealth = 100;
        playerCurrentHealth = 100;
        gold = 30;
        rouletteSegmentCount = 8;
        ShowEpilogueOnMenu = false;
        currentEncounterEnemy = null;

        equippedRouletteAbilities.Clear();
        SyncEquippedRouletteSize();

        // Resetear dados consumibles iniciales
        for (int i = 0; i < consumableDiceCatalog.Count; i++)
        {
            consumableDiceCatalog[i].count = (i == 0 || i == 2 || i == 4) ? 1 : 0;
        }

        SelectEncounterEnemy(forceReselect: true);
        SaveRun();
    }

    public void PrepareQuickCombat()
    {
        InitializeCatalogsIfNeeded();
        currentEncounterEnemy = null;
        SelectEncounterEnemy(forceReselect: true);
    }

    public void OnCombatVictory(int remainingPlayerHp)
    {
        playerCurrentHealth = Mathf.Clamp(remainingPlayerHp, 1, playerMaxHealth);
        int goldReward = 25 + (currentRoom * 10);
        gold += goldReward;

        bool wasBossEncounter = currentEncounterEnemy != null && currentEncounterEnemy.enemyType == EnemyType.Boss;
        combatsCompleted++;

        if (wasBossEncounter || combatsCompleted > normalCombatsBeforeBoss || currentRoom >= maxRooms)
        {
            // ¡Derrotado el Boss tras los 5 combates! Victoria de la partida
            DeleteSaveFile();
            currentEncounterEnemy = null;
            LastRunEndedInVictory = true;
            ShowEpilogueOnMenu = true;
            LoadSceneSafe(MainMenuSceneName, CombatSceneName);
        }
        else
        {
            currentRoom++;
            SelectEncounterEnemy(forceReselect: true);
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
                currentRoom = currentRoom,
                maxRooms = maxRooms,
                combatsCompleted = combatsCompleted,
                currentEnemyName = currentEncounterEnemy != null ? currentEncounterEnemy.enemyName : "",
                playerCurrentHealth = playerCurrentHealth,
                playerMaxHealth = playerMaxHealth,
                gold = gold,
                rouletteSegmentCount = rouletteSegmentCount
            };

            foreach (AbilitySO ab in equippedRouletteAbilities)
            {
                data.equippedAbilityNames.Add(ab != null ? ab.abilityName : "");
            }

            foreach (ConsumableDiceEntry entry in consumableDiceCatalog)
            {
                data.consumableCounts.Add(entry.count);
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

            currentRoom = data.currentRoom;
            maxRooms = data.maxRooms > 0 ? data.maxRooms : normalCombatsBeforeBoss + 1;
            combatsCompleted = data.combatsCompleted;
            playerCurrentHealth = data.playerCurrentHealth;
            playerMaxHealth = data.playerMaxHealth;
            gold = data.gold;
            rouletteSegmentCount = Mathf.Clamp(data.rouletteSegmentCount, 4, 10);

            currentEncounterEnemy = !string.IsNullOrEmpty(data.currentEnemyName)
                ? allEnemiesCatalog.Find(e => e != null && e.enemyName == data.currentEnemyName)
                : null;
            if (currentEncounterEnemy == null)
            {
                SelectEncounterEnemy(forceReselect: true);
            }

            equippedRouletteAbilities.Clear();
            foreach (string abName in data.equippedAbilityNames)
            {
                AbilitySO match = allAbilitiesCatalog.Find(a => a.abilityName == abName);
                if (match != null) equippedRouletteAbilities.Add(match);
            }
            SyncEquippedRouletteSize();

            for (int i = 0; i < consumableDiceCatalog.Count && i < data.consumableCounts.Count; i++)
            {
                consumableDiceCatalog[i].count = data.consumableCounts[i];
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
