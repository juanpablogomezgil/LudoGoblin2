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
            CreateDefaultEnemyAssets();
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
        CreateDefaultEnemyAssets();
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

        // Nuevas Habilidades con Sinergias
        CreateOrUpdateAbilityAsset($"{folder}/EmbateDeBastion.asset", "Embate de Bastión",
            "Otorga +3 de Escudo e inflige 4 de daño más todo tu Escudo actual (Req: Dado >= 4).", defaultIcon,
            RequirementType.MinimumValue, 4, 1, false, 4, false, 0, false, 3, null,
            addShieldToDamage: true);

        CreateOrUpdateAbilityAsset($"{folder}/CatalizadorToxico.asset", "Catalizador Tóxico",
            "Aplica 2 de Veneno e inflige 3 de daño + 2 por cada carga de Veneno del enemigo (Req: Dado <= 5).", defaultIcon,
            RequirementType.MaximumValue, 5, 1, false, 3, false, 0, false, 0,
            new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Poison, durationOrStacks = 2 } },
            dmgPerPoison: 2);

        CreateOrUpdateAbilityAsset($"{folder}/TrucoDeCrupier.asset", "Truco de Crupier",
            "Aprovecha un dado bajo (<= 3): inflige 4 de daño y genera +2 dados (d6) nuevos en el Dadopool.", defaultIcon,
            RequirementType.MaximumValue, 3, 1, false, 4, false, 0, false, 0, null,
            bonusDiceGranted: 2);

        CreateOrUpdateAbilityAsset($"{folder}/PactoCarmesi.asset", "Pacto Carmesí",
            "Con Suma IMPAR >= 5, inflige 5 + suma de dados y roba un 50% como curación.", defaultIcon,
            RequirementType.OddSum, 5, 2, true, 5, false, 0, false, 0, null,
            lifesteal: true);

        CreateOrUpdateAbilityAsset($"{folder}/ParejaReal.asset", "Pareja Real",
            "Coloca 2 dados del mismo valor: inflige 12 + suma de dados, gana +5 Escudo y Aturde 1 turno.", defaultIcon,
            RequirementType.MatchingPair, 2, 2, true, 12, false, 0, false, 5,
            new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Stun, durationOrStacks = 1 } });

        CreateOrUpdateAbilityAsset($"{folder}/RuletaRusa.asset", "Ruleta Rusa",
            "Convierte un 1 exacto en un disparo crítico: inflige 14 de daño y aplica 2 de Vulnerabilidad.", defaultIcon,
            RequirementType.ExactValue, 1, 1, false, 14, false, 0, false, 0,
            new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Vulnerability, durationOrStacks = 2 } });

        CreateOrUpdateAbilityAsset($"{folder}/BarreraDeEspejos.asset", "Barrera de Espejos",
            "Con Suma PAR >= 4, otorga 4 + suma de dados como Escudo y aplica 2 de Debilidad.", defaultIcon,
            RequirementType.EvenSum, 4, 2, false, 0, false, 0, true, 4,
            new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Weakness, durationOrStacks = 2 } });

        CreateOrUpdateAbilityAsset($"{folder}/TormentaDeFichas.asset", "Tormenta de Fichas",
            "Acumula Suma >= 11 con hasta 3 dados: inflige 8 + suma de dados y aplica Veneno y Vulnerabilidad.", defaultIcon,
            RequirementType.MinimumValue, 11, 3, true, 8, false, 0, false, 0,
            new List<StatusEffect>
            {
                new StatusEffect { effectType = StatusEffectType.Poison, durationOrStacks = 2 },
                new StatusEffect { effectType = StatusEffectType.Vulnerability, durationOrStacks = 1 }
            });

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
        List<StatusEffect> effects,
        bool addShieldToDamage = false,
        int dmgPerPoison = 0,
        int bonusDiceGranted = 0,
        bool lifesteal = false)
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
        ab.addCurrentShieldToDamage = addShieldToDamage;
        ab.damagePerEnemyPoisonStack = dmgPerPoison;
        ab.bonusDiceGrantedOnExecute = bonusDiceGranted;
        ab.lifestealFromDamage = lifesteal;
        if (effects != null) ab.statusEffects = effects;

        AssetDatabase.CreateAsset(ab, assetPath);
    }

    private static void CreateDefaultEnemyAssets()
    {
        string folder = "Assets/Scripts/Enemies";
        if (!AssetDatabase.IsValidFolder(folder))
        {
            AssetDatabase.CreateFolder("Assets/Scripts", "Enemies");
        }

        EnemySO existingGoblin = AssetDatabase.LoadAssetAtPath<EnemySO>($"{folder}/EsbirroGoblin.asset");
        GameObject defaultSpum = existingGoblin != null && existingGoblin.SPUM != null
            ? existingGoblin.SPUM
            : AssetDatabase.LoadAssetAtPath<GameObject>("Assets/SPUM/Resources/Units/SPUM_GoblinNormal1.prefab");

        // Nuevos Enemigos Normales
        CreateEnemyAssetIfMissing($"{folder}/TahurCallejero.asset", "Tahúr Callejero", EnemyType.Normal, 26, 0, defaultSpum, new List<EnemyAction>
        {
            new EnemyAction { actionName = "Lanzamiento de Ficha", actionType = EnemyActionType.Attack, value = 7, weight = 50, description = "Lanza fichas afiladas por 7 de daño." },
            new EnemyAction { actionName = "Trampa de Manga", actionType = EnemyActionType.AttackAndStatus, value = 5, weight = 30, description = "Inflige 5 de daño y aplica 1 de Debilidad.",
                statusEffects = new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Weakness, durationOrStacks = 1 } } },
            new EnemyAction { actionName = "Finta Rápida", actionType = EnemyActionType.Defend, value = 5, weight = 20, description = "Se cubre ganando +5 de Escudo." }
        });

        CreateEnemyAssetIfMissing($"{folder}/AlquimistaDeFichas.asset", "Alquimista de Fichas", EnemyType.Normal, 30, 0, defaultSpum, new List<EnemyAction>
        {
            new EnemyAction { actionName = "Frasco Corrosivo", actionType = EnemyActionType.AttackAndPoison, value = 4, poisonStacks = 3, weight = 45, description = "Inflige 4 de daño y aplica 3 de Veneno." },
            new EnemyAction { actionName = "Humo Ácido", actionType = EnemyActionType.Debuff, value = 0, weight = 30, description = "Aplica 1 de Vulnerabilidad y 1 de Debilidad.",
                statusEffects = new List<StatusEffect>
                {
                    new StatusEffect { effectType = StatusEffectType.Vulnerability, durationOrStacks = 1 },
                    new StatusEffect { effectType = StatusEffectType.Weakness, durationOrStacks = 1 }
                } },
            new EnemyAction { actionName = "Barrera de Vidrio", actionType = EnemyActionType.Defend, value = 7, weight = 25, description = "Genera +7 de Escudo alquímico." }
        });

        CreateEnemyAssetIfMissing($"{folder}/AutomataTragaperras.asset", "Autómata Tragaperras", EnemyType.Normal, 36, 4, defaultSpum, new List<EnemyAction>
        {
            new EnemyAction { actionName = "Premio Mortal", actionType = EnemyActionType.Attack, value = 10, weight = 45, description = "Golpe mecánico de 10 de daño." },
            new EnemyAction { actionName = "Chorro de Monedas", actionType = EnemyActionType.AttackAndStatus, value = 7, weight = 30, description = "Inflige 7 de daño y aplica 1 de Vulnerabilidad.",
                statusEffects = new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Vulnerability, durationOrStacks = 1 } } },
            new EnemyAction { actionName = "Chasis Blindado", actionType = EnemyActionType.Defend, value = 9, weight = 25, description = "Refuerza su blindaje (+9 Escudo)." }
        });

        CreateEnemyAssetIfMissing($"{folder}/AsesinoDeTerciopelo.asset", "Asesino de Terciopelo", EnemyType.Normal, 34, 0, defaultSpum, new List<EnemyAction>
        {
            new EnemyAction { actionName = "Estocada Silenciosa", actionType = EnemyActionType.Attack, value = 11, weight = 45, description = "Estocada precisa de 11 de daño." },
            new EnemyAction { actionName = "Hoja Envenenada", actionType = EnemyActionType.AttackAndPoison, value = 6, poisonStacks = 4, weight = 35, description = "Inflige 6 de daño y aplica 4 de Veneno." },
            new EnemyAction { actionName = "Paso Sombrío", actionType = EnemyActionType.Defend, value = 6, weight = 20, description = "Se oculta ganando +6 de Escudo." }
        });

        CreateEnemyAssetIfMissing($"{folder}/BrujoDadosRotos.asset", "Brujo de Dados Rotos", EnemyType.Normal, 38, 2, defaultSpum, new List<EnemyAction>
        {
            new EnemyAction { actionName = "Maldición del Uno", actionType = EnemyActionType.AttackAndStatus, value = 8, weight = 40, description = "Inflige 8 de daño y aplica 2 de Debilidad.",
                statusEffects = new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Weakness, durationOrStacks = 2 } } },
            new EnemyAction { actionName = "Descarga de Azar", actionType = EnemyActionType.Attack, value = 11, weight = 35, description = "Rayo caótico de 11 de daño." },
            new EnemyAction { actionName = "Pacto Oscuro", actionType = EnemyActionType.Defend, value = 8, weight = 25, description = "Invoca un velo oscuro (+8 Escudo)." }
        });

        // Nuevos Enemigos Élite dedicados
        CreateEnemyAssetIfMissing($"{folder}/Elite_VerdugoDeLaBanca.asset", "Verdugo de la Banca", EnemyType.Elite, 54, 5, defaultSpum, new List<EnemyAction>
        {
            new EnemyAction { actionName = "Hachazo Recaudador", actionType = EnemyActionType.Attack, value = 13, weight = 45, description = "Tajo brutal de 13 de daño." },
            new EnemyAction { actionName = "Sentencia de Deuda", actionType = EnemyActionType.AttackAndStatus, value = 8, weight = 30, description = "Inflige 8 de daño y aplica 2 de Vulnerabilidad.",
                statusEffects = new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Vulnerability, durationOrStacks = 2 } } },
            new EnemyAction { actionName = "Muro de Hierro", actionType = EnemyActionType.Defend, value = 11, weight = 25, description = "Alza su escudo pesado (+11 Escudo)." }
        });

        CreateEnemyAssetIfMissing($"{folder}/Elite_ReinaDeEspadas.asset", "Reina de Espadas", EnemyType.Elite, 50, 0, defaultSpum, new List<EnemyAction>
        {
            new EnemyAction { actionName = "Danza de Estocadas", actionType = EnemyActionType.AttackAndPoison, value = 11, poisonStacks = 3, weight = 45, description = "Inflige 11 de daño y aplica 3 de Veneno." },
            new EnemyAction { actionName = "Mirada Imperial", actionType = EnemyActionType.Debuff, value = 0, weight = 25, description = "Aplica 2 de Debilidad y 1 de Vulnerabilidad.",
                statusEffects = new List<StatusEffect>
                {
                    new StatusEffect { effectType = StatusEffectType.Weakness, durationOrStacks = 2 },
                    new StatusEffect { effectType = StatusEffectType.Vulnerability, durationOrStacks = 1 }
                } },
            new EnemyAction { actionName = "Parada Real", actionType = EnemyActionType.Defend, value = 10, weight = 30, description = "Guardia real impecable (+10 Escudo)." }
        });

        CreateEnemyAssetIfMissing($"{folder}/Elite_QuimeraTragaperras.asset", "Quimera Tragaperras", EnemyType.Elite, 60, 6, defaultSpum, new List<EnemyAction>
        {
            new EnemyAction { actionName = "Triple Siete Salvaje", actionType = EnemyActionType.Attack, value = 15, weight = 40, description = "Embestida feroz de 15 de daño." },
            new EnemyAction { actionName = "Aliento Tóxico", actionType = EnemyActionType.AttackAndPoison, value = 7, poisonStacks = 4, weight = 35, description = "Inflige 7 de daño y aplica 4 de Veneno." },
            new EnemyAction { actionName = "Engranaje Dorado", actionType = EnemyActionType.Defend, value = 12, weight = 25, description = "Cierra sus placas doradas (+12 Escudo)." }
        });

        CreateEnemyAssetIfMissing($"{folder}/Elite_InquisidorObsidiana.asset", "Inquisidor de Obsidiana", EnemyType.Elite, 56, 4, defaultSpum, new List<EnemyAction>
        {
            new EnemyAction { actionName = "Maza del Juicio", actionType = EnemyActionType.Attack, value = 14, weight = 45, description = "Golpe demoledor de 14 de daño." },
            new EnemyAction { actionName = "Cadenas de Azar", actionType = EnemyActionType.AttackAndStatus, value = 9, weight = 30, description = "Inflige 9 de daño y aplica 2 de Debilidad.",
                statusEffects = new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Weakness, durationOrStacks = 2 } } },
            new EnemyAction { actionName = "Égida Oscura", actionType = EnemyActionType.Defend, value = 12, weight = 25, description = "Conjura +12 de Escudo de obsidiana." }
        });

        // Nuevos Jefes de Piso (Piso 1 y Piso 2; Piso 3 culmina con Rey Goblin Brujo)
        CreateEnemyAssetIfMissing($"{folder}/Boss_BaronTragaperras.asset", "Barón Tragaperras", EnemyType.Boss, 68, 6, defaultSpum, new List<EnemyAction>
        {
            new EnemyAction { actionName = "Jackpot Demoledor", actionType = EnemyActionType.Attack, value = 12, weight = 45, description = "Impacto de lingotes por 12 de daño." },
            new EnemyAction { actionName = "Impuesto de Sangre", actionType = EnemyActionType.AttackAndStatus, value = 8, weight = 30, description = "Inflige 8 de daño y aplica 2 de Vulnerabilidad.",
                statusEffects = new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Vulnerability, durationOrStacks = 2 } } },
            new EnemyAction { actionName = "Caja Fuerte", actionType = EnemyActionType.Defend, value = 10, weight = 25, description = "Se encierra tras +10 de Escudo." }
        });

        CreateEnemyAssetIfMissing($"{folder}/Boss_ArchiduquesaDelAzar.asset", "Archiduquesa del Azar", EnemyType.Boss, 82, 8, defaultSpum, new List<EnemyAction>
        {
            new EnemyAction { actionName = "Abanico de Navajas", actionType = EnemyActionType.AttackAndPoison, value = 11, poisonStacks = 3, weight = 40, description = "Inflige 11 de daño y aplica 3 de Veneno." },
            new EnemyAction { actionName = "Decreto de Ruina", actionType = EnemyActionType.AttackAndStatus, value = 10, weight = 35, description = "Inflige 10 de daño y aplica 2 de Debilidad.",
                statusEffects = new List<StatusEffect> { new StatusEffect { effectType = StatusEffectType.Weakness, durationOrStacks = 2 } } },
            new EnemyAction { actionName = "Trono Blindado", actionType = EnemyActionType.Defend, value = 12, weight = 25, description = "Invoca una guardia real (+12 Escudo)." }
        });
    }

    private static void CreateEnemyAssetIfMissing(
        string assetPath, string enemyName, EnemyType type, int maxHp, int baseShield, GameObject spumPrefab, List<EnemyAction> moves)
    {
        if (File.Exists(assetPath)) return;

        EnemySO enemy = ScriptableObject.CreateInstance<EnemySO>();
        enemy.enemyName = enemyName;
        enemy.enemyType = type;
        enemy.maxHealth = maxHp;
        enemy.baseShield = baseShield;
        enemy.SPUM = spumPrefab;
        enemy.moves = moves;
        AssetDatabase.CreateAsset(enemy, assetPath);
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

        // Nuevas Reliquias de Sinergia
        CreateRelicAssetIfMissing($"{folder}/Relic_GamblerNeedle.asset", "relic_gambler_needle", "Aguja del Tahúr",
            "Cada dado bajo (valor 1 o 2) usado en una habilidad inflige +3 de daño extra.",
            RelicRarity.Common, RelicTrigger.OnAbilityExecuted, 1, RelicEffectType.ExtraDamagePerLowDie, 3, 50);

        CreateRelicAssetIfMissing($"{folder}/Relic_DoubleFaceCoin.asset", "relic_double_face_coin", "Moneda de Doble Cara",
            "Tu 2ª habilidad ejecutada en un mismo turno inflige +6 de daño adicional.",
            RelicRarity.Rare, RelicTrigger.OnAbilityExecuted, 1, RelicEffectType.SecondAbilityBonusDamage, 6, 80);

        CreateRelicAssetIfMissing($"{folder}/Relic_ViperFang.asset", "relic_viper_fang", "Colmillo de Víbora",
            "Cada vez que ejecutas una habilidad que inflige daño, aplica +2 de Veneno al enemigo.",
            RelicRarity.Rare, RelicTrigger.OnAbilityExecuted, 1, RelicEffectType.PoisonOnAnyDamageAbility, 2, 75);

        CreateRelicAssetIfMissing($"{folder}/Relic_CroupierGauntlet.asset", "relic_croupier_gauntlet", "Guantelete de Crupier",
            "Cada vez que ejecutas cualquier habilidad, ganas +3 de Escudo.",
            RelicRarity.Common, RelicTrigger.OnAbilityExecuted, 1, RelicEffectType.ShieldOnAnyAbilityExecuted, 3, 55);

        CreateRelicAssetIfMissing($"{folder}/Relic_TrickSleeve.asset", "relic_trick_sleeve", "Manga Trucada",
            "Al ejecutar tu 1ª habilidad de cada turno, generas +1 dado (d6) extra en el Dadopool.",
            RelicRarity.Rare, RelicTrigger.OnAbilityExecuted, 1, RelicEffectType.ExtraDieOnFirstAbilityExecuted, 1, 85);

        CreateRelicAssetIfMissing($"{folder}/Relic_RubyChalice.asset", "relic_ruby_chalice", "Cáliz de Rubí",
            "Cada dado con valor 6 usado en una habilidad cura +3 HP a Kael.",
            RelicRarity.Rare, RelicTrigger.OnAbilityExecuted, 1, RelicEffectType.HealOnSixUsed, 3, 70);

        CreateRelicAssetIfMissing($"{folder}/Relic_GoblinPiggybank.asset", "relic_goblin_piggybank", "Alcancía Goblin",
            "Al terminar tu turno, ganas +2 de Oro por cada dado sin usar en la mesa.",
            RelicRarity.Common, RelicTrigger.PlayerTurnEnd, 1, RelicEffectType.GoldPerUnusedDie, 2, 48);

        CreateRelicAssetIfMissing($"{folder}/Relic_CryptIncense.asset", "relic_crypt_incense", "Incienso de la Cripta",
            "Al inicio de cada turno de Kael, aplica +2 de Veneno al enemigo.",
            RelicRarity.Rare, RelicTrigger.PlayerTurnStart, 1, RelicEffectType.ApplyPoisonToEnemy, 2, 68);

        CreateRelicAssetIfMissing($"{folder}/Relic_FourLeafClover.asset", "relic_four_leaf_clover", "Trébol de Cuatro Hojas",
            "Al ejecutar tu 1ª habilidad de cada turno, generas +2 dados (d6) extra en el Dadopool.",
            RelicRarity.Boss, RelicTrigger.OnAbilityExecuted, 1, RelicEffectType.ExtraDieOnFirstAbilityExecuted, 2, 125);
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

        if (!File.Exists($"{folder}/Event_MercuryFountain.asset"))
        {
            CasinoEventSO ev5 = ScriptableObject.CreateInstance<CasinoEventSO>();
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
            AssetDatabase.CreateAsset(ev5, $"{folder}/Event_MercuryFountain.asset");
        }

        if (!File.Exists($"{folder}/Event_GoblinLoanShark.asset"))
        {
            CasinoEventSO ev6 = ScriptableObject.CreateInstance<CasinoEventSO>();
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
            AssetDatabase.CreateAsset(ev6, $"{folder}/Event_GoblinLoanShark.asset");
        }

        if (!File.Exists($"{folder}/Event_MirrorRoulette.asset"))
        {
            CasinoEventSO ev7 = ScriptableObject.CreateInstance<CasinoEventSO>();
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
            AssetDatabase.CreateAsset(ev7, $"{folder}/Event_MirrorRoulette.asset");
        }

        if (!File.Exists($"{folder}/Event_PoisonAlchemist.asset"))
        {
            CasinoEventSO ev8 = ScriptableObject.CreateInstance<CasinoEventSO>();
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
            AssetDatabase.CreateAsset(ev8, $"{folder}/Event_PoisonAlchemist.asset");
        }

        if (!File.Exists($"{folder}/Event_DoubleLockChest.asset"))
        {
            CasinoEventSO ev9 = ScriptableObject.CreateInstance<CasinoEventSO>();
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
            AssetDatabase.CreateAsset(ev9, $"{folder}/Event_DoubleLockChest.asset");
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
