using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(HealthSystem))] // Obliga a que el objeto tenga HealthSystem
public class EnemyController : MonoBehaviour
{
    [Header("Datos de ScriptableObject")]
    public EnemySO enemyData;

    [Header("Identificación")]
    public string enemyName = "Rey Goblin";
    public EnemyType enemyType = EnemyType.Normal;
    public bool isEliteInstance = false;

    [Header("Estadísticas de Combate")]
    public int baseAttackDamage = 10;
    public int defendShieldAmount = 5;
    public int poisonStacksToApply = 3;
    public int eliteBonusDamage = 0;

    [Header("Patrones e Intención Anticipada (Slay the Spire)")]
    [Tooltip("Lista opcional de patrones si no se usa EnemySO.")]
    public List<EnemyAction> customPatterns = new List<EnemyAction>();
    [Tooltip("Próxima acción decidida al inicio del turno de Kael.")]
    public EnemyAction nextPlannedAction;

    public event System.Action<EnemyAction> OnIntentChanged;

    [Header("Pesos de IA de Respaldo")]
    [Range(0, 100)] public int attackWeight = 60;
    [Range(0, 100)] public int defendWeight = 20;
    [Range(0, 100)] public int poisonWeight = 20;

    [Header("Animación SPUM")]
    public Animator unitAnimator;

    private HealthSystem healthSystem;
    private GameObject instantiatedSpumObj;

    public HealthSystem Health => healthSystem;
    public string LastActionDescription { get; private set; } = "";

    private void Awake()
    {
        healthSystem = GetComponent<HealthSystem>();
        if (unitAnimator == null && healthSystem != null)
        {
            unitAnimator = healthSystem.unitAnimator;
        }
    }

    private void OnEnable()
    {
        if (healthSystem == null) healthSystem = GetComponent<HealthSystem>();
        if (healthSystem != null)
        {
            healthSystem.OnHealthChanged += HandleEnemyHealthOrStatusChanged;
        }
    }

    private void OnDisable()
    {
        if (healthSystem != null)
        {
            healthSystem.OnHealthChanged -= HandleEnemyHealthOrStatusChanged;
        }
    }

    private void HandleEnemyHealthOrStatusChanged()
    {
        // Recalcula la UI de intención en vivo si el enemigo recibe Debilidad o Aturdimiento
        OnIntentChanged?.Invoke(nextPlannedAction);
    }

    public void ApplyEliteScaling()
    {
        if (enemyType == EnemyType.Boss) return;
        isEliteInstance = true;

        // Si el EnemySO ya fue diseñado específicamente como Élite, no duplicamos su vida base
        if (enemyData != null && enemyData.enemyType == EnemyType.Elite)
        {
            return;
        }

        eliteBonusDamage += 2;
        if (healthSystem == null) healthSystem = GetComponent<HealthSystem>();
        if (healthSystem != null)
        {
            int scaledHp = Mathf.RoundToInt(healthSystem.MaxHealth * 1.35f);
            healthSystem.InitializeHealth(scaledHp, scaledHp);
            if (enemyData != null && enemyData.baseShield > 0)
            {
                healthSystem.AddShield(enemyData.baseShield + 2);
            }
        }
    }

    /// <summary>
    /// Escala las estadísticas del enemigo según el Piso actual del Casino-Mazmorra (Pisos 1, 2 y 3).
    /// </summary>
    public void ApplyFloorScaling(int floorNumber)
    {
        int clampedFloor = Mathf.Clamp(floorNumber, 1, 3);
        if (clampedFloor <= 1) return;

        int bonusDmg = (clampedFloor - 1) * 2;
        float hpMultiplier = 1f + ((clampedFloor - 1) * 0.22f);

        eliteBonusDamage += bonusDmg;
        if (healthSystem == null) healthSystem = GetComponent<HealthSystem>();
        if (healthSystem != null)
        {
            int currentShieldSaved = healthSystem.CurrentShield;
            int scaledHp = Mathf.RoundToInt(healthSystem.MaxHealth * hpMultiplier);
            healthSystem.InitializeHealth(scaledHp, scaledHp);
            if (currentShieldSaved > 0)
            {
                healthSystem.AddShield(currentShieldSaved + (clampedFloor - 1) * 2);
            }
        }
    }

