#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class LudoGoblinProjectSetup
{
    private const string MainMenuScenePath = "Assets/Scenes/MainMenuScene.unity";
    private const string BuildScenePath = "Assets/Scenes/BuildScene.unity";
    private const string CombatScenePath = "Assets/Scenes/SampleScene.unity";

    static LudoGoblinProjectSetup()
    {
        EditorApplication.delayCall += EnsureProjectConfiguredAutomatically;
    }

    private static void EnsureProjectConfiguredAutomatically()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        bool needsSceneSetup = !File.Exists(MainMenuScenePath) || !File.Exists(BuildScenePath);
        if (needsSceneSetup)
        {
            SetupAllScenesAndAssets();
        }
        else
        {
            CreateDefaultAbilityAssets();
            CreateDefaultConsumableDiceAssets();
            CreateDefaultRelicAssets();
            SyncEnemyAssetsToResourcesFolder();
            SyncConsumableDiceAssetsToResourcesFolder();
            SyncRelicAssetsToResourcesFolder();
            EnsureBuildSettingsRegistered();
        }
    }

    [MenuItem("LudoGoblin/Configurar Escenas y Datos del GDD")]
    public static void SetupAllScenesAndAssets()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("Sal del modo Play antes de configurar las escenas.");
            return;
        }

        CreateDefaultAbilityAssets();
        CreateDefaultConsumableDiceAssets();
        CreateDefaultRelicAssets();
        SyncEnemyAssetsToResourcesFolder();
        SyncConsumableDiceAssetsToResourcesFolder();
        SyncRelicAssetsToResourcesFolder();
        EnsureAudioManagerPrefabExists();

        string previousScenePath = SceneManager.GetActiveScene().path;

        if (!File.Exists(MainMenuScenePath))
        {
            Scene menuScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            GameObject ctrl = new GameObject("MainMenuController");
            ctrl.AddComponent<MainMenuController>();
            EditorSceneManager.SaveScene(menuScene, MainMenuScenePath);
            Debug.Log($"[LudoGoblin] Escena creada: {MainMenuScenePath}");
        }

        if (!File.Exists(BuildScenePath))
        {
            Scene buildScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            GameObject ctrl = new GameObject("BuildScreenController");
            ctrl.AddComponent<BuildScreenController>();
            EditorSceneManager.SaveScene(buildScene, BuildScenePath);
            Debug.Log($"[LudoGoblin] Escena creada: {BuildScenePath}");
        }

        EnsureBuildSettingsRegistered();

        if (!string.IsNullOrEmpty(previousScenePath) && File.Exists(previousScenePath))
        {
            EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
        }
        else if (File.Exists(CombatScenePath))
        {
            EditorSceneManager.OpenScene(CombatScenePath, OpenSceneMode.Single);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[LudoGoblin] Proyecto configurado con éxito (MainMenuScene, BuildScene, SampleScene y Habilidades del GDD).");
    }

    private static void EnsureBuildSettingsRegistered()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();

        if (File.Exists(MainMenuScenePath))
            scenes.Add(new EditorBuildSettingsScene(MainMenuScenePath, true));
        if (File.Exists(BuildScenePath))
            scenes.Add(new EditorBuildSettingsScene(BuildScenePath, true));
        if (File.Exists(CombatScenePath))
            scenes.Add(new EditorBuildSettingsScene(CombatScenePath, true));

        if (scenes.Count > 0)
        {
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }

    private static void CreateDefaultAbilityAssets()
    {
        string folder = "Assets/Scripts/Abilities";
        if (!AssetDatabase.IsValidFolder(folder)) return;

        AbilitySO baseAttack = AssetDatabase.LoadAssetAtPath<AbilitySO>($"{folder}/BaseAttack.asset");
        Sprite defaultIcon = baseAttack != null ? baseAttack.icon : null;

        CreateOrUpdateAbilityAsset($"{folder}/EscudoFerreo.asset", "Escudo Férreo",
            "Otorga Escudo igual a la suma de dados + 3.", defaultIcon,
            RequirementType.MinimumValue, 4, 2, false, 0, false, 0, true, 3, null);

        CreateOrUpdateAbilityAsset($"{folder}/CuracionArcana.asset", "Curación Arcana",
            "Recupera HP igual al dado + 3.", defaultIcon,
            RequirementType.MinimumValue, 3, 1, false, 0, true, 3, false, 0, null);

        CreateOrUpdateAbilityAsset($"{folder}/DagaVenenosa.asset", "Daga Venenosa",
            "Inflige 3 de daño y aplica 3 cargas de Veneno.", defaultIcon,
            RequirementType.MaximumValue, 4, 1, false, 3, false, 0, false, 0,
            new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Poison, durationOrStacks = 3 } });

        CreateOrUpdateAbilityAsset($"{folder}/BolaDeFuego.asset", "Bola de Fuego",
            "Inflige 6 + suma de dados y aplica 2 cargas de Vulnerabilidad.", defaultIcon,
            RequirementType.MinimumValue, 9, 2, true, 6, false, 0, false, 0,
            new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Vulnerability, durationOrStacks = 2 } });

        CreateOrUpdateAbilityAsset($"{folder}/ApuestaLetal.asset", "Apuesta Letal",
            "Si la suma es exactamente 7, inflige 16 de daño y Debilidad.", defaultIcon,
            RequirementType.SumExactly, 7, 2, false, 16, false, 0, false, 0,
            new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Weakness, durationOrStacks = 2 } });

        CreateOrUpdateAbilityAsset($"{folder}/MartilloDeCasino.asset", "Martillo de Casino",
            "Si sacas un 6 exacto, inflige 8 de daño y Aturde 1 turno.", defaultIcon,
            RequirementType.ExactValue, 6, 1, false, 8, false, 0, false, 0,
            new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Stun, durationOrStacks = 1 } });

        SyncAbilityAssetsToResourcesFolder(folder);
    }

    private static void SyncAbilityAssetsToResourcesFolder(string sourceFolder)
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }
        string targetFolder = "Assets/Resources/Abilities";
        if (!AssetDatabase.IsValidFolder(targetFolder))
        {
            AssetDatabase.CreateFolder("Assets/Resources", "Abilities");
        }

        string[] guids = AssetDatabase.FindAssets("t:AbilitySO", new[] { sourceFolder });
        foreach (string guid in guids)
        {
            string srcPath = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(srcPath)) continue;

            string fileName = Path.GetFileName(srcPath);
            string dstPath = $"{targetFolder}/{fileName}";

            AbilitySO srcAb = AssetDatabase.LoadAssetAtPath<AbilitySO>(srcPath);
            if (srcAb == null) continue;

            if (!File.Exists(dstPath))
            {
                AssetDatabase.CopyAsset(srcPath, dstPath);
            }
            else
            {
                // Sincroniza el icono y datos si el usuario editó el ScriptableObject en Assets/Scripts/Abilities
                AbilitySO dstAb = AssetDatabase.LoadAssetAtPath<AbilitySO>(dstPath);
                if (dstAb != null && dstAb.icon != srcAb.icon && srcAb.icon != null)
                {
                    EditorUtility.CopySerialized(srcAb, dstAb);
                    EditorUtility.SetDirty(dstAb);
                }
            }
        }
    }

    [MenuItem("LudoGoblin/Sincronizar Enemigos a Resources")]
    public static void SyncEnemyAssetsToResourcesFolder()
    {
        string sourceFolder = "Assets/Scripts/Enemies";
        if (!AssetDatabase.IsValidFolder(sourceFolder)) return;

        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }
        string targetFolder = "Assets/Resources/Enemies";
        if (!AssetDatabase.IsValidFolder(targetFolder))
        {
            AssetDatabase.CreateFolder("Assets/Resources", "Enemies");
        }

        string[] guids = AssetDatabase.FindAssets("t:EnemySO", new[] { sourceFolder });
        foreach (string guid in guids)
        {
            string srcPath = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(srcPath)) continue;

            string fileName = Path.GetFileName(srcPath);
            string dstPath = $"{targetFolder}/{fileName}";

            EnemySO srcEnemy = AssetDatabase.LoadAssetAtPath<EnemySO>(srcPath);
            if (srcEnemy == null) continue;

            if (!File.Exists(dstPath))
            {
                AssetDatabase.CopyAsset(srcPath, dstPath);
            }
            else
            {
                EnemySO dstEnemy = AssetDatabase.LoadAssetAtPath<EnemySO>(dstPath);
                if (dstEnemy != null)
                {
                    EditorUtility.CopySerialized(srcEnemy, dstEnemy);
                    EditorUtility.SetDirty(dstEnemy);
                }
            }
        }
    }

    private static void CreateOrUpdateAbilityAsset(
        string assetPath, string abName, string desc, Sprite icon,
        RequirementType req, int targetVal, int maxSlots,
        bool useDmg, int baseDmg, bool useHeal, int baseHeal, bool useShield, int baseShield,
        List<StatusEffect> effects)
    {
        if (File.Exists(assetPath)) return;

        AbilitySO ab = ScriptableObject.CreateInstance<AbilitySO>();
        ab.abilityName = abName;
        ab.description = desc;
        ab.icon = icon;
        ab.requirement = req;
        ab.targetValue = targetVal;
        ab.maxDiceSlots = maxSlots;
        ab.useDiceValueAsDamage = useDmg;
        ab.baseDamageAmount = baseDmg;
        ab.useDiceValueAsHeal = useHeal;
        ab.healAmount = baseHeal;
        ab.useDiceValueAsShield = useShield;
        ab.shieldAmount = baseShield;
        if (effects != null) ab.statusEffects = effects;

        AssetDatabase.CreateAsset(ab, assetPath);
    }

    [MenuItem("LudoGoblin/Crear o Actualizar Prefab de AudioManager")]
    public static void EnsureAudioManagerPrefabExists()
    {
        string resourcesFolder = "Assets/Resources";
        if (!AssetDatabase.IsValidFolder(resourcesFolder))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }

        string prefabPath = $"{resourcesFolder}/AudioManager.prefab";
        if (!File.Exists(prefabPath))
        {
            GameObject tempGo = new GameObject("AudioManager");
            tempGo.AddComponent<AudioManager>();
            PrefabUtility.SaveAsPrefabAsset(tempGo, prefabPath);
            Object.DestroyImmediate(tempGo);
            Debug.Log($"[LudoGoblin] Prefab de AudioManager creado en: {prefabPath}");
        }

        string prefabsFolder = "Assets/Prefabs";
        string secondaryPrefabPath = $"{prefabsFolder}/AudioManager.prefab";
        if (AssetDatabase.IsValidFolder(prefabsFolder) && !File.Exists(secondaryPrefabPath))
        {
            AssetDatabase.CopyAsset(prefabPath, secondaryPrefabPath);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    private static void CreateDefaultConsumableDiceAssets()
    {
        string folder = "Assets/Scripts/ConsumableDice";
        if (!AssetDatabase.IsValidFolder(folder))
        {
            AssetDatabase.CreateFolder("Assets/Scripts", "ConsumableDice");
        }

        CreateConsumableDiceAssetIfMissing($"{folder}/IronDiceBasic.asset", "iron_basic", "Dado de Hierro",
            "Genera 1d6 y otorga el valor salido como Armadura al usarse.",
            false, 6, 0, SpecialDiceBonusType.IronArmor, true, 0, 15, 1);

        CreateConsumableDiceAssetIfMissing($"{folder}/IronDiceMaster.asset", "iron_master", "Dado Hierro Maestro",
            "Genera 1d20 y otorga el valor salido como Armadura al usarse.",
            false, 20, 0, SpecialDiceBonusType.IronArmor, true, 0, 35, 0);

        CreateConsumableDiceAssetIfMissing($"{folder}/HealDiceBasic.asset", "heal_basic", "Dado Curación Básico",
            "Genera un dado de valor 1 que cura al jugador al usarse.",
            true, 6, 1, SpecialDiceBonusType.HealBasic, true, 0, 12, 1);

        CreateConsumableDiceAssetIfMissing($"{folder}/HealDiceSuperior.asset", "heal_superior", "Dado Curación Superior",
            "Genera 1d12, cura el valor salido y elimina efectos negativos.",
            false, 12, 0, SpecialDiceBonusType.HealSuperiorCleanse, true, 0, 30, 0);

        CreateConsumableDiceAssetIfMissing($"{folder}/PoisonDiceBasic.asset", "poison_basic", "Dado Veneno Básico",
            "Genera un dado de valor 3 que envenena al enemigo al usarse.",
            true, 6, 3, SpecialDiceBonusType.PoisonEnemy, true, 0, 15, 1);

        CreateConsumableDiceAssetIfMissing($"{folder}/PoisonDiceSuperior.asset", "poison_superior", "Dado Veneno Superior",
            "Genera 1d12 y envenena al enemigo con el valor que ha salido.",
            false, 12, 0, SpecialDiceBonusType.PoisonEnemy, true, 0, 32, 0);
    }

    private static void CreateConsumableDiceAssetIfMissing(
        string assetPath, string id, string diceName, string desc,
        bool isFixed, int sides, int fixedVal, SpecialDiceBonusType actionType,
        bool useDiceValAsAmount, int actionAmt, int price, int startingCount)
    {
        if (File.Exists(assetPath)) return;

        ConsumableDiceSO dice = ScriptableObject.CreateInstance<ConsumableDiceSO>();
        dice.id = id;
        dice.diceName = diceName;
        dice.description = desc;
        dice.isFixedValue = isFixed;
        dice.diceSides = sides;
        dice.fixedValue = fixedVal;
        dice.actionType = actionType;
        dice.useDiceValueAsActionAmount = useDiceValAsAmount;
        dice.actionAmount = actionAmt;
        dice.price = price;
        dice.startingCount = startingCount;
        AssetDatabase.CreateAsset(dice, assetPath);
    }

    [MenuItem("LudoGoblin/Sincronizar Dados Consumibles a Resources")]
    public static void SyncConsumableDiceAssetsToResourcesFolder()
    {
        string sourceFolder = "Assets/Scripts/ConsumableDice";
        if (!AssetDatabase.IsValidFolder(sourceFolder)) return;

        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }
        string targetFolder = "Assets/Resources/ConsumableDice";
        if (!AssetDatabase.IsValidFolder(targetFolder))
        {
            AssetDatabase.CreateFolder("Assets/Resources", "ConsumableDice");
        }

        string[] guids = AssetDatabase.FindAssets("t:ConsumableDiceSO", new[] { sourceFolder });
        foreach (string guid in guids)
        {
            string srcPath = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(srcPath)) continue;

            string fileName = Path.GetFileName(srcPath);
            string dstPath = $"{targetFolder}/{fileName}";

            ConsumableDiceSO srcDice = AssetDatabase.LoadAssetAtPath<ConsumableDiceSO>(srcPath);
            if (srcDice == null) continue;

            if (!File.Exists(dstPath))
            {
                AssetDatabase.CopyAsset(srcPath, dstPath);
            }
            else
            {
                ConsumableDiceSO dstDice = AssetDatabase.LoadAssetAtPath<ConsumableDiceSO>(dstPath);
                if (dstDice != null)
                {
                    EditorUtility.CopySerialized(srcDice, dstDice);
                    EditorUtility.SetDirty(dstDice);
                }
            }
        }
    }

    private static void CreateDefaultRelicAssets()
    {
        string folder = "Assets/Scripts/Relics";
        if (!AssetDatabase.IsValidFolder(folder))
        {
            AssetDatabase.CreateFolder("Assets/Scripts", "Relics");
        }

        // Comunes (inspiradas en Slay the Spire)
        CreateRelicAssetIfMissing($"{folder}/Relic_Strawberry.asset", "relic_strawberry", "Fresa del Casino",
            "Aumenta la vida máxima de Kael en +10.",
            RelicRarity.Common, RelicTrigger.PassiveDuringTurn, 1, RelicEffectType.IncreaseMaxHealth, 10, 40);

        CreateRelicAssetIfMissing($"{folder}/Relic_Anchor.asset", "relic_anchor", "Ancla del Tahúr",
            "Ganas +6 de Escudo en el Turno 1 de cada combate.",
            RelicRarity.Common, RelicTrigger.OnSpecificTurn, 1, RelicEffectType.GainShield, 6, 40);

        CreateRelicAssetIfMissing($"{folder}/Relic_BagOfMarbles.asset", "relic_bag_of_marbles", "Bolsa de Canicas",
            "Al iniciar el combate, aplica 1 de Vulnerabilidad al enemigo.",
            RelicRarity.Common, RelicTrigger.StartCombat, 1, RelicEffectType.ApplyVulnerabilityToEnemy, 1, 45);

        CreateRelicAssetIfMissing($"{folder}/Relic_BurningBlood.asset", "relic_burning_blood", "Sangre Ardiente",
            "Al iniciar cada combate, Kael recupera +4 HP.",
            RelicRarity.Common, RelicTrigger.StartCombat, 1, RelicEffectType.HealPlayer, 4, 50);

        CreateRelicAssetIfMissing($"{folder}/Relic_TwistedFunnel.asset", "relic_twisted_funnel", "Embudo Tóxico",
            "Al iniciar el combate, aplica 2 cargas de Veneno al enemigo.",
            RelicRarity.Common, RelicTrigger.StartCombat, 1, RelicEffectType.ApplyPoisonToEnemy, 2, 45);

        // Raras
        CreateRelicAssetIfMissing($"{folder}/Relic_Pear.asset", "relic_pear", "Pera Dorada",
            "Aumenta la vida máxima de Kael en +20.",
            RelicRarity.Rare, RelicTrigger.PassiveDuringTurn, 1, RelicEffectType.IncreaseMaxHealth, 20, 70);

        CreateRelicAssetIfMissing($"{folder}/Relic_Orichalcum.asset", "relic_orichalcum", "Orichalcum del Tahúr",
            "Al finalizar tu turno, ganas +2 de Escudo por cada dado sin usar en la mesa.",
            RelicRarity.Rare, RelicTrigger.PlayerTurnEnd, 1, RelicEffectType.ShieldPerUnusedDice, 2, 75);

        CreateRelicAssetIfMissing($"{folder}/Relic_BagOfPreparation.asset", "relic_bag_of_preparation", "Bolsa de Preparación",
            "Obtienes +1 dado adicional en tu Dadopool cada turno.",
            RelicRarity.Rare, RelicTrigger.PassiveDuringTurn, 1, RelicEffectType.BonusDicePool, 1, 85);

        CreateRelicAssetIfMissing($"{folder}/Relic_HornCleat.asset", "relic_horn_cleat", "Cornamusa de Hierro",
            "Ganas +10 de Escudo al inicio del Turno 2 de cada combate.",
            RelicRarity.Rare, RelicTrigger.OnSpecificTurn, 2, RelicEffectType.GainShield, 10, 70);

        // Jefe (Boss)
        CreateRelicAssetIfMissing($"{folder}/Relic_LoadedWheel.asset", "relic_loaded_wheel", "Ruleta del Rey Goblin",
            "Otorga +1 giro adicional de ruleta por turno para re-tirar tu habilidad.",
            RelicRarity.Boss, RelicTrigger.PassiveDuringTurn, 1, RelicEffectType.BonusRouletteSpins, 1, 110);

        CreateRelicAssetIfMissing($"{folder}/Relic_CursedDiceSet.asset", "relic_cursed_dice_set", "Juego de Dados Malditos",
            "Obtienes +2 dados adicionales en tu Dadopool cada turno.",
            RelicRarity.Boss, RelicTrigger.PassiveDuringTurn, 1, RelicEffectType.BonusDicePool, 2, 130);

        CreateRelicAssetIfMissing($"{folder}/Relic_EmeraldCrown.asset", "relic_emerald_crown", "Corona de Esmeralda",
            "Al inicio de cada turno de Kael, ganas +4 de Escudo automáticamente.",
            RelicRarity.Boss, RelicTrigger.PlayerTurnStart, 1, RelicEffectType.GainShield, 4, 120);
    }

    private static void CreateRelicAssetIfMissing(
        string assetPath, string id, string relicName, string desc,
        RelicRarity rarity, RelicTrigger trigger, int targetTurn,
        RelicEffectType effectType, int effectValue, int shopPrice)
    {
        if (File.Exists(assetPath)) return;

        RelicSO relic = ScriptableObject.CreateInstance<RelicSO>();
        relic.id = id;
        relic.relicName = relicName;
        relic.description = desc;
        relic.rarity = rarity;
        relic.trigger = trigger;
        relic.targetTurn = targetTurn;
        relic.effectType = effectType;
        relic.effectValue = effectValue;
        relic.shopPrice = shopPrice;
        AssetDatabase.CreateAsset(relic, assetPath);
    }

    [MenuItem("LudoGoblin/Sincronizar Reliquias a Resources")]
    public static void SyncRelicAssetsToResourcesFolder()
    {
        string sourceFolder = "Assets/Scripts/Relics";
        if (!AssetDatabase.IsValidFolder(sourceFolder)) return;

        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }
        string targetFolder = "Assets/Resources/Relics";
        if (!AssetDatabase.IsValidFolder(targetFolder))
        {
            AssetDatabase.CreateFolder("Assets/Resources", "Relics");
        }

        string[] guids = AssetDatabase.FindAssets("t:RelicSO", new[] { sourceFolder });
        foreach (string guid in guids)
        {
            string srcPath = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(srcPath)) continue;

            string fileName = Path.GetFileName(srcPath);
            string dstPath = $"{targetFolder}/{fileName}";

            RelicSO srcRelic = AssetDatabase.LoadAssetAtPath<RelicSO>(srcPath);
            if (srcRelic == null) continue;

            if (!File.Exists(dstPath))
            {
                AssetDatabase.CopyAsset(srcPath, dstPath);
            }
            else
            {
                RelicSO dstRelic = AssetDatabase.LoadAssetAtPath<RelicSO>(dstPath);
                if (dstRelic != null)
                {
                    EditorUtility.CopySerialized(srcRelic, dstRelic);
                    EditorUtility.SetDirty(dstRelic);
                }
            }
        }
    }
}
#endif
