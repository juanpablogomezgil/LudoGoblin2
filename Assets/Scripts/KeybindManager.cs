using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public enum CombatKeyAction
{
    SpinRoulette,
    EndTurn,
    Dice1,
    Dice2,
    Dice3,
    Dice4,
    Dice5,
    Dice6,
    Dice7,
    Dice8,
    Dice9
}

/// <summary>
/// Gestiona las asignaciones de teclas de combate (Ruleta, Dados 1-9 de izquierda a derecha y Finalizar Turno)
/// con persistencia en PlayerPrefs y reasignación desde el menú Opciones -> Teclado.
/// </summary>
public static class KeybindManager
{
    private const string PrefPrefix = "Settings_Keybind_";
    public const int MaxDiceHotkeys = 9;

    public static event Action OnKeybindsChanged;

    private static bool initialized = false;
    private static Key spinRouletteKey = Key.Space;
    private static Key endTurnKey = Key.E;
    private static readonly Key[] diceKeys = new Key[MaxDiceHotkeys]
    {
        Key.Digit1, Key.Digit2, Key.Digit3,
        Key.Digit4, Key.Digit5, Key.Digit6,
        Key.Digit7, Key.Digit8, Key.Digit9
    };

    private static void EnsureInitialized()
    {
        if (initialized) return;
        initialized = true;

        spinRouletteKey = LoadKey(CombatKeyAction.SpinRoulette, Key.Space);
        endTurnKey = LoadKey(CombatKeyAction.EndTurn, Key.E);

        for (int i = 0; i < MaxDiceHotkeys; i++)
        {
            CombatKeyAction action = GetDiceAction(i);
            diceKeys[i] = LoadKey(action, GetDefaultKey(action));
        }
    }

    public static CombatKeyAction GetDiceAction(int zeroBasedIndex)
    {
        return (CombatKeyAction)((int)CombatKeyAction.Dice1 + Mathf.Clamp(zeroBasedIndex, 0, MaxDiceHotkeys - 1));
    }

    public static Key GetDefaultKey(CombatKeyAction action)
    {
        return action switch
        {
            CombatKeyAction.SpinRoulette => Key.Space,
            CombatKeyAction.EndTurn => Key.E,
            CombatKeyAction.Dice1 => Key.Digit1,
            CombatKeyAction.Dice2 => Key.Digit2,
            CombatKeyAction.Dice3 => Key.Digit3,
            CombatKeyAction.Dice4 => Key.Digit4,
            CombatKeyAction.Dice5 => Key.Digit5,
            CombatKeyAction.Dice6 => Key.Digit6,
            CombatKeyAction.Dice7 => Key.Digit7,
            CombatKeyAction.Dice8 => Key.Digit8,
            CombatKeyAction.Dice9 => Key.Digit9,
            _ => Key.None
        };
    }

    public static Key GetKey(CombatKeyAction action)
    {
        EnsureInitialized();
        if (action == CombatKeyAction.SpinRoulette) return spinRouletteKey;
        if (action == CombatKeyAction.EndTurn) return endTurnKey;

        int diceIdx = (int)action - (int)CombatKeyAction.Dice1;
        if (diceIdx >= 0 && diceIdx < MaxDiceHotkeys)
        {
            return diceKeys[diceIdx];
        }
        return Key.None;
    }

    public static Key GetSpinRouletteKey() => GetKey(CombatKeyAction.SpinRoulette);
    public static Key GetEndTurnKey() => GetKey(CombatKeyAction.EndTurn);
    public static Key GetDiceKey(int zeroBasedIndex) => GetKey(GetDiceAction(zeroBasedIndex));

    public static void SetKey(CombatKeyAction action, Key newKey)
    {
        if (newKey == Key.None || newKey == Key.Escape) return;
        EnsureInitialized();

        Key previousKey = GetKey(action);
        if (previousKey == newKey) return;

        // Si otra acción ya usaba newKey, intercambiamos sus teclas para evitar colisiones
        foreach (CombatKeyAction other in Enum.GetValues(typeof(CombatKeyAction)))
        {
            if (other == action) continue;
            if (GetKey(other) == newKey)
            {
                AssignKeyInternal(other, previousKey);
                SaveKey(other, previousKey);
                break;
            }
        }

        AssignKeyInternal(action, newKey);
        SaveKey(action, newKey);
        PlayerPrefs.Save();
        OnKeybindsChanged?.Invoke();
    }

    public static void ResetToDefaults()
    {
        initialized = true;
        foreach (CombatKeyAction action in Enum.GetValues(typeof(CombatKeyAction)))
        {
            Key def = GetDefaultKey(action);
            AssignKeyInternal(action, def);
            SaveKey(action, def);
        }
        PlayerPrefs.Save();
        OnKeybindsChanged?.Invoke();
    }

    public static bool WasActionPressedThisFrame(CombatKeyAction action)
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return false;

        Key assigned = GetKey(action);
        if (IsKeyPressedThisFrame(kb, assigned))
        {
            return true;
        }

