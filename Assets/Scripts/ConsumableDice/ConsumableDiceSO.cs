using UnityEngine;

[CreateAssetMenu(fileName = "NewConsumableDice", menuName = "LudoGoblin/Consumable Dice")]
public class ConsumableDiceSO : ScriptableObject
{
    [Header("Identidad")]
    public string id;
    public string diceName = "Dado Especial";
    public Sprite icon;

    [Header("Dado Generado")]
    [Tooltip("Si está marcado, genera siempre el valor fijo. Si no, lanza un dado de N caras (1..diceSides).")]
    public bool isFixedValue = false;
    [Min(1)] public int diceSides = 6;
    [Min(1)] public int fixedValue = 1;

    [Header("Acción y Cantidad")]
    public SpecialDiceBonusType actionType = SpecialDiceBonusType.IronArmor;
    [Tooltip("Si está marcado, la cantidad de la acción será el valor del dado (+ actionAmount). Si no, será exactamente actionAmount.")]
    public bool useDiceValueAsActionAmount = true;
    [Min(0)] public int actionAmount = 0;

    [Header("Descripción (Hover y Tienda)")]
    [TextArea(2, 4)]
    public string description;

    [Header("Tienda y Run")]
    [Min(0)] public int price = 15;
    [Min(0)] public int startingCount = 0;

    public string GetId()
    {
        return string.IsNullOrEmpty(id) ? name : id;
    }

    public int RollValue()
    {
        return isFixedValue ? Mathf.Max(1, fixedValue) : Random.Range(1, Mathf.Max(1, diceSides) + 1);
    }

    public int CalculateActionAmount(int rolledDiceValue)
    {
        return useDiceValueAsActionAmount
            ? Mathf.Max(0, rolledDiceValue + actionAmount)
            : Mathf.Max(0, actionAmount);
    }

    public string GetShortTag()
    {
        return isFixedValue ? $"Fijo {fixedValue}" : $"d{diceSides}";
    }

    public string GetDiceRollSummary()
    {
        return isFixedValue ? $"Valor fijo: {fixedValue}" : $"Dado: 1d{diceSides}";
    }

    public string GetActionSummary()
    {
        string amountText = useDiceValueAsActionAmount
            ? (actionAmount > 0 ? $"Valor del dado + {actionAmount}" : "Valor del dado")
            : actionAmount.ToString();

        return actionType switch
        {
            SpecialDiceBonusType.IronArmor => $"Armadura: +{amountText}",
            SpecialDiceBonusType.HealBasic => $"Curación: +{amountText} HP",
            SpecialDiceBonusType.HealSuperiorCleanse => $"Curación: +{amountText} HP y limpia estados negativos",
            SpecialDiceBonusType.PoisonEnemy => $"Veneno al enemigo: +{amountText}",
            _ => "Sin efecto adicional"
        };
    }

    public string GetHoverTooltipText()
    {
        string stats = $"{GetDiceRollSummary()} | {GetActionSummary()}";
        if (string.IsNullOrWhiteSpace(description))
        {
            return $"<b>{diceName}</b>\n<color=#88EEFF>{stats}</color>";
        }

        return $"<b>{diceName}</b>\n<color=#88EEFF>{stats}</color>\n<color=#E6E6E6>{description}</color>";
    }
}
