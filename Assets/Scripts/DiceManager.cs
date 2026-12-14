using System;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class DiceManager : MonoBehaviour
{
    // Eventos desacoplados para sinergias de Reliquias y actualización en vivo de AbilitySlot
    public static event Action<ConsumableDiceSO> OnConsumableDiceUsed;
    public static event Action OnDicePoolChanged;

    [Header("Configuración del Dadopool")]
    public GameObject dicePrefab; // El Prefab de tu UI que tiene el DiceDraggable
    public Transform diceSpawnArea; // Un panel vacío en tu Canvas
    public int defaultDiceAmount = 3; // Tirada básica de Kael (3 a 5 según GDD)

    // Lista fundamental para rastrear qué dados están en la mesa y poder destruirlos
    private List<GameObject> activeDice = new List<GameObject>();
    private int pendingTurnBonusDice = 0;

    private void OnEnable()
    {
        OnDicePoolChanged += RefreshDiceHotkeyBadges;
        KeybindManager.OnKeybindsChanged += RefreshDiceHotkeyBadges;
    }

    private void OnDisable()
    {
        OnDicePoolChanged -= RefreshDiceHotkeyBadges;
        KeybindManager.OnKeybindsChanged -= RefreshDiceHotkeyBadges;
    }

    public static void NotifyDicePoolChanged()
    {
        OnDicePoolChanged?.Invoke();
    }

    public void RollAllDice()
    {
        ClearDice(); // Limpiamos la mesa por si quedaron dados del turno anterior

        AudioManager.Instance?.PlayDiceRoll();

        int bonusDice = RelicManager.Instance != null ? RelicManager.Instance.GetBonusDicePool() : 0;
        int extraFromSynergy = pendingTurnBonusDice;
        pendingTurnBonusDice = 0;
        int totalToRoll = Mathf.Max(1, defaultDiceAmount + bonusDice + extraFromSynergy);

        for (int i = 0; i < totalToRoll; i++)
        {
            SpawnDiceInternal(6, SpecialDiceBonusType.None, "", notifyChange: false);
        }
        
        Debug.Log($"Dadopool generado: {totalToRoll} dados lanzados (Base: {defaultDiceAmount}, Reliquias: +{bonusDice + extraFromSynergy}).");
        OnDicePoolChanged?.Invoke();
    }

    /// <summary>
    /// Otorga dados estándar (d6) adicionales en el turno actual (ej. Amuleto del Crupier).
    /// Si aún no se ha lanzado el Dadopool, los acumula para sumarlos a RollAllDice(); si ya estamos en PlayerTurn, los instancia al instante.
    /// </summary>
    public void GrantExtraDiceForCurrentTurn(int amount)
    {
        if (amount <= 0) return;

        TurnManager tm = FindFirstObjectByType<TurnManager>();
        if (tm != null && tm.state == BattleState.PlayerTurn)
        {
            for (int i = 0; i < amount; i++)
            {
                SpawnDiceInternal(6, SpecialDiceBonusType.None, "", notifyChange: false);
            }
            AudioManager.Instance?.PlayDiceRoll();
            OnDicePoolChanged?.Invoke();
        }
        else
        {
            pendingTurnBonusDice += amount;
        }
    }

    public int GetUnusedDiceCount()
    {
        int count = 0;
        foreach (GameObject dice in activeDice)
        {
            if (dice != null && dice.activeInHierarchy)
            {
                count++;
            }
        }
        return count;
    }

    public DiceDraggable SpawnDice(int sides, SpecialDiceBonusType bonus = SpecialDiceBonusType.None, string labelPrefix = "")
    {
        return SpawnDiceInternal(sides, bonus, labelPrefix, notifyChange: true);
    }

    private DiceDraggable SpawnDiceInternal(int sides, SpecialDiceBonusType bonus, string labelPrefix, bool notifyChange)
    {
        if (dicePrefab == null || diceSpawnArea == null) return null;

        int rollValue = UnityEngine.Random.Range(1, sides + 1);
        return SpawnFixedValueDiceInternal(rollValue, bonus, labelPrefix, notifyChange);
    }

    public DiceDraggable SpawnFixedValueDice(int fixedValue, SpecialDiceBonusType bonus = SpecialDiceBonusType.None, string labelPrefix = "")
    {
        return SpawnFixedValueDiceInternal(fixedValue, bonus, labelPrefix, notifyChange: true);
    }

    private DiceDraggable SpawnFixedValueDiceInternal(int fixedValue, SpecialDiceBonusType bonus, string labelPrefix, bool notifyChange)
    {
        if (dicePrefab == null || diceSpawnArea == null) return null;

        GameObject newDice = Instantiate(dicePrefab, diceSpawnArea);
        activeDice.Add(newDice);

        DiceDraggable result = null;
        if (newDice.TryGetComponent(out DiceDraggable draggable))
        {
            draggable.SetupDice(fixedValue, bonus, labelPrefix);
            result = draggable;
        }

        if (notifyChange) OnDicePoolChanged?.Invoke();
        return result;
    }

    public DiceDraggable SpawnConsumableDice(ConsumableDiceSO diceSO)
    {
        if (diceSO == null || dicePrefab == null || diceSpawnArea == null) return null;

        int rolledValue = diceSO.RollValue();
        GameObject newDice = Instantiate(dicePrefab, diceSpawnArea);
        activeDice.Add(newDice);

        DiceDraggable result = null;
        if (newDice.TryGetComponent(out DiceDraggable draggable))
        {
            draggable.SetupConsumableDice(rolledValue, diceSO);
            result = draggable;
        }

        OnConsumableDiceUsed?.Invoke(diceSO);
        OnDicePoolChanged?.Invoke();
        return result;
    }

    // Métodos directos para los 6 Dados Consumibles del GDD
    public void UseIronDiceBasic() { SpawnDice(6, SpecialDiceBonusType.IronArmor, "Hierro d6"); OnConsumableDiceUsed?.Invoke(null); }
    public void UseIronDiceMaster() { SpawnDice(20, SpecialDiceBonusType.IronArmor, "Hierro d20"); OnConsumableDiceUsed?.Invoke(null); }
    public void UseHealDiceBasic() { SpawnFixedValueDice(1, SpecialDiceBonusType.HealBasic, "Cura 1"); OnConsumableDiceUsed?.Invoke(null); }
    public void UseHealDiceSuperior() { SpawnDice(12, SpecialDiceBonusType.HealSuperiorCleanse, "Cura+ d12"); OnConsumableDiceUsed?.Invoke(null); }
    public void UsePoisonDiceBasic() { SpawnFixedValueDice(3, SpecialDiceBonusType.PoisonEnemy, "Veneno 3"); OnConsumableDiceUsed?.Invoke(null); }
    public void UsePoisonDiceSuperior() { SpawnDice(12, SpecialDiceBonusType.PoisonEnemy, "Veneno d12"); OnConsumableDiceUsed?.Invoke(null); }

    /// <summary>
    /// Devuelve los dados activos actualmente disponibles en el Dadopool ordenados estrictamente de izquierda a derecha.
    /// </summary>
    public List<DiceDraggable> GetAvailableTableDiceOrderedLeftToRight()
    {
        List<DiceDraggable> ordered = new List<DiceDraggable>();
        if (diceSpawnArea is RectTransform areaRt)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(areaRt);
        }

        for (int i = activeDice.Count - 1; i >= 0; i--)
        {
            if (activeDice[i] == null)
            {
                activeDice.RemoveAt(i);
            }
        }

        foreach (GameObject diceObj in activeDice)
        {
            if (diceObj == null || !diceObj.activeInHierarchy) continue;
            if (diceSpawnArea != null && diceObj.transform.parent != diceSpawnArea) continue;
            if (diceObj.transform.parent != null && diceObj.transform.parent.TryGetComponent<AbilitySlot>(out _)) continue;
            if (diceObj.TryGetComponent(out DiceDraggable draggable))
            {
                ordered.Add(draggable);
            }
        }

        ordered.Sort((a, b) =>
        {
            float ax = a.transform.position.x;
            float bx = b.transform.position.x;
            if (Mathf.Abs(ax - bx) > 0.01f)
            {
                return ax.CompareTo(bx);
            }
            return a.transform.GetSiblingIndex().CompareTo(b.transform.GetSiblingIndex());
        });

        return ordered;
    }

    /// <summary>
    /// Actualiza las etiquetas rápidas [1]..[9] de izquierda a derecha sobre los dados del Dadopool.
    /// </summary>
    public void RefreshDiceHotkeyBadges()
    {
        List<DiceDraggable> ordered = GetAvailableTableDiceOrderedLeftToRight();
        HashSet<DiceDraggable> onTable = new HashSet<DiceDraggable>(ordered);

        for (int i = 0; i < ordered.Count; i++)
        {
            if (i < KeybindManager.MaxDiceHotkeys)
            {
                string keyLabel = KeybindManager.GetFormattedKey(KeybindManager.GetDiceAction(i));
                ordered[i].SetHotkeyHint(keyLabel);
            }
            else
            {
                ordered[i].SetHotkeyHint("");
            }
        }

        foreach (GameObject diceObj in activeDice)
        {
            if (diceObj == null) continue;
            if (diceObj.TryGetComponent(out DiceDraggable draggable) && !onTable.Contains(draggable))
            {
                draggable.SetHotkeyHint("");
            }
        }
    }

    /// <summary>
    /// Borra permanentemente del Dadopool los dados ya consumidos al ejecutar una habilidad en este turno.
    /// </summary>
    public void RemoveAndDestroyUsedDice(IList<DiceDraggable> usedDice)
    {
        if (usedDice == null || usedDice.Count == 0) return;

        for (int i = 0; i < usedDice.Count; i++)
        {
            DiceDraggable die = usedDice[i];
            if (die == null) continue;
            activeDice.Remove(die.gameObject);
            Destroy(die.gameObject);
        }

        if (diceSpawnArea is RectTransform areaRt)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(areaRt);
        }

        OnDicePoolChanged?.Invoke();
    }

    /// <summary>
    /// Devuelve los valores de todos los dados disponibles actualmente en la mesa (no encajados en una AbilitySlot).
    /// </summary>
    public List<int> GetAvailableTableDiceValues()
    {
        List<int> values = new List<int>();
        List<DiceDraggable> ordered = GetAvailableTableDiceOrderedLeftToRight();
        foreach (DiceDraggable draggable in ordered)
        {
            if (draggable != null)
            {
                values.Add(draggable.diceValue);
            }
        }
        return values;
    }

    /// <summary>
    /// Comprueba matemáticamente si existe alguna combinación válida entre los dados ya colocados en la ranura
    /// y cualquier subconjunto de los dados restantes en la mesa para activar la habilidad indicada.
    /// </summary>
    public bool CanCompleteAbility(AbilitySO ability, int[] alreadySlottedValues)
    {
        if (ability == null) return false;

        List<int> currentCombo = new List<int>();
        if (alreadySlottedValues != null)
        {
            currentCombo.AddRange(alreadySlottedValues);
        }

        if (currentCombo.Count > 0 && ability.IsMoveValid(currentCombo.ToArray()))
        {
            return true;
        }

        if (currentCombo.Count >= ability.maxDiceSlots)
        {
            return false;
        }

        if (currentCombo.Count > 0 && ability.IsImpossibleToComplete(currentCombo.ToArray()))
        {
            return false;
        }

        List<int> availablePool = GetAvailableTableDiceValues();
        if (availablePool.Count == 0)
        {
            return false;
        }

        availablePool.Sort();
        return SearchValidDiceSubset(ability, currentCombo, availablePool, 0);
    }

    private bool SearchValidDiceSubset(AbilitySO ability, List<int> currentCombo, List<int> sortedPool, int startIndex)
    {
        for (int i = startIndex; i < sortedPool.Count; i++)
        {
            if (i > startIndex && sortedPool[i] == sortedPool[i - 1])
            {
                continue;
            }

            currentCombo.Add(sortedPool[i]);
            int[] arr = currentCombo.ToArray();

            bool found = false;
            if (ability.IsMoveValid(arr))
            {
                found = true;
            }
            else if (currentCombo.Count < ability.maxDiceSlots && !ability.IsImpossibleToComplete(arr))
            {
                found = SearchValidDiceSubset(ability, currentCombo, sortedPool, i + 1);
            }

            currentCombo.RemoveAt(currentCombo.Count - 1);
            if (found) return true;
        }

        return false;
    }

    // Destruye los dados y vacía la lista
    public void ClearDice()
    {
        foreach (GameObject dice in activeDice)
        {
            if (dice != null) 
            {
                Destroy(dice);
            }
        }
        activeDice.Clear();
        OnDicePoolChanged?.Invoke();
    }
}