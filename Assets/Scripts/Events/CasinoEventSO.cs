using System;
using System.Collections.Generic;
using UnityEngine;

public enum CasinoEventOutcomeType
{
    None,
    GainGold,
    LoseGold,
    HealHP,
    LoseHP,
    IncreaseMaxHP,
    GrantRandomRelic,
    UpgradeRandomAbility,
    RemoveAbilityFromDeck,
    GrantRandomConsumableDice,
    GrantMasterIronDice,
    GainGoldAndLoseHP
}

[Serializable]
public class EventChoice
{
    public string choiceLabel = "Aceptar la apuesta";
    [Tooltip("Coste directo en Oro para poder elegir esta opción.")]
    [Min(0)] public int goldCost = 0;
    [Tooltip("Si se marca, exige tener más de 4 habilidades para poder eliminar una.")]
    public bool requiresRemovableAbility = false;
    [Tooltip("Si se marca, exige tener al menos 1 habilidad sin mejorar (+).")]
    public bool requiresUpgradeableAbility = false;

    [Header("Mecánica de Apuesta con Dado (1d6)")]
    public bool isDiceGamble = false;
    [Range(2, 6)] public int minRollForSuccess = 4;

    [Header("Resultado Directo (o Éxito si es Apuesta >= umbral)")]
    public CasinoEventOutcomeType successOutcome = CasinoEventOutcomeType.GainGold;
    public int successAmount = 20;
    public int successSecondaryAmount = 0;
    [TextArea(2, 3)]
    public string successResultText = "¡La fortuna del casino juega a tu favor!";

    [Header("Resultado de Fallo (solo si es Apuesta < umbral)")]
    public CasinoEventOutcomeType failOutcome = CasinoEventOutcomeType.LoseHP;
    public int failAmount = 10;
    public int failSecondaryAmount = 0;
    [TextArea(2, 3)]
    public string failResultText = "Los dados caen en tu contra y pagas el precio...";
}

[CreateAssetMenu(fileName = "NewCasinoEvent", menuName = "LudoGoblin/CasinoEvent")]
public class CasinoEventSO : ScriptableObject
{
    [Header("Datos Narrativos del Evento")]
    public string eventId;
    public string eventTitle = "Mesa Misteriosa del Casino";
    [TextArea(3, 6)]
    public string narrativeDescription = "Un crupier encapuchado te invita a probar suerte con un único dado carmesí...";
    public Sprite illustration;

    [Header("Opciones de Decisión")]
    public List<EventChoice> choices = new List<EventChoice>();

    public string GetId()
    {
        return string.IsNullOrEmpty(eventId) ? name : eventId;
    }

    public bool CanSelectChoice(EventChoice choice, out string reasonIfBlocked)
    {
        reasonIfBlocked = "";
        if (choice == null || GameManager.Instance == null) return false;

        GameManager gm = GameManager.Instance;
        if (choice.goldCost > 0 && gm.gold < choice.goldCost)
        {
            reasonIfBlocked = $"Requiere {choice.goldCost} Oro";
            return false;
        }
        if (choice.requiresRemovableAbility && gm.ownedAbilities.Count <= 4)
        {
            reasonIfBlocked = "Mínimo 4 habilidades";
            return false;
        }
        if (choice.requiresUpgradeableAbility && gm.GetUpgradeableAbilities().Count == 0)
        {
            reasonIfBlocked = "Todas ya están mejoradas (+)";
            return false;
        }

        return true;
    }