    /// <summary>
    /// Inicializa y configura al enemigo usando un EnemySO (Nombre, Vida, Movimientos y Prefab SPUM).
    /// </summary>
    public void SetupEnemy(EnemySO data)
    {
        if (data == null) return;

        enemyData = data;
        enemyName = data.enemyName;
        enemyType = data.enemyType;
        isEliteInstance = data.enemyType == EnemyType.Elite;
        eliteBonusDamage = 0;

        if (healthSystem == null) healthSystem = GetComponent<HealthSystem>();
        if (healthSystem != null)
        {
            healthSystem.InitializeHealth(data.maxHealth, data.maxHealth);
            if (data.baseShield > 0)
            {
                healthSystem.AddShield(data.baseShield);
            }
        }

        // Instanciar / actualizar el prefab SPUM si se ha definido
        if (data.SPUM != null)
        {
            Vector3 spumPos = Vector3.zero;
            Quaternion spumRot = Quaternion.identity;
            Vector3 spumScale = new Vector3(2f, 2f, 1f);
            bool foundExistingTransform = false;

            // Destruir instancia previa de SPUM si existiera
            if (instantiatedSpumObj != null)
            {
                spumPos = instantiatedSpumObj.transform.localPosition;
                spumRot = instantiatedSpumObj.transform.localRotation;
                spumScale = instantiatedSpumObj.transform.localScale;
                foundExistingTransform = true;
                Destroy(instantiatedSpumObj);
                instantiatedSpumObj = null;
            }

            // Ocultar o desactivar el SPUM por defecto de la escena para que no se superpongan
            for (int i = 0; i < transform.childCount; i++)
            {
                Transform child = transform.GetChild(i);
                if (child.name.Contains("SPUM") || child.GetComponentInChildren<Animator>() != null)
                {
                    if (!foundExistingTransform)
                    {
                        spumPos = child.localPosition;
                        spumRot = child.localRotation;
                        spumScale = child.localScale;
                        foundExistingTransform = true;
                    }
                    child.gameObject.SetActive(false);
                }
            }

            instantiatedSpumObj = Instantiate(data.SPUM, transform);
            instantiatedSpumObj.name = $"SPUM_{data.enemyName}";
            instantiatedSpumObj.transform.localPosition = spumPos;
            instantiatedSpumObj.transform.localRotation = spumRot;
            instantiatedSpumObj.transform.localScale = spumScale;

            unitAnimator = instantiatedSpumObj.GetComponentInChildren<Animator>();
            if (healthSystem != null)
            {
                healthSystem.unitAnimator = unitAnimator;
            }
        }
        else
        {
            // Si el ScriptableObject no tiene SPUM asignado, aseguramos el de la escena
            if (unitAnimator == null && healthSystem != null)
            {
                unitAnimator = healthSystem.unitAnimator;
            }
            if (unitAnimator == null)
            {
                unitAnimator = GetComponentInChildren<Animator>();
            }
            if (healthSystem != null && healthSystem.unitAnimator == null)
            {
                healthSystem.unitAnimator = unitAnimator;
            }
        }
    }

    // 1. Método principal para recibir daño directo desde las habilidades
    public void ReceiveAttack(int incomingDamage)
    {
        if (healthSystem == null || healthSystem.IsDead) return;

        // HealthSystem ya calcula Vulnerabilidad (+50%) y absorción por Escudo
        healthSystem.TakeDamage(incomingDamage);
    }

    // 2. Método para aplicar una lista de efectos de estado desde AbilitySO
    public void ApplyStatusEffects(List<StatusEffect> effects)
    {
        if (healthSystem == null || healthSystem.IsDead) return;
        healthSystem.ApplyStatusEffects(effects);
    }

    public void ApplySingleStatusEffect(StatusEffectType type, int stacksOrDuration)
    {
        if (healthSystem == null || healthSystem.IsDead) return;
        healthSystem.ApplyStatusEffect(type, stacksOrDuration);
    }

    // 3. Llamado por TurnManager al inicio/final del turno del enemigo
    public void ProcessStartOfTurnEffects()
    {
        if (healthSystem == null || healthSystem.IsDead) return;
        healthSystem.ProcessStartOfTurnEffects();
    }

    public void ProcessEndOfTurnEffects()
    {
        if (healthSystem == null || healthSystem.IsDead) return;
        healthSystem.ProcessEndOfTurnEffects();
    }

