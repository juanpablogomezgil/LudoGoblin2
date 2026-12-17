using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DiceVisualHelper : MonoBehaviour
{
    [Header("Componentes del Dado")]
    public Image diceImage;
    public TextMeshProUGUI valueText; // El número actual (se ocultará si hay sprite)

    [Header("Las 6 caras (1 a 6)")]
    public Sprite[] faceSprites; // 0=cara 1 ... 5=cara 6

    public void UpdateDiceVisual(int value, string diceType)
    {
        if (diceImage == null || faceSprites == null || faceSprites.Length < 6) return;

        // 1. Poner la cara correspondiente (value va de 1 a 6, índice de 0 a 5)
        int index = Mathf.Clamp(value - 1, 0, 5);
        diceImage.sprite = faceSprites[index];
        diceImage.preserveAspect = true;

        // 2. Ocultar el texto del número si ya se ve la cara del dado
        if (valueText != null) valueText.gameObject.SetActive(false);

        // 3. Teñir el dado según el tipo (Standard, Heal, Iron, Poison)
        diceImage.color = diceType switch
        {
            "HealBasic"      => new Color(0.55f, 1.0f, 0.65f), // Verde claro
            "HealSuperior"   => new Color(0.15f, 0.9f, 0.35f), // Verde esmeralda fuerte
            "IronBasic"      => new Color(0.75f, 0.78f, 0.82f), // Gris acero
            "IronSuperior"   => new Color(0.45f, 0.50f, 0.60f), // Hierro oscuro azulado
            "PoisonBasic"    => new Color(0.75f, 0.50f, 0.95f), // Morado claro
            "PoisonSuperior" => new Color(0.55f, 0.15f, 0.85f), // Morado tóxico intenso
            _                => Color.white                     // Dado normal
        };
    }
}