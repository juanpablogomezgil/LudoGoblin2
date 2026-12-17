using UnityEngine;
using System.Collections.Generic;

public enum RequirementType
{
    ExactValue,
    MinimumValue,
    MaximumValue,
    SumExactly,
    EvenSum,
    OddSum,
    MatchingPair
}

public enum StatusEffectType
{
    Poison,         
    Stun,           
    Weakness,       
    Vulnerability   
}

[System.Serializable] 
public struct StatusEffect
{
    public StatusEffectType effectType;
    public int durationOrStacks; 
}

[CreateAssetMenu(fileName = "NewAbility", menuName = "LudoGoblin/Ability")]
public class AbilitySO : ScriptableObject
{
    [Header("Información Visual")]
    public string abilityName = "Habilidad";
    [TextArea(2, 4)]
    public string description;
    public Sprite icon;

    [Header("Requisitos de Activación")]
    public RequirementType requirement;
    public int targetValue = 1; 
    public int maxDiceSlots = 1; 

    [Header("Efectos Numéricos Base")]
    [Tooltip("Si se marca, el daño total será el valor de los dados sumado al Daño Base.")]
    public bool useDiceValueAsDamage; 
    public int baseDamageAmount;
    public bool useDiceValueAsHeal;
    public int healAmount;
    public bool useDiceValueAsShield;
    public int shieldAmount;

    [Header("Efectos de Estado (Buffs/Debuffs)")]
    public List<StatusEffect> statusEffects = new List<StatusEffect>();

    [Header("Sinergias Avanzadas")]
    [Tooltip("Suma el Escudo actual de Kael al daño de esta habilidad.")]
    public bool addCurrentShieldToDamage = false;
    [Tooltip("Daño extra por cada carga de Veneno que tenga actualmente el enemigo.")]
    public int damagePerEnemyPoisonStack = 0;
    [Tooltip("Dados d6 adicionales que se generan en el Dadopool al ejecutar esta habilidad.")]
    public int bonusDiceGrantedOnExecute = 0;
    [Tooltip("Cura a Kael un 50% del daño infligido por esta habilidad.")]
    public bool lifestealFromDamage = false;

    [Header("Sistema de Mejora (Upgrade +)")]
    [Tooltip("Indica si esta instancia ya ha sido mejorada (+).")]
    public bool isUpgraded = false;
    [Tooltip("Versión mejorada opcional en otro ScriptableObject. Si se deja vacío, se aplican los bonos inferiores.")]
    public AbilitySO upgradedVersion;
    [Tooltip("Reducción del requisito en MinimumValue (ej. -1 pasa de Suma >= 6 a >= 5) o aumento en MaximumValue.")]
    public int upgradeTargetValueDelta = 1;
    public int upgradeDamageBonus = 3;
    public int upgradeHealBonus = 3;
    public int upgradeShieldBonus = 3;
    public int upgradeStatusStacksBonus = 1;

    [HideInInspector]
    public string baseAbilityName;

    /// <summary>
    /// Devuelve el nombre base sin el sufijo '+' para guardado y búsqueda en catálogo.
    /// </summary>
    public string GetBaseAbilityName()
    {
        if (!string.IsNullOrEmpty(baseAbilityName))
        {
            return baseAbilityName;
        }

        string raw = string.IsNullOrEmpty(abilityName) ? name : abilityName;
        if (raw.EndsWith("+"))
        {
            return raw.Substring(0, raw.Length - 1).TrimEnd();
        }
        return raw;
    }

    /// <summary>
    /// Devuelve el nombre formateado para UI, añadiendo el '+' en verde si está mejorada.
    /// </summary>
    public string GetDisplayName(bool richText = true)
    {
        string baseName = GetBaseAbilityName();
        if (!isUpgraded) return baseName;
        return richText ? $"{baseName}<color=#55FF66><b>+</b></color>" : $"{baseName}+";
    }

    /// <summary>
    /// Crea una copia independiente en memoria (Instantiate) para no modificar nunca el asset en disco.
    /// </summary>
    public AbilitySO CreateRuntimeClone()
    {
        AbilitySO clone = Instantiate(this);
        clone.name = name;
        clone.baseAbilityName = GetBaseAbilityName();
        if (statusEffects != null)
        {
            clone.statusEffects = new List<StatusEffect>(statusEffects);
        }
        else
        {
            clone.statusEffects = new List<StatusEffect>();
        }
        return clone;
    }