    /// <summary>
    /// Decide por adelantado la próxima acción que ejecutará el enemigo y notifica a EnemyIntentUI.
    /// </summary>
    public EnemyAction PlanNextAction()
    {
        if (healthSystem != null && healthSystem.IsDead)
        {
            nextPlannedAction = null;
            OnIntentChanged?.Invoke(null);
            return null;
        }

        if (enemyData != null && enemyData.moves != null && enemyData.moves.Count > 0)
        {
            nextPlannedAction = enemyData.ChooseAction();
        }
        else if (customPatterns != null && customPatterns.Count > 0)
        {
            int totalW = 0;
            for (int i = 0; i < customPatterns.Count; i++) totalW += Mathf.Max(1, customPatterns[i].weight);
            int rollW = Random.Range(0, Mathf.Max(1, totalW));
            int acc = 0;
            nextPlannedAction = customPatterns[0];
            for (int i = 0; i < customPatterns.Count; i++)
            {
                acc += Mathf.Max(1, customPatterns[i].weight);
                if (rollW < acc)
                {
                    nextPlannedAction = customPatterns[i];
                    break;
                }
            }
        }
        else
        {
            int totalWeight = Mathf.Max(1, attackWeight + defendWeight + poisonWeight);
            int roll = Random.Range(0, totalWeight);
            if (roll < attackWeight)
            {
                nextPlannedAction = new EnemyAction
                {
                    actionName = "Ataque Directo",
                    actionType = EnemyActionType.Attack,
                    value = baseAttackDamage,
                    description = "Ataca directamente a Kael."
                };
            }
            else if (roll < attackWeight + defendWeight)
            {
                nextPlannedAction = new EnemyAction
                {
                    actionName = "Postura Defensiva",
                    actionType = EnemyActionType.Defend,
                    value = defendShieldAmount,
                    description = "Genera Escudo temporal."
                };
            }
            else
            {
                nextPlannedAction = new EnemyAction
                {
                    actionName = "Toxina Goblin",
                    actionType = EnemyActionType.Poison,
                    value = poisonStacksToApply,
                    poisonStacks = poisonStacksToApply,
                    description = "Envenena a Kael."
                };
            }
        }

        OnIntentChanged?.Invoke(nextPlannedAction);
        return nextPlannedAction;
    }

    public int GetRawActionDamage(EnemyAction action)
    {
        int raw = action != null ? action.value : baseAttackDamage;
        return Mathf.Max(0, raw + eliteBonusDamage);
    }

    public int GetEffectiveActionDamage(EnemyAction action)
    {
        return CalculateWeaknessDamage(GetRawActionDamage(action));
    }

    // 4. Ejecución de la acción planificada (nextPlannedAction) según Slay the Spire
    public void ExecuteAITurn(HealthSystem playerHealth)
    {
        if (healthSystem == null || healthSystem.IsDead || playerHealth == null || playerHealth.IsDead) return;

        // Al iniciar su propio turno, el escudo temporal del turno previo se renueva/limpia
        healthSystem.ClearShield();

        // Si está aturdido (Stun), pierde la acción de este turno
        if (healthSystem.HasStatusEffect(StatusEffectType.Stun))
        {
            LastActionDescription = $"¡{enemyName} está aturdido y pierde su turno!";
            Debug.Log(LastActionDescription);
            return;
        }

        if (nextPlannedAction == null)
        {
            PlanNextAction();
        }

        ExecuteAction(nextPlannedAction, playerHealth);
    }

