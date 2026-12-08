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
            CreateDefaultCasinoEventAssets();
            SyncEnemyAssetsToResourcesFolder();
            SyncConsumableDiceAssetsToResourcesFolder();
            SyncRelicAssetsToResourcesFolder();
            SyncCasinoEventAssetsToResourcesFolder();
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
        CreateDefaultCasinoEventAssets();
        SyncEnemyAssetsToResourcesFolder();
        SyncConsumableDiceAssetsToResourcesFolder();
        SyncRelicAssetsToResourcesFolder();
        SyncCasinoEventAssetsToResourcesFolder();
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

        // Reliquias de Sinergia con Dados, Ruleta y Consumibles
        CreateRelicAssetIfMissing($"{folder}/Relic_SmugglerChip.asset", "relic_smuggler_chip", "Ficha de Contrabandista",
            "Al usar un dado consumible, gana +2 de Oro.",
            RelicRarity.Common, RelicTrigger.OnConsumableDiceUsed, 1, RelicEffectType.GoldOnConsumableDice, 2, 50);

        CreateRelicAssetIfMissing($"{folder}/Relic_ObsidianLoadedDie.asset", "relic_obsidian_die", "Dado Cargado de Obsidiana",
            "Cada dado con valor 6 usado en una habilidad inflige +2 de daño extra.",
            RelicRarity.Rare, RelicTrigger.OnAbilityExecuted, 1, RelicEffectType.ExtraDamagePerSixRolled, 2, 75);

        CreateRelicAssetIfMissing($"{folder}/Relic_CroupierAmulet.asset", "relic_croupier_amulet", "Amuleto del Crupier",
            "Si la ruleta se detiene en una habilidad que otorga escudo, genera 1 dado estándar (d6) adicional ese turno.",
            RelicRarity.Rare, RelicTrigger.OnRouletteResult, 1, RelicEffectType.ExtraDiceOnShieldRoulette, 1, 70);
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

    private static void CreateDefaultCasinoEventAssets()
    {
        string folder = "Assets/Scripts/Events";
        if (!AssetDatabase.IsValidFolder(folder))
        {
            AssetDatabase.CreateFolder("Assets/Scripts", "Events");
        }

        if (!File.Exists($"{folder}/Event_WheelOfSouls.asset"))
        {
            CasinoEventSO ev1 = ScriptableObject.CreateInstance<CasinoEventSO>();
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
            AssetDatabase.CreateAsset(ev1, $"{folder}/Event_WheelOfSouls.asset");
        }

        if (!File.Exists($"{folder}/Event_GoblinBlacksmith.asset"))
        {
            CasinoEventSO ev2 = ScriptableObject.CreateInstance<CasinoEventSO>();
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
            AssetDatabase.CreateAsset(ev2, $"{folder}/Event_GoblinBlacksmith.asset");
        }

        if (!File.Exists($"{folder}/Event_CardIncinerator.asset"))
        {
            CasinoEventSO ev3 = ScriptableObject.CreateInstance<CasinoEventSO>();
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
            AssetDatabase.CreateAsset(ev3, $"{folder}/Event_CardIncinerator.asset");
        }

        if (!File.Exists($"{folder}/Event_HighRollerTable.asset"))
        {
            CasinoEventSO ev4 = ScriptableObject.CreateInstance<CasinoEventSO>();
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
            AssetDatabase.CreateAsset(ev4, $"{folder}/Event_HighRollerTable.asset");
        }
    }

    [MenuItem("LudoGoblin/Sincronizar Eventos de Casino a Resources")]
    public static void SyncCasinoEventAssetsToResourcesFolder()
    {
        string sourceFolder = "Assets/Scripts/Events";
        if (!AssetDatabase.IsValidFolder(sourceFolder)) return;

        if (!AssetDatabase.IsValidFolder("Assets/Resources"))
        {
            AssetDatabase.CreateFolder("Assets", "Resources");
        }
        string targetFolder = "Assets/Resources/Events";
        if (!AssetDatabase.IsValidFolder(targetFolder))
        {
            AssetDatabase.CreateFolder("Assets/Resources", "Events");
        }

        string[] guids = AssetDatabase.FindAssets("t:CasinoEventSO", new[] { sourceFolder });
        foreach (string guid in guids)
        {
            string srcPath = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(srcPath)) continue;

            string fileName = Path.GetFileName(srcPath);
            string dstPath = $"{targetFolder}/{fileName}";

            CasinoEventSO srcEv = AssetDatabase.LoadAssetAtPath<CasinoEventSO>(srcPath);
            if (srcEv == null) continue;

            if (!File.Exists(dstPath))
            {
                AssetDatabase.CopyAsset(srcPath, dstPath);
            }
            else
            {
                CasinoEventSO dstEv = AssetDatabase.LoadAssetAtPath<CasinoEventSO>(dstPath);
                if (dstEv != null)
                {
                    EditorUtility.CopySerialized(srcEv, dstEv);
                    EditorUtility.SetDirty(dstEv);
                }
            }
        }
    }
}
#endif