    public static void ApplyOutcome(
        CasinoEventOutcomeType outcome,
        int amount,
        int secondaryAmount,
        out string mechanicalSummary,
        out bool playerDied)
    {
        mechanicalSummary = "";
        playerDied = false;

        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        switch (outcome)
        {
            case CasinoEventOutcomeType.None:
                mechanicalSummary = "Sin cambios.";
                break;

            case CasinoEventOutcomeType.GainGold:
                gm.gold += Mathf.Max(0, amount);
                AudioManager.Instance?.PlayShopBuySound();
                mechanicalSummary = $"<color=#FFD700>+{amount} Oro</color>";
                break;

            case CasinoEventOutcomeType.LoseGold:
                int lostGold = Mathf.Min(gm.gold, Mathf.Max(0, amount));
                gm.gold -= lostGold;
                mechanicalSummary = $"<color=#FF7777>-{lostGold} Oro</color>";
                break;

            case CasinoEventOutcomeType.HealHP:
                int prevHp = gm.playerCurrentHealth;
                gm.playerCurrentHealth = Mathf.Min(gm.playerMaxHealth, gm.playerCurrentHealth + Mathf.Max(0, amount));
                AudioManager.Instance?.PlayHealSound();
                mechanicalSummary = $"<color=#66FF88>+{gm.playerCurrentHealth - prevHp} HP</color>";
                break;

            case CasinoEventOutcomeType.LoseHP:
                gm.playerCurrentHealth = Mathf.Max(0, gm.playerCurrentHealth - Mathf.Max(0, amount));
                AudioManager.Instance?.PlayHurtSound();
                mechanicalSummary = $"<color=#FF5555>-{amount} HP</color>";
                if (gm.playerCurrentHealth <= 0) playerDied = true;
                break;

            case CasinoEventOutcomeType.IncreaseMaxHP:
                int bonusMax = Mathf.Max(1, amount);
                gm.playerMaxHealth += bonusMax;
                gm.playerCurrentHealth = Mathf.Min(gm.playerMaxHealth, gm.playerCurrentHealth + bonusMax);
                AudioManager.Instance?.PlayHealSound();
                mechanicalSummary = $"<color=#66FF88>+{bonusMax} Vida Máxima</color>";
                break;

            case CasinoEventOutcomeType.GrantRandomRelic:
                RelicSO relic = RelicManager.Instance != null ? RelicManager.Instance.GrantRandomRelic(includeBossRarity: false) : null;
                if (relic != null)
                {
                    AudioManager.Instance?.PlayVictorySound();
                    mechanicalSummary = $"<color=#55DDFF>¡Reliquia obtenida: {relic.relicName}!</color>";
                }
                else
                {
                    gm.gold += 30;
                    mechanicalSummary = "<color=#FFD700>+30 Oro (ya posees todas las reliquias)</color>";
                }
                break;

            case CasinoEventOutcomeType.UpgradeRandomAbility:
                AbilitySO upgraded = gm.UpgradeRandomAbility();
                if (upgraded != null)
                {
                    AudioManager.Instance?.PlayVictorySound();
                    mechanicalSummary = $"<color=#55FF66>¡Habilidad mejorada a {upgraded.GetDisplayName(richText: false)}!</color>";
                }
                else
                {
                    gm.gold += 20;
                    mechanicalSummary = "<color=#FFD700>+20 Oro (todas tus habilidades ya eran +)</color>";
                }
                break;

            case CasinoEventOutcomeType.RemoveAbilityFromDeck:
                if (gm.ownedAbilities.Count > 4)
                {
                    // Prioriza eliminar una habilidad básica sin mejorar
                    AbilitySO candidate = gm.ownedAbilities.Find(a => a != null && !a.isUpgraded);
                    if (candidate == null) candidate = gm.ownedAbilities[gm.ownedAbilities.Count - 1];
                    string removedName = candidate != null ? candidate.GetDisplayName(richText: false) : "Habilidad";
                    if (gm.RemoveAbilityFromInventory(candidate))
                    {
                        mechanicalSummary = $"<color=#FFCC66>Eliminada de tu ruleta/inventario: {removedName}</color>";
                    }
                }
                else
                {
                    mechanicalSummary = "No puedes tener menos de 4 habilidades.";
                }
                break;

            case CasinoEventOutcomeType.GrantRandomConsumableDice:
                if (gm.consumableDiceCatalog.Count > 0)
                {
                    int diceCount = Mathf.Max(1, amount);
                    List<string> gainedNames = new List<string>();
                    for (int n = 0; n < diceCount; n++)
                    {
                        int idx = UnityEngine.Random.Range(0, gm.consumableDiceCatalog.Count);
                        gm.consumableDiceCatalog[idx].count++;
                        gainedNames.Add(gm.consumableDiceCatalog[idx].DisplayName);
                    }
                    AudioManager.Instance?.PlaySpecialDiceUseSound();
                    mechanicalSummary = $"<color=#88EEFF>+{string.Join(", +", gainedNames)}</color>";
                }
                break;

            case CasinoEventOutcomeType.GrantMasterIronDice:
                ConsumableDiceEntry master = gm.consumableDiceCatalog.Find(c => c != null && (c.Id == "iron_master" || c.DisplayName.Contains("Maestro")));
                if (master == null && gm.consumableDiceCatalog.Count > 0) master = gm.consumableDiceCatalog[gm.consumableDiceCatalog.Count - 1];
                if (master != null)
                {
                    master.count++;
                    AudioManager.Instance?.PlaySpecialDiceUseSound();
                    mechanicalSummary = $"<color=#88EEFF>+1 {master.DisplayName}</color>";
                }
                break;

            case CasinoEventOutcomeType.GainGoldAndLoseHP:
                gm.gold += Mathf.Max(0, amount);
                int hpLoss = Mathf.Max(0, secondaryAmount);
                gm.playerCurrentHealth = Mathf.Max(1, gm.playerCurrentHealth - hpLoss);
                AudioManager.Instance?.PlayShopBuySound();
                mechanicalSummary = $"<color=#FFD700>+{amount} Oro</color> | <color=#FF5555>-{hpLoss} HP</color>";
                break;
        }

        if (!playerDied)
        {
            gm.SaveRun();
        }
    }
}
