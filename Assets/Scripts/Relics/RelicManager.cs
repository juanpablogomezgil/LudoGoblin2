using System;
using System.Collections.Generic;
using UnityEngine;

public class RelicManager : MonoBehaviour
{
    public static RelicManager Instance { get; private set; }

    [Header("Catálogo y Reliquias Activas de la Run")]
    public List<RelicSO> allRelicsCatalog = new List<RelicSO>();
    public List<RelicSO> activeRelics = new List<RelicSO>();

    public event Action OnRelicsChanged;
    public event Action<RelicSO> OnRelicTriggered;

    public void NotifyRelicTriggered(RelicSO relic)
    {
        if (relic != null)
        {
            OnRelicTriggered?.Invoke(relic);
        }
    }

    private void OnEnable()
    {
        DiceManager.OnConsumableDiceUsed += HandleConsumableDiceUsed;
        AbilitySlot.OnAbilityExecuted += HandleAbilityExecuted;
        RouletteManager.OnRouletteResultSelected += HandleRouletteResultSelected;
    }

    private void OnDisable()
    {
        DiceManager.OnConsumableDiceUsed -= HandleConsumableDiceUsed;
        AbilitySlot.OnAbilityExecuted -= HandleAbilityExecuted;
        RouletteManager.OnRouletteResultSelected -= HandleRouletteResultSelected;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoCreateRelicManager()
    {
        if (Instance == null)
        {
            GameObject go = new GameObject("RelicManager");
            Instance = go.AddComponent<RelicManager>();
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
        InitializeCatalogIfNeeded();
    }

    public void InitializeCatalogIfNeeded()
    {
        if (allRelicsCatalog.Count > 0) return;

#if UNITY_EDITOR
        string[] editorGuids = UnityEditor.AssetDatabase.FindAssets("t:RelicSO", new[] { "Assets/Scripts/Relics" });
        foreach (string guid in editorGuids)
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
            RelicSO relic = UnityEditor.AssetDatabase.LoadAssetAtPath<RelicSO>(path);
            if (relic != null && !allRelicsCatalog.Contains(relic))
            {
                allRelicsCatalog.Add(relic);
            }
        }
#endif

        RelicSO[] resourceRelics = Resources.LoadAll<RelicSO>("Relics");
        if (resourceRelics != null && resourceRelics.Length > 0)
        {
            foreach (RelicSO relic in resourceRelics)
            {
                if (relic != null && !allRelicsCatalog.Exists(r => r.GetId() == relic.GetId()))
                {
                    allRelicsCatalog.Add(relic);
                }
            }
        }

        // Respaldo en runtime si aún no se han creado ScriptableObjects en el proyecto
        EnsureDefaultRelic("relic_vital_ring", "Anillo de Vitalidad", "Aumenta la vida máxima de Kael en +15.",
            RelicRarity.Common, RelicTrigger.PassiveDuringTurn, 1, RelicEffectType.IncreaseMaxHealth, 15, 45);

        EnsureDefaultRelic("relic_iron_dice_bag", "Bolsa de Dados Extra", "Obtienes +1 dado adicional en tu Dadopool cada turno.",
            RelicRarity.Rare, RelicTrigger.PassiveDuringTurn, 1, RelicEffectType.BonusDicePool, 1, 70);

        EnsureDefaultRelic("relic_loaded_wheel", "Ruleta Trucada", "Otorga +1 giro adicional de ruleta por turno.",
            RelicRarity.Boss, RelicTrigger.PassiveDuringTurn, 1, RelicEffectType.BonusRouletteSpins, 1, 95);

        EnsureDefaultRelic("relic_anchor", "Ancla del Tahúr", "Ganas +5 de Escudo en el Turno 1 de cada combate.",
            RelicRarity.Common, RelicTrigger.OnSpecificTurn, 1, RelicEffectType.GainShield, 5, 40);

        EnsureDefaultRelic("relic_marble_bag", "Canicas Malditas", "Aplica 1 de Vulnerabilidad al enemigo al iniciar el combate.",
            RelicRarity.Common, RelicTrigger.StartCombat, 1, RelicEffectType.ApplyVulnerabilityToEnemy, 1, 50);

        EnsureDefaultRelic("relic_silver_tray", "Bandeja de Plata", "Al final del turno, ganas +2 de Escudo por cada dado sin usar.",
            RelicRarity.Rare, RelicTrigger.PlayerTurnEnd, 1, RelicEffectType.ShieldPerUnusedDice, 2, 65);

        // Reliquias de Sinergia con Dados, Ruleta y Consumibles
        EnsureDefaultRelic("relic_smuggler_chip", "Ficha de Contrabandista",
            "Al usar un dado consumible, gana +2 de Oro.",
            RelicRarity.Common, RelicTrigger.OnConsumableDiceUsed, 1, RelicEffectType.GoldOnConsumableDice, 2, 50);

        EnsureDefaultRelic("relic_obsidian_die", "Dado Cargado de Obsidiana",
            "Cada dado con valor 6 usado en una habilidad inflige +2 de daño extra.",
            RelicRarity.Rare, RelicTrigger.OnAbilityExecuted, 1, RelicEffectType.ExtraDamagePerSixRolled, 2, 75);

        EnsureDefaultRelic("relic_croupier_amulet", "Amuleto del Crupier",
            "Si la ruleta se detiene en una habilidad que otorga escudo, genera 1 dado estándar (d6) adicional ese turno.",
            RelicRarity.Rare, RelicTrigger.OnRouletteResult, 1, RelicEffectType.ExtraDiceOnShieldRoulette, 1, 70);

        // Nuevas Reliquias y Sinergias (2 jugadas/turno, dados bajos, veneno, escudo, oro y curación con 6)
        EnsureDefaultRelic("relic_gambler_needle", "Aguja del Tahúr",
            "Cada dado bajo (valor 1 o 2) usado en una habilidad inflige +3 de daño extra.",
            RelicRarity.Common, RelicTrigger.OnAbilityExecuted, 1, RelicEffectType.ExtraDamagePerLowDie, 3, 50);

        EnsureDefaultRelic("relic_double_face_coin", "Moneda de Doble Cara",
            "Tu 2ª habilidad ejecutada en un mismo turno inflige +6 de daño adicional.",
            RelicRarity.Rare, RelicTrigger.OnAbilityExecuted, 1, RelicEffectType.SecondAbilityBonusDamage, 6, 80);

        EnsureDefaultRelic("relic_viper_fang", "Colmillo de Víbora",
            "Cada vez que ejecutas una habilidad que inflige daño, aplica +2 de Veneno al enemigo.",
            RelicRarity.Rare, RelicTrigger.OnAbilityExecuted, 1, RelicEffectType.PoisonOnAnyDamageAbility, 2, 75);

        EnsureDefaultRelic("relic_croupier_gauntlet", "Guantelete de Crupier",
            "Cada vez que ejecutas cualquier habilidad, ganas +3 de Escudo.",
            RelicRarity.Common, RelicTrigger.OnAbilityExecuted, 1, RelicEffectType.ShieldOnAnyAbilityExecuted, 3, 55);

        EnsureDefaultRelic("relic_trick_sleeve", "Manga Trucada",
            "Al ejecutar tu 1ª habilidad de cada turno, generas +1 dado (d6) extra en el Dadopool.",
            RelicRarity.Rare, RelicTrigger.OnAbilityExecuted, 1, RelicEffectType.ExtraDieOnFirstAbilityExecuted, 1, 85);

        EnsureDefaultRelic("relic_ruby_chalice", "Cáliz de Rubí",
            "Cada dado con valor 6 usado en una habilidad cura +3 HP a Kael.",
            RelicRarity.Rare, RelicTrigger.OnAbilityExecuted, 1, RelicEffectType.HealOnSixUsed, 3, 70);

        EnsureDefaultRelic("relic_goblin_piggybank", "Alcancía Goblin",
            "Al terminar tu turno, ganas +2 de Oro por cada dado sin usar en la mesa.",
            RelicRarity.Common, RelicTrigger.PlayerTurnEnd, 1, RelicEffectType.GoldPerUnusedDie, 2, 48);

        EnsureDefaultRelic("relic_crypt_incense", "Incienso de la Cripta",
            "Al inicio de cada turno de Kael, aplica +2 de Veneno al enemigo.",
            RelicRarity.Rare, RelicTrigger.PlayerTurnStart, 1, RelicEffectType.ApplyPoisonToEnemy, 2, 68);

        EnsureDefaultRelic("relic_four_leaf_clover", "Trébol de Cuatro Hojas",
            "Al ejecutar tu 1ª habilidad de cada turno, generas +2 dados (d6) extra en el Dadopool.",
            RelicRarity.Boss, RelicTrigger.OnAbilityExecuted, 1, RelicEffectType.ExtraDieOnFirstAbilityExecuted, 2, 125);
    }

    private void EnsureDefaultRelic(
        string id, string relicName, string desc,
        RelicRarity rarity, RelicTrigger trigger, int targetTurn,
        RelicEffectType effectType, int effectValue, int price)
    {
        if (allRelicsCatalog.Exists(r => r != null && (r.GetId() == id || r.relicName == relicName)))
        {
            return;
        }

        RelicSO relic = ScriptableObject.CreateInstance<RelicSO>();
        relic.name = id;
        relic.id = id;
        relic.relicName = relicName;
        relic.description = desc;
        relic.rarity = rarity;
        relic.trigger = trigger;
        relic.targetTurn = targetTurn;
        relic.effectType = effectType;
        relic.effectValue = effectValue;
        relic.shopPrice = price;
        allRelicsCatalog.Add(relic);
    }

    public void ClearActiveRelics()
    {
        activeRelics.Clear();
        OnRelicsChanged?.Invoke();
    }

    public bool HasRelic(RelicSO relic)
    {
        if (relic == null) return false;
        return activeRelics.Exists(r => r != null && r.GetId() == relic.GetId());
    }

    public bool AddRelic(RelicSO relic, bool applyImmediateMaxHp = true)
    {
        if (relic == null || HasRelic(relic)) return false;

        activeRelics.Add(relic);

        if (applyImmediateMaxHp && relic.effectType == RelicEffectType.IncreaseMaxHealth && GameManager.Instance != null)
        {
            GameManager.Instance.playerMaxHealth += relic.effectValue;
            GameManager.Instance.playerCurrentHealth = Mathf.Min(
                GameManager.Instance.playerMaxHealth,
                GameManager.Instance.playerCurrentHealth + relic.effectValue);
        }

        Debug.Log($"[RelicManager] Reliquia obtenida: {relic.relicName} ({relic.rarity})");
        OnRelicsChanged?.Invoke();
        return true;
    }

    public void LoadActiveRelicsByIds(List<string> relicIds)
    {
        InitializeCatalogIfNeeded();
        activeRelics.Clear();
        if (relicIds != null)
        {
            foreach (string id in relicIds)
            {
                RelicSO match = allRelicsCatalog.Find(r => r != null && (r.GetId() == id || r.relicName == id));
                if (match != null && !HasRelic(match))
                {
                    activeRelics.Add(match);
                }
            }
        }
        OnRelicsChanged?.Invoke();
    }

    public List<string> GetActiveRelicIds()
    {
        List<string> ids = new List<string>();
        foreach (RelicSO relic in activeRelics)
        {
            if (relic != null) ids.Add(relic.GetId());
        }
        return ids;
    }

    // --- Modificadores Pasivos ---

    public int GetBonusMaxHealth()
    {
        int total = 0;
        foreach (RelicSO relic in activeRelics)
        {
            if (relic != null && relic.effectType == RelicEffectType.IncreaseMaxHealth)
            {
                total += relic.effectValue;
            }
        }
        return total;
    }

    public int GetBonusRouletteSpins()
    {
        int total = 0;
        foreach (RelicSO relic in activeRelics)
        {
            if (relic != null && relic.effectType == RelicEffectType.BonusRouletteSpins)
            {
                total += relic.effectValue;
            }
        }
        return total;
    }

    public int GetBonusDicePool()
    {
        int total = 0;
        foreach (RelicSO relic in activeRelics)
        {
            if (relic != null && relic.effectType == RelicEffectType.BonusDicePool)
            {
                total += relic.effectValue;
            }
        }
        return total;
    }

    // --- Triggers de Combate ---

    public void TriggerStartCombat(HealthSystem playerHealth, EnemyController targetEnemy)
    {
        foreach (RelicSO relic in activeRelics)
        {
            if (relic == null) continue;
            if (relic.trigger == RelicTrigger.StartCombat)
            {
                ExecuteReactiveEffect(relic, playerHealth, targetEnemy, 0);
            }
        }
    }

    public void TriggerPlayerTurnStart(int currentTurn, HealthSystem playerHealth, EnemyController targetEnemy)
    {
        foreach (RelicSO relic in activeRelics)
        {
            if (relic == null) continue;
            bool shouldFire = relic.trigger == RelicTrigger.PlayerTurnStart ||
                              (relic.trigger == RelicTrigger.OnSpecificTurn && relic.targetTurn == currentTurn);
            if (shouldFire)
            {
                ExecuteReactiveEffect(relic, playerHealth, targetEnemy, 0);
            }
        }
    }

    public void TriggerPlayerTurnEnd(int currentTurn, HealthSystem playerHealth, EnemyController targetEnemy, int unusedDiceCount)
    {
        foreach (RelicSO relic in activeRelics)
        {
            if (relic == null) continue;
            if (relic.trigger == RelicTrigger.PlayerTurnEnd)
            {
                ExecuteReactiveEffect(relic, playerHealth, targetEnemy, unusedDiceCount);
            }
        }
    }

    private void ExecuteReactiveEffect(RelicSO relic, HealthSystem playerHealth, EnemyController targetEnemy, int unusedDiceCount)
    {
        bool activated = false;
        switch (relic.effectType)
        {
            case RelicEffectType.GainShield:
                if (playerHealth != null && relic.effectValue > 0)
                {
                    playerHealth.AddShield(relic.effectValue);
                    Debug.Log($"[Reliquia: {relic.relicName}] Kael gana +{relic.effectValue} de Escudo.");
                    activated = true;
                }
                break;

            case RelicEffectType.HealPlayer:
                if (playerHealth != null && relic.effectValue > 0)
                {
                    playerHealth.Heal(relic.effectValue);
                    Debug.Log($"[Reliquia: {relic.relicName}] Kael se cura +{relic.effectValue} HP.");
                    activated = true;
                }
                break;

            case RelicEffectType.ApplyVulnerabilityToEnemy:
                if (targetEnemy != null && relic.effectValue > 0)
                {
                    targetEnemy.ApplySingleStatusEffect(StatusEffectType.Vulnerability, relic.effectValue);
                    Debug.Log($"[Reliquia: {relic.relicName}] Aplica {relic.effectValue} de Vulnerabilidad a {targetEnemy.enemyName}.");
                    activated = true;
                }
                break;

            case RelicEffectType.ApplyPoisonToEnemy:
                if (targetEnemy != null && relic.effectValue > 0)
                {
                    targetEnemy.ApplySingleStatusEffect(StatusEffectType.Poison, relic.effectValue);
                    Debug.Log($"[Reliquia: {relic.relicName}] Aplica {relic.effectValue} de Veneno a {targetEnemy.enemyName}.");
                    activated = true;
                }
                break;

            case RelicEffectType.ShieldPerUnusedDice:
                if (playerHealth != null && unusedDiceCount > 0 && relic.effectValue > 0)
                {
                    int totalShield = unusedDiceCount * relic.effectValue;
                    playerHealth.AddShield(totalShield);
                    Debug.Log($"[Reliquia: {relic.relicName}] {unusedDiceCount} dados sin usar -> +{totalShield} de Escudo.");
                    activated = true;
                }
                break;

            case RelicEffectType.GoldPerUnusedDie:
                if (GameManager.Instance != null && unusedDiceCount > 0 && relic.effectValue > 0)
                {
                    int earnedGold = unusedDiceCount * relic.effectValue;
                    GameManager.Instance.gold += earnedGold;
                    AudioManager.Instance?.PlayShopBuySound();
                    Debug.Log($"[Reliquia: {relic.relicName}] {unusedDiceCount} dados sin usar -> +{earnedGold} de Oro.");
                    activated = true;
                }
                break;
        }

        if (activated)
        {
            NotifyRelicTriggered(relic);
        }
    }

    // --- Sinergias con Dados, Ruleta y Consumibles ---

    /// <summary>
    /// Calcula el daño adicional aportado por reliquias según los valores de dados colocados y el número de habilidad del turno.
    /// </summary>
    public int GetBonusDamageFromDice(int[] diceValues, bool isSecondAbilityOfTurn = false, bool abilityDealsBaseDamage = true)
    {
        int sixesCount = 0;
        int lowDiceCount = 0;
        if (diceValues != null)
        {
            for (int i = 0; i < diceValues.Length; i++)
            {
                if (diceValues[i] == 6) sixesCount++;
                if (diceValues[i] == 1 || diceValues[i] == 2) lowDiceCount++;
            }
        }

        int bonusDamage = 0;
        foreach (RelicSO relic in activeRelics)
        {
            if (relic == null || relic.effectValue <= 0) continue;

            if (relic.effectType == RelicEffectType.ExtraDamagePerSixRolled && sixesCount > 0)
            {
                bonusDamage += sixesCount * relic.effectValue;
            }
            else if (relic.effectType == RelicEffectType.ExtraDamagePerLowDie && lowDiceCount > 0)
            {
                bonusDamage += lowDiceCount * relic.effectValue;
            }
            else if (relic.effectType == RelicEffectType.SecondAbilityBonusDamage && isSecondAbilityOfTurn && abilityDealsBaseDamage)
            {
                bonusDamage += relic.effectValue;
            }
        }
        return bonusDamage;
    }

    public int GetPerSixDamageBonusPerDie()
    {
        int perSix = 0;
        foreach (RelicSO relic in activeRelics)
        {
            if (relic != null && relic.effectType == RelicEffectType.ExtraDamagePerSixRolled && relic.effectValue > 0)
            {
                perSix += relic.effectValue;
            }
        }
        return perSix;
    }

    public int GetPerLowDieDamageBonus()
    {
        int perLow = 0;
        foreach (RelicSO relic in activeRelics)
        {
            if (relic != null && relic.effectType == RelicEffectType.ExtraDamagePerLowDie && relic.effectValue > 0)
            {
                perLow += relic.effectValue;
            }
        }
        return perLow;
    }

    public int GetSecondAbilityDamageBonus()
    {
        int bonus = 0;
        foreach (RelicSO relic in activeRelics)
        {
            if (relic != null && relic.effectType == RelicEffectType.SecondAbilityBonusDamage && relic.effectValue > 0)
            {
                bonus += relic.effectValue;
            }
        }
        return bonus;
    }

    private void HandleConsumableDiceUsed(ConsumableDiceSO usedDice)
    {
        foreach (RelicSO relic in activeRelics)
        {
            if (relic == null) continue;
            if (relic.trigger == RelicTrigger.OnConsumableDiceUsed || relic.effectType == RelicEffectType.GoldOnConsumableDice)
            {
                if (relic.effectType == RelicEffectType.GoldOnConsumableDice && relic.effectValue > 0 && GameManager.Instance != null)
                {
                    GameManager.Instance.gold += relic.effectValue;
                    AudioManager.Instance?.PlayShopBuySound();
                    Debug.Log($"[Reliquia: {relic.relicName}] Dado consumible usado -> +{relic.effectValue} de Oro (Total: {GameManager.Instance.gold}).");
                    NotifyRelicTriggered(relic);
                }
            }
        }
    }

    private void HandleAbilityExecuted(AbilitySO executedAbility, int[] diceUsed)
    {
        int sixesCount = 0;
        int lowDiceCount = 0;
        if (diceUsed != null)
        {
            for (int i = 0; i < diceUsed.Length; i++)
            {
                if (diceUsed[i] == 6) sixesCount++;
                if (diceUsed[i] == 1 || diceUsed[i] == 2) lowDiceCount++;
            }
        }

        TurnManager tm = FindFirstObjectByType<TurnManager>();
        HealthSystem playerHp = tm != null ? tm.playerHealth : null;
        EnemyController enemyCtrl = tm != null ? tm.enemyController : null;
        DiceManager dm = tm != null && tm.diceManager != null ? tm.diceManager : FindFirstObjectByType<DiceManager>();
        // HandleAbilityExecuted se invoca justo antes de NotifyAbilityExecutedInTurn(), por lo que AbilitiesPlayedThisTurn == 0 en la 1ª jugada y == 1 en la 2ª
        int playedBeforeIncrement = tm != null ? tm.AbilitiesPlayedThisTurn : 0;
        bool isFirstAbility = playedBeforeIncrement == 0;
        bool isSecondAbility = playedBeforeIncrement == 1;
        bool dealtDamage = executedAbility != null && (executedAbility.DealsDamage() || sixesCount > 0 || lowDiceCount > 0);

        foreach (RelicSO relic in activeRelics)
        {
            if (relic == null || relic.effectValue <= 0) continue;

            switch (relic.effectType)
            {
                case RelicEffectType.ExtraDamagePerSixRolled:
                    if (sixesCount > 0)
                    {
                        Debug.Log($"[Reliquia: {relic.relicName}] ¡{sixesCount} dado(s) con valor 6! (+{sixesCount * relic.effectValue} de daño extra).");
                        NotifyRelicTriggered(relic);
                    }
                    break;

                case RelicEffectType.ExtraDamagePerLowDie:
                    if (lowDiceCount > 0)
                    {
                        Debug.Log($"[Reliquia: {relic.relicName}] ¡{lowDiceCount} dado(s) bajo(s)! (+{lowDiceCount * relic.effectValue} de daño extra).");
                        NotifyRelicTriggered(relic);
                    }
                    break;

                case RelicEffectType.SecondAbilityBonusDamage:
                    if (isSecondAbility && dealtDamage)
                    {
                        Debug.Log($"[Reliquia: {relic.relicName}] ¡2ª habilidad del turno! (+{relic.effectValue} de daño extra).");
                        NotifyRelicTriggered(relic);
                    }
                    break;

                case RelicEffectType.PoisonOnAnyDamageAbility:
                    if (dealtDamage && enemyCtrl != null && (enemyCtrl.Health == null || !enemyCtrl.Health.IsDead))
                    {
                        enemyCtrl.ApplySingleStatusEffect(StatusEffectType.Poison, relic.effectValue);
                        Debug.Log($"[Reliquia: {relic.relicName}] Habilidad ofensiva -> +{relic.effectValue} Veneno.");
                        NotifyRelicTriggered(relic);
                    }
                    break;

                case RelicEffectType.ShieldOnAnyAbilityExecuted:
                    if (playerHp != null && !playerHp.IsDead)
                    {
                        playerHp.AddShield(relic.effectValue);
                        Debug.Log($"[Reliquia: {relic.relicName}] Habilidad ejecutada -> +{relic.effectValue} Escudo.");
                        NotifyRelicTriggered(relic);
                    }
                    break;

                case RelicEffectType.ExtraDieOnFirstAbilityExecuted:
                    if (isFirstAbility && dm != null)
                    {
                        dm.GrantExtraDiceForCurrentTurn(relic.effectValue);
                        Debug.Log($"[Reliquia: {relic.relicName}] 1ª habilidad ejecutada -> +{relic.effectValue} dado(s) d6 extra.");
                        NotifyRelicTriggered(relic);
                    }
                    break;

                case RelicEffectType.HealOnSixUsed:
                    if (sixesCount > 0 && playerHp != null && !playerHp.IsDead)
                    {
                        int healTotal = sixesCount * relic.effectValue;
                        playerHp.Heal(healTotal);
                        Debug.Log($"[Reliquia: {relic.relicName}] {sixesCount} dado(s) de 6 -> +{healTotal} HP.");
                        NotifyRelicTriggered(relic);
                    }
                    break;
            }
        }
    }

    private void HandleRouletteResultSelected(AbilitySO selectedAbility)
    {
        if (selectedAbility == null || !selectedAbility.GrantsShield()) return;

        DiceManager dm = FindFirstObjectByType<DiceManager>();
        if (dm == null) return;

        foreach (RelicSO relic in activeRelics)
        {
            if (relic == null) continue;
            if (relic.effectType == RelicEffectType.ExtraDiceOnShieldRoulette && relic.effectValue > 0)
            {
                dm.GrantExtraDiceForCurrentTurn(relic.effectValue);
                Debug.Log($"[Reliquia: {relic.relicName}] Ruleta en habilidad de Escudo ({selectedAbility.abilityName}) -> +{relic.effectValue} dado(s) d6 adicional(es).");
                NotifyRelicTriggered(relic);
            }
        }
    }

    public RelicSO GrantRandomRelic(bool includeBossRarity = false)
    {
        InitializeCatalogIfNeeded();
        List<RelicSO> pool = allRelicsCatalog.FindAll(r =>
            r != null &&
            !HasRelic(r) &&
            (includeBossRarity || r.rarity != RelicRarity.Boss));

        if (pool.Count == 0)
        {
            pool = allRelicsCatalog.FindAll(r => r != null && !HasRelic(r));
        }
        if (pool.Count == 0) return null;

        RelicSO chosen = pool[UnityEngine.Random.Range(0, pool.Count)];
        AddRelic(chosen);
        NotifyRelicTriggered(chosen);
        return chosen;
    }

    // --- Recompensas de Jefe y Tienda ---

    public RelicSO RewardBossRelic(bool includeBossRarity = true)
    {
        InitializeCatalogIfNeeded();

        List<RelicSO> candidates = allRelicsCatalog.FindAll(r =>
            r != null &&
            !HasRelic(r) &&
            (r.rarity == RelicRarity.Rare || (includeBossRarity && r.rarity == RelicRarity.Boss)));

        if (candidates.Count == 0)
        {
            candidates = allRelicsCatalog.FindAll(r => r != null && !HasRelic(r));
        }

        if (candidates.Count == 0) return null;

        RelicSO chosen = candidates[UnityEngine.Random.Range(0, candidates.Count)];
        AddRelic(chosen);
        return chosen;
    }

    public List<RelicSO> GetAvailableShopRelics(int maxOffers = 2)
    {
        InitializeCatalogIfNeeded();
        List<RelicSO> available = allRelicsCatalog.FindAll(r => r != null && !HasRelic(r) && r.rarity != RelicRarity.Boss);
        if (available.Count <= maxOffers) return available;

        List<RelicSO> result = new List<RelicSO>();
        for (int i = 0; i < maxOffers && available.Count > 0; i++)
        {
            int idx = UnityEngine.Random.Range(0, available.Count);
            result.Add(available[idx]);
            available.RemoveAt(idx);
        }
        return result;
    }

    public bool TryBuyRelic(RelicSO relic)
    {
        if (relic == null || HasRelic(relic) || GameManager.Instance == null) return false;
        if (GameManager.Instance.gold < relic.shopPrice) return false;

        GameManager.Instance.gold -= relic.shopPrice;
        AddRelic(relic);
        AudioManager.Instance?.PlayShopBuySound();
        GameManager.Instance.SaveRun();
        return true;
    }
}
