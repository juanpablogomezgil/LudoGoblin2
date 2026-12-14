using UnityEngine;

public enum RelicRarity
{
    Common,
    Rare,
    Boss
}

public enum RelicTrigger
{
    StartCombat,
    PlayerTurnStart,
    PassiveDuringTurn,
    PlayerTurnEnd,
    OnSpecificTurn,
    OnConsumableDiceUsed,
    OnAbilityExecuted,
    OnRouletteResult
}

public enum RelicEffectType
{
    IncreaseMaxHealth,
    BonusRouletteSpins,
    BonusDicePool,
    GainShield,
    ApplyVulnerabilityToEnemy,
    ApplyPoisonToEnemy,
    HealPlayer,
    ShieldPerUnusedDice,
    GoldOnConsumableDice,
    ExtraDamagePerSixRolled,
    ExtraDiceOnShieldRoulette,
    ExtraDamagePerLowDie,
    SecondAbilityBonusDamage,
    PoisonOnAnyDamageAbility,
    ShieldOnAnyAbilityExecuted,
    ExtraDieOnFirstAbilityExecuted,
    HealOnSixUsed,
    GoldPerUnusedDie
}

[CreateAssetMenu(fileName = "NewRelic", menuName = "LudoGoblin/Relic")]
public class RelicSO : ScriptableObject
{
    [Header("Información Base")]
    public string id;
    public string relicName = "Nueva Reliquia";
    [TextArea(2, 4)]
    public string description;
    public Sprite icon;
    public RelicRarity rarity = RelicRarity.Common;

    [Header("Activación")]
    public RelicTrigger trigger = RelicTrigger.StartCombat;
    [Tooltip("Solo aplica si Trigger es OnSpecificTurn (ej. Turno 1).")]
    [Min(1)] public int targetTurn = 1;

    [Header("Efecto")]
    public RelicEffectType effectType = RelicEffectType.GainShield;
    public int effectValue = 3;

    [Header("Tienda")]
    [Min(0)] public int shopPrice = 45;

    public string GetId()
    {
        return string.IsNullOrEmpty(id) ? name : id;
    }

    public string GetRarityColorHex()
    {
        return rarity switch
        {
            RelicRarity.Common => "#D0D8E0",
            RelicRarity.Rare => "#55BBFF",
            RelicRarity.Boss => "#FFB833",
            _ => "#FFFFFF"
        };
    }

    public string GetTooltipText()
    {
        string color = GetRarityColorHex();
        return $"<color={color}><b>{relicName}</b></color> <size=80%>({rarity})</size>\n<color=#E6E6E6>{description}</color>";
    }
}