    /// <summary>
    /// Mejora esta instancia en tiempo de ejecución (solo debe invocarse sobre clones creados con CreateRuntimeClone).
    /// </summary>
    public bool ApplyUpgrade()
    {
        if (isUpgraded) return false;

        string cleanBaseName = GetBaseAbilityName();

        if (upgradedVersion != null)
        {
            description = upgradedVersion.description;
            if (upgradedVersion.icon != null) icon = upgradedVersion.icon;
            requirement = upgradedVersion.requirement;
            targetValue = upgradedVersion.targetValue;
            maxDiceSlots = upgradedVersion.maxDiceSlots;
            useDiceValueAsDamage = upgradedVersion.useDiceValueAsDamage;
            baseDamageAmount = upgradedVersion.baseDamageAmount;
            useDiceValueAsHeal = upgradedVersion.useDiceValueAsHeal;
            healAmount = upgradedVersion.healAmount;
            useDiceValueAsShield = upgradedVersion.useDiceValueAsShield;
            shieldAmount = upgradedVersion.shieldAmount;
            statusEffects = upgradedVersion.statusEffects != null
                ? new List<StatusEffect>(upgradedVersion.statusEffects)
                : new List<StatusEffect>();
        }
        else
        {
            int reqStep = Mathf.Max(1, Mathf.Abs(upgradeTargetValueDelta));
            if (requirement == RequirementType.MinimumValue && targetValue > 2)
            {
                targetValue = Mathf.Max(2, targetValue - reqStep);
            }
            else if ((requirement == RequirementType.EvenSum || requirement == RequirementType.OddSum) && targetValue > 2)
            {
                targetValue = Mathf.Max(1, targetValue - 2);
            }
            else if (requirement == RequirementType.MaximumValue && targetValue < 12)
            {
                targetValue += reqStep;
            }

            bool boostedAnyPrimary = false;
            if (baseDamageAmount > 0 || useDiceValueAsDamage || addCurrentShieldToDamage)
            {
                baseDamageAmount += Mathf.Max(1, upgradeDamageBonus);
                boostedAnyPrimary = true;
            }
            if (damagePerEnemyPoisonStack > 0)
            {
                damagePerEnemyPoisonStack += 1;
                boostedAnyPrimary = true;
            }
            if (healAmount > 0 || useDiceValueAsHeal)
            {
                healAmount += Mathf.Max(1, upgradeHealBonus);
                boostedAnyPrimary = true;
            }
            if (shieldAmount > 0 || useDiceValueAsShield)
            {
                shieldAmount += Mathf.Max(1, upgradeShieldBonus);
                boostedAnyPrimary = true;
            }

            if (statusEffects != null && statusEffects.Count > 0 && upgradeStatusStacksBonus > 0)
            {
                for (int i = 0; i < statusEffects.Count; i++)
                {
                    StatusEffect se = statusEffects[i];
                    se.durationOrStacks += upgradeStatusStacksBonus;
                    statusEffects[i] = se;
                }
                boostedAnyPrimary = true;
            }

            if (!boostedAnyPrimary)
            {
                baseDamageAmount += Mathf.Max(2, upgradeDamageBonus);
            }
        }

        baseAbilityName = cleanBaseName;
        abilityName = $"{cleanBaseName}+";
        isUpgraded = true;
        return true;
    }

    public bool GrantsShield()
    {
        return shieldAmount > 0 || useDiceValueAsShield;
    }

    public bool DealsDamage()
    {
        return baseDamageAmount > 0 || useDiceValueAsDamage || addCurrentShieldToDamage || damagePerEnemyPoisonStack > 0;
    }

    public int GetDiceSum(int[] droppedDiceValues)
    {
        if (droppedDiceValues == null) return 0;
        int sum = 0;
        foreach (int val in droppedDiceValues) sum += val;
        return sum;
    }

    // 1. Método para validar si la jugada es legal
    public bool IsMoveValid(int[] droppedDiceValues)
    {
        if (droppedDiceValues == null || droppedDiceValues.Length == 0) return false;
        if (droppedDiceValues.Length > maxDiceSlots) return false;

        int sum = GetDiceSum(droppedDiceValues);

        return requirement switch
        {
            RequirementType.ExactValue => droppedDiceValues.Length == 1 && droppedDiceValues[0] == targetValue,
            RequirementType.MinimumValue => sum >= targetValue,
            RequirementType.MaximumValue => sum <= targetValue && droppedDiceValues.Length >= 1,
            RequirementType.SumExactly => sum == targetValue,
            RequirementType.EvenSum => (sum % 2 == 0) && sum >= Mathf.Max(2, targetValue),
            RequirementType.OddSum => (sum % 2 != 0) && sum >= Mathf.Max(1, targetValue),
            RequirementType.MatchingPair => droppedDiceValues.Length == 2 && droppedDiceValues[0] == droppedDiceValues[1],
            _ => false
        };
    }

