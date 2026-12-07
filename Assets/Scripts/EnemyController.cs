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

    [Header("Estadísticas de Combate")]
    public int baseAttackDamage = 10;
    public int defendShieldAmount = 5;
    public int poisonStacksToApply = 3;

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

    /// <summary>
    /// Inicializa y configura al enemigo usando un EnemySO (Nombre, Vida, Movimientos y Prefab SPUM).
    /// </summary>
    public void SetupEnemy(EnemySO data)
    {
        if (data == null) return;

        enemyData = data;
        enemyName = data.enemyName;
        enemyType = data.enemyType;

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

    // 4. Selección y ejecución de acción de IA según EnemySO o pesos de respaldo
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

        // Si el enemigo tiene movimientos configurados en su ScriptableObject, elegimos uno
        if (enemyData != null && enemyData.moves != null && enemyData.moves.Count > 0)
        {
            EnemyAction chosenAction = enemyData.ChooseAction();
            ExecuteAction(chosenAction, playerHealth);
            return;
        }

        // Fallback clásico según pesos si no se usan movimientos de EnemySO
        int totalWeight = Mathf.Max(1, attackWeight + defendWeight + poisonWeight);
        int roll = Random.Range(0, totalWeight);

        if (roll < attackWeight)
        {
            PerformAttack(playerHealth);
        }
        else if (roll < attackWeight + defendWeight)
        {
            PerformDefend();
        }
        else
        {
            PerformPoisonAttack(playerHealth);
        }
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
                int finalDamage = CalculateWeaknessDamage(action.value);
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
            {
                int finalDamage = CalculateWeaknessDamage(action.value);
                AudioManager.Instance?.PlayAttackSound();
                playerHealth.TakeDamage(finalDamage);
                int stacks = action.poisonStacks > 0 ? action.poisonStacks : 2;
                playerHealth.ApplyStatusEffect(StatusEffectType.Poison, stacks);
                LastActionDescription = $"{enemyName} usa {action.actionName} ({finalDamage} daño y +{stacks} Veneno).";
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
            {
                AudioManager.Instance?.PlayAttackSound();
                if (action.statusEffects != null && action.statusEffects.Count > 0)
                {
                    playerHealth.ApplyStatusEffects(action.statusEffects);
                }
                LastActionDescription = $"{enemyName} usa {action.actionName} para debilitar a Kael.";
                break;
            }
        }

        // Aplicar statusEffects complementarios en caso de ataque estándar con efecto
        if (action.statusEffects != null && action.statusEffects.Count > 0 &&
            action.actionType != EnemyActionType.Buff && action.actionType != EnemyActionType.Debuff)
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