        // Si mantiene el número por defecto 1-9, también aceptamos Numpad 1-9 por comodidad
        int diceIdx = (int)action - (int)CombatKeyAction.Dice1;
        if (diceIdx >= 0 && diceIdx < MaxDiceHotkeys && assigned == GetDefaultKey(action))
        {
            Key numpadEquivalent = (Key)((int)Key.Numpad1 + diceIdx);
            if (IsKeyPressedThisFrame(kb, numpadEquivalent))
            {
                return true;
            }
        }

        return false;
    }

    public static bool WasSpinPressedThisFrame() => WasActionPressedThisFrame(CombatKeyAction.SpinRoulette);
    public static bool WasEndTurnPressedThisFrame() => WasActionPressedThisFrame(CombatKeyAction.EndTurn);
    public static bool WasDiceHotkeyPressedThisFrame(int zeroBasedIndex) => WasActionPressedThisFrame(GetDiceAction(zeroBasedIndex));

    private static bool IsKeyPressedThisFrame(Keyboard kb, Key key)
    {
        if (kb == null || key == Key.None) return false;
        KeyControl ctrl = kb[key];
        return ctrl != null && ctrl.wasPressedThisFrame;
    }

    public static string GetActionLabel(CombatKeyAction action)
    {
        return action switch
        {
            CombatKeyAction.SpinRoulette => "Girar Ruleta",
            CombatKeyAction.EndTurn => "Terminar Turno",
            CombatKeyAction.Dice1 => "Dado 1",
            CombatKeyAction.Dice2 => "Dado 2",
            CombatKeyAction.Dice3 => "Dado 3",
            CombatKeyAction.Dice4 => "Dado 4",
            CombatKeyAction.Dice5 => "Dado 5",
            CombatKeyAction.Dice6 => "Dado 6",
            CombatKeyAction.Dice7 => "Dado 7",
            CombatKeyAction.Dice8 => "Dado 8",
            CombatKeyAction.Dice9 => "Dado 9",
            _ => action.ToString()
        };
    }

    public static string FormatKeyName(Key key)
    {
        return key switch
        {
            Key.Space => "ESPACIO",
            Key.Digit0 => "0",
            Key.Digit1 => "1",
            Key.Digit2 => "2",
            Key.Digit3 => "3",
            Key.Digit4 => "4",
            Key.Digit5 => "5",
            Key.Digit6 => "6",
            Key.Digit7 => "7",
            Key.Digit8 => "8",
            Key.Digit9 => "9",
            Key.Numpad0 => "NUM 0",
            Key.Numpad1 => "NUM 1",
            Key.Numpad2 => "NUM 2",
            Key.Numpad3 => "NUM 3",
            Key.Numpad4 => "NUM 4",
            Key.Numpad5 => "NUM 5",
            Key.Numpad6 => "NUM 6",
            Key.Numpad7 => "NUM 7",
            Key.Numpad8 => "NUM 8",
            Key.Numpad9 => "NUM 9",
            Key.Enter => "ENTER",
            Key.NumpadEnter => "NUM ENTER",
            Key.Tab => "TAB",
            Key.Backspace => "BORRAR",
            Key.LeftShift => "SHIFT IZQ",
            Key.RightShift => "SHIFT DER",
            Key.LeftCtrl => "CTRL IZQ",
            Key.RightCtrl => "CTRL DER",
            Key.LeftAlt => "ALT IZQ",
            Key.RightAlt => "ALT DER",
            Key.UpArrow => "ARRIBA",
            Key.DownArrow => "ABAJO",
            Key.LeftArrow => "IZQ",
            Key.RightArrow => "DER",
            _ => key.ToString().ToUpperInvariant()
        };
    }

    public static string GetFormattedKey(CombatKeyAction action)
    {
        return FormatKeyName(GetKey(action));
    }

    private static void AssignKeyInternal(CombatKeyAction action, Key key)
    {
        if (action == CombatKeyAction.SpinRoulette)
        {
            spinRouletteKey = key;
            return;
        }
        if (action == CombatKeyAction.EndTurn)
        {
            endTurnKey = key;
            return;
        }
        int diceIdx = (int)action - (int)CombatKeyAction.Dice1;
        if (diceIdx >= 0 && diceIdx < MaxDiceHotkeys)
        {
            diceKeys[diceIdx] = key;
        }
    }

    private static Key LoadKey(CombatKeyAction action, Key defaultKey)
    {
        string prefKey = PrefPrefix + action;
        if (!PlayerPrefs.HasKey(prefKey)) return defaultKey;

        int savedVal = PlayerPrefs.GetInt(prefKey, (int)defaultKey);
        if (Enum.IsDefined(typeof(Key), savedVal))
        {
            Key parsed = (Key)savedVal;
            if (parsed != Key.None && parsed != Key.Escape)
            {
                return parsed;
            }
        }
        return defaultKey;
    }

    private static void SaveKey(CombatKeyAction action, Key key)
    {
        PlayerPrefs.SetInt(PrefPrefix + action, (int)key);
    }
}