    // Comprueba si ya es imposible cumplir el requisito añadiendo más dados positivos
    public bool IsImpossibleToComplete(int[] droppedDiceValues)
    {
        if (droppedDiceValues == null || droppedDiceValues.Length == 0) return false;

        int sum = GetDiceSum(droppedDiceValues);

        return requirement switch
        {
            RequirementType.ExactValue => droppedDiceValues[0] != targetValue,
            RequirementType.MaximumValue => sum > targetValue,
            RequirementType.SumExactly => sum > targetValue,
            RequirementType.MatchingPair => droppedDiceValues.Length >= 2 && droppedDiceValues[0] != droppedDiceValues[1],
            _ => false
        };
    }

    // 2. Método para calcular el daño en el momento que se ejecuta la habilidad
    public int CalculateDamage(int[] droppedDiceValues)
    {
        int totalDamage = baseDamageAmount;

        if (useDiceValueAsDamage && droppedDiceValues != null)
        {
            totalDamage += GetDiceSum(droppedDiceValues);
        }

        return totalDamage;
    }

    public int CalculateHeal(int[] droppedDiceValues)
    {
        int totalHeal = healAmount;
        if (useDiceValueAsHeal && droppedDiceValues != null)
        {
            totalHeal += GetDiceSum(droppedDiceValues);
        }
        return totalHeal;
    }

    public int CalculateShield(int[] droppedDiceValues)
    {
        int totalShield = shieldAmount;
        if (useDiceValueAsShield && droppedDiceValues != null)
        {
            totalShield += GetDiceSum(droppedDiceValues);
        }
        return totalShield;
    }

    public string GetRequirementSummary()
    {
        string slotsInfo = maxDiceSlots > 1 ? $" (hasta {maxDiceSlots} dados)" : " (1 dado)";
        return requirement switch
        {
            RequirementType.ExactValue => $"Dado exacto = {targetValue}",
            RequirementType.MinimumValue => $"Suma >= {targetValue}{slotsInfo}",
            RequirementType.MaximumValue => $"Suma <= {targetValue}{slotsInfo}",
            RequirementType.SumExactly => $"Suma exacta = {targetValue}{slotsInfo}",
            RequirementType.EvenSum => targetValue > 2 ? $"Suma PAR >= {targetValue}{slotsInfo}" : $"Suma PAR{slotsInfo}",
            RequirementType.OddSum => targetValue > 1 ? $"Suma IMPAR >= {targetValue}{slotsInfo}" : $"Suma IMPAR{slotsInfo}",
            RequirementType.MatchingPair => "Pareja de 2 dados iguales",
            _ => $"Requisito: {targetValue}"
        };
    }

    public string GetEffectSummary()
    {
        List<string> parts = new List<string>();

        if (baseDamageAmount > 0 && useDiceValueAsDamage)
            parts.Add($"Daño: {baseDamageAmount} + Dados");
        else if (useDiceValueAsDamage)
            parts.Add("Daño: Suma de Dados");
        else if (baseDamageAmount > 0)
            parts.Add($"Daño: {baseDamageAmount}");

        if (addCurrentShieldToDamage)
            parts.Add("+Escudo como Daño");

        if (damagePerEnemyPoisonStack > 0)
            parts.Add($"+{damagePerEnemyPoisonStack} Daño/Veneno");

        if (lifestealFromDamage)
            parts.Add("Robo Vida 50%");

        if (healAmount > 0 && useDiceValueAsHeal)
            parts.Add($"Cura: {healAmount} + Dados");
        else if (useDiceValueAsHeal)
            parts.Add("Cura: Suma de Dados");
        else if (healAmount > 0)
            parts.Add($"Cura: {healAmount} HP");

        if (shieldAmount > 0 && useDiceValueAsShield)
            parts.Add($"Escudo: {shieldAmount} + Dados");
        else if (useDiceValueAsShield)
            parts.Add("Escudo: Suma de Dados");
        else if (shieldAmount > 0)
            parts.Add($"Escudo: +{shieldAmount}");

        if (bonusDiceGrantedOnExecute > 0)
            parts.Add($"+{bonusDiceGrantedOnExecute}d6 Extra");

        if (statusEffects != null)
        {
            foreach (var ef in statusEffects)
            {
                string efName = ef.effectType switch
                {
                    StatusEffectType.Poison => "Veneno",
                    StatusEffectType.Vulnerability => "Vulnerabilidad",
                    StatusEffectType.Weakness => "Debilidad",
                    StatusEffectType.Stun => "Aturdir",
                    _ => ef.effectType.ToString()
                };
                parts.Add($"+{ef.durationOrStacks} {efName}");
            }
        }

        return parts.Count > 0 ? string.Join(" | ", parts) : description;
    }
}