    public void ExecuteAction(EnemyAction action, HealthSystem playerHealth)
    {
        if (action == null)
        {
            PerformAttack(playerHealth);
            return;
        }

        string animTrigger = string.IsNullOrEmpty(action.animationTrigger) ? "2_Attack" : action.animationTrigger;
        if (unitAnimator != null)
        {
            unitAnimator.SetTrigger(animTrigger);
        }

        switch (action.actionType)
        {
            case EnemyActionType.Attack:
            {
                int finalDamage = GetEffectiveActionDamage(action);
                AudioManager.Instance?.PlayAttackSound();
                LastActionDescription = $"{enemyName} usa {action.actionName} ({finalDamage} de daño).";
                playerHealth.TakeDamage(finalDamage);
                break;
            }
            case EnemyActionType.Defend:
            {
                healthSystem.AddShield(action.value);
                LastActionDescription = $"{enemyName} usa {action.actionName} (+{action.value} Escudo).";
                break;
            }
            case EnemyActionType.Poison:
            {
                AudioManager.Instance?.PlayAttackSound();
                int stacks = action.poisonStacks > 0 ? action.poisonStacks : action.value;
                playerHealth.ApplyStatusEffect(StatusEffectType.Poison, stacks);
                LastActionDescription = $"{enemyName} usa {action.actionName} (+{stacks} Veneno a Kael).";
                break;
            }
            case EnemyActionType.AttackAndPoison:
            case EnemyActionType.AttackAndStatus:
            {
                int finalDamage = GetEffectiveActionDamage(action);
                AudioManager.Instance?.PlayAttackSound();
                playerHealth.TakeDamage(finalDamage);
                int stacks = action.poisonStacks > 0 ? action.poisonStacks : 0;
                if (stacks > 0)
                {
                    playerHealth.ApplyStatusEffect(StatusEffectType.Poison, stacks);
                }
                if (action.statusEffects != null && action.statusEffects.Count > 0)
                {
                    playerHealth.ApplyStatusEffects(action.statusEffects);
                }
                LastActionDescription = stacks > 0
                    ? $"{enemyName} usa {action.actionName} ({finalDamage} daño y +{stacks} Veneno)."
                    : $"{enemyName} usa {action.actionName} ({finalDamage} daño y estado alterado).";
                break;
            }
            case EnemyActionType.Buff:
            {
                if (action.value > 0) healthSystem.AddShield(action.value);
                if (action.statusEffects != null && action.statusEffects.Count > 0)
                {
                    healthSystem.ApplyStatusEffects(action.statusEffects);
                }
                LastActionDescription = $"{enemyName} usa {action.actionName} para potenciarse.";
                break;
            }
            case EnemyActionType.Debuff:
            case EnemyActionType.ApplyStatus:
            {
                AudioManager.Instance?.PlayAttackSound();
                if (action.poisonStacks > 0)
                {
                    playerHealth.ApplyStatusEffect(StatusEffectType.Poison, action.poisonStacks);
                }
                if (action.statusEffects != null && action.statusEffects.Count > 0)
                {
                    playerHealth.ApplyStatusEffects(action.statusEffects);
                }
                else if (action.poisonStacks <= 0 && action.value > 0)
                {
                    playerHealth.ApplyStatusEffect(StatusEffectType.Weakness, action.value);
                }
                LastActionDescription = $"{enemyName} usa {action.actionName} aplicando estado alterado a Kael.";
                break;
            }
        }

        // Aplicar statusEffects complementarios en caso de ataque estándar con efecto
        if (action.statusEffects != null && action.statusEffects.Count > 0 &&
            action.actionType != EnemyActionType.Buff &&
            action.actionType != EnemyActionType.Debuff &&
            action.actionType != EnemyActionType.ApplyStatus &&
            action.actionType != EnemyActionType.AttackAndPoison &&
            action.actionType != EnemyActionType.AttackAndStatus)
        {
            playerHealth.ApplyStatusEffects(action.statusEffects);
        }

        Debug.Log(LastActionDescription);
    }

    private int CalculateWeaknessDamage(int rawDamage)
    {
        int finalDamage = rawDamage;
        if (healthSystem != null && healthSystem.HasStatusEffect(StatusEffectType.Weakness))
        {
            finalDamage = Mathf.RoundToInt(finalDamage * 0.5f);
            Debug.Log($"¡Debilidad reduce el ataque de {enemyName} a {finalDamage}!");
        }
        return finalDamage;
    }

    public void PerformAttack(HealthSystem playerHealth)
    {
        if (playerHealth == null || healthSystem == null || healthSystem.IsDead) return;

        if (unitAnimator != null)
        {
            unitAnimator.SetTrigger("2_Attack");
        }
        AudioManager.Instance?.PlayAttackSound();

        int finalDamage = CalculateWeaknessDamage(baseAttackDamage);
        LastActionDescription = $"{enemyName} ataca a Kael por {finalDamage} de daño.";
        Debug.Log(LastActionDescription);
        playerHealth.TakeDamage(finalDamage);
    }

    public void PerformDefend()
    {
        if (healthSystem == null || healthSystem.IsDead) return;

        healthSystem.AddShield(defendShieldAmount);
        LastActionDescription = $"{enemyName} adopta postura defensiva (+{defendShieldAmount} Escudo).";
        Debug.Log(LastActionDescription);
    }

    public void PerformPoisonAttack(HealthSystem playerHealth)
    {
        if (playerHealth == null || healthSystem == null || healthSystem.IsDead) return;

        if (unitAnimator != null)
        {
            unitAnimator.SetTrigger("2_Attack");
        }
        AudioManager.Instance?.PlayAttackSound();

        playerHealth.ApplyStatusEffect(StatusEffectType.Poison, poisonStacksToApply);
        LastActionDescription = $"{enemyName} lanza toxina a Kael (+{poisonStacksToApply} Veneno).";
        Debug.Log(LastActionDescription);
    }
}
