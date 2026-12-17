using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using MoreMountains.Feedbacks;

public enum SpecialDiceBonusType
{
    None,
    IronArmor,          // Dado de Hierro / Maestro: otorga valor como Armadura
    HealBasic,          // Dado Curación Básico: cura el valor
    HealSuperiorCleanse,// Dado Curación Superior: cura el valor y limpia efectos negativos
    PoisonEnemy         // Dado de Veneno Básico / Superior: envenena al enemigo con el valor
}

[RequireComponent(typeof(CanvasGroup))]
public class DiceDraggable : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    public int diceValue; 
    public TextMeshProUGUI valueText; 
    public SpecialDiceBonusType bonusType = SpecialDiceBonusType.None;
    public string diceDisplayName = "d6";
    public ConsumableDiceSO consumableData;

    [Header("Feel Feedbacks")]
    public MMF_Player spawnFeedback;
    public MMF_Player pickupFeedback;
    public MMF_Player returnFeedback;
    
    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private Canvas mainCanvas;
    private Image backgroundImage;
    private TextMeshProUGUI hotkeyBadgeText;
    
    public Transform originalParent;
    public int originalSiblingIndex;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvasGroup = GetComponent<CanvasGroup>();
        backgroundImage = GetComponent<Image>();
        
        // Buscamos el Canvas principal para escalar el movimiento correctamente
        mainCanvas = GetComponentInParent<Canvas>(); 
        EnsureFeelFeedbacks();
    }

    private void EnsureFeelFeedbacks()
    {
        if (spawnFeedback == null)
            spawnFeedback = FeelFeedbackFactory.CreateSquashStretchPlayer(gameObject, transform, 1.28f, 0.22f, "Feel_DiceSpawn");
        if (pickupFeedback == null)
            pickupFeedback = FeelFeedbackFactory.CreatePunchScalePlayer(gameObject, transform, 1.18f, 0.14f, "Feel_DicePickup");
        if (returnFeedback == null)
            returnFeedback = FeelFeedbackFactory.CreatePositionShakePlayer(gameObject, transform, 0.18f, 12f, 38f, Vector3.right, "Feel_DiceReturn");
    }

    public void SetupDice(int value, SpecialDiceBonusType specialBonus = SpecialDiceBonusType.None, string labelPrefix = "")
    {
        consumableData = null;
        ApplyVisualSetup(value, specialBonus, labelPrefix);
    }

    public void SetupConsumableDice(int value, ConsumableDiceSO diceSO)
    {
        consumableData = diceSO;
        if (diceSO == null)
        {
            ApplyVisualSetup(value, SpecialDiceBonusType.None, "");
            return;
        }

        ApplyVisualSetup(value, diceSO.actionType, diceSO.GetShortTag());
    }

    private void ApplyVisualSetup(int value, SpecialDiceBonusType specialBonus, string labelPrefix)
    {
        diceValue = value;
        bonusType = specialBonus;
        diceDisplayName = string.IsNullOrEmpty(labelPrefix) ? "d6" : labelPrefix;

        if (transform.parent != null && !transform.parent.TryGetComponent<AbilitySlot>(out _))
        {
            originalParent = transform.parent;
            originalSiblingIndex = transform.GetSiblingIndex();
        }

        // Actualiza el sprite de la cara del dado (1-6) y oculta el número si hay sprites asignados
        DiceVisualHelper visualHelper = GetComponent<DiceVisualHelper>();
        if (visualHelper != null)
        {
            visualHelper.UpdateDiceVisual(value, specialBonus.ToString());
        }
        else if (valueText != null)
        {
            valueText.text = string.IsNullOrEmpty(labelPrefix)
                ? value.ToString()
                : $"{value}\n<size=50%>{labelPrefix}</size>";
        }

        // Aplica el tinte de color según el tipo de dado
        if (backgroundImage != null)
        {
            backgroundImage.color = specialBonus switch
            {
                SpecialDiceBonusType.IronArmor => new Color(0.65f, 0.82f, 0.95f, 1f),
                SpecialDiceBonusType.HealBasic => new Color(0.65f, 0.95f, 0.70f, 1f),
                SpecialDiceBonusType.HealSuperiorCleanse => new Color(0.45f, 0.98f, 0.80f, 1f),
                SpecialDiceBonusType.PoisonEnemy => new Color(0.78f, 0.55f, 0.95f, 1f),
                _ => Color.white
            };
        }

        EnsureFeelFeedbacks();
        EnsureHotkeyBadgeExists();
        spawnFeedback?.PlayFeedbacks();
    }

    private void EnsureHotkeyBadgeExists()
    {
        if (hotkeyBadgeText != null) return;

        Transform existing = transform.Find("HotkeyBadge");
        if (existing != null && existing.TryGetComponent(out TextMeshProUGUI existingTmp))
        {
            hotkeyBadgeText = existingTmp;
            return;
        }

        GameObject badgeObj = new GameObject("HotkeyBadge", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        badgeObj.transform.SetParent(transform, false);

        RectTransform badgeRt = badgeObj.GetComponent<RectTransform>();
        badgeRt.anchorMin = new Vector2(0f, 1f);
        badgeRt.anchorMax = new Vector2(0f, 1f);
        badgeRt.pivot = new Vector2(0f, 1f);
        badgeRt.anchoredPosition = new Vector2(4f, -2f);
        badgeRt.sizeDelta = new Vector2(54f, 20f);

        hotkeyBadgeText = badgeObj.GetComponent<TextMeshProUGUI>();
        if (valueText != null && valueText.font != null)
        {
            hotkeyBadgeText.font = valueText.font;
        }
        hotkeyBadgeText.alignment = TextAlignmentOptions.TopLeft;
        hotkeyBadgeText.fontSize = 12.5f;
        hotkeyBadgeText.fontStyle = FontStyles.Bold;
        hotkeyBadgeText.color = new Color(0.18f, 0.14f, 0.25f, 0.92f);
        hotkeyBadgeText.outlineWidth = 0.2f;
        hotkeyBadgeText.outlineColor = new Color(1f, 0.95f, 0.75f, 0.85f);
        hotkeyBadgeText.raycastTarget = false;
        hotkeyBadgeText.text = "";
    }

    public void SetHotkeyHint(string formattedKey)
    {
        EnsureHotkeyBadgeExists();
        if (hotkeyBadgeText == null) return;

        if (string.IsNullOrEmpty(formattedKey))
        {
            hotkeyBadgeText.text = "";
            hotkeyBadgeText.gameObject.SetActive(false);
        }
        else
        {
            hotkeyBadgeText.gameObject.SetActive(true);
            hotkeyBadgeText.text = $"[{formattedKey}]";
        }
    }

    public void ApplySpecialBonus(HealthSystem playerHealth, EnemyController targetEnemy)
    {
        int effectAmount = consumableData != null ? consumableData.CalculateActionAmount(diceValue) : diceValue;

        switch (bonusType)
        {
            case SpecialDiceBonusType.IronArmor:
                if (playerHealth != null)
                {
                    playerHealth.AddShield(effectAmount);
                    Debug.Log($"[Dado Especial: {diceDisplayName}] Kael gana {effectAmount} de Armadura.");
                }
                break;

            case SpecialDiceBonusType.HealBasic:
                if (playerHealth != null)
                {
                    playerHealth.Heal(effectAmount);
                    Debug.Log($"[Dado Especial: {diceDisplayName}] Kael se cura {effectAmount} HP.");
                }
                break;

            case SpecialDiceBonusType.HealSuperiorCleanse:
                if (playerHealth != null)
                {
                    playerHealth.Heal(effectAmount);
                    playerHealth.ClearNegativeEffects();
                    Debug.Log($"[Dado Especial: {diceDisplayName}] Kael se cura {effectAmount} HP y elimina estados negativos.");
                }
                break;

            case SpecialDiceBonusType.PoisonEnemy:
                if (targetEnemy != null)
                {
                    targetEnemy.ApplySingleStatusEffect(StatusEffectType.Poison, effectAmount);
                    Debug.Log($"[Dado Especial: {diceDisplayName}] Aplica {effectAmount} de Veneno al enemigo.");
                }
                break;
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (mainCanvas == null) mainCanvas = GetComponentInParent<Canvas>();
        if (mainCanvas == null) return;

        AudioManager.Instance?.PlayDicePickup();
        pickupFeedback?.PlayFeedbacks();

        // Verificamos de forma segura si el padre NO es una ranura
        if (transform.parent != null && !transform.parent.TryGetComponent(out AbilitySlot slot))
        {
            originalParent = transform.parent;
            originalSiblingIndex = transform.GetSiblingIndex(); 
        }

        transform.SetParent(mainCanvas.transform);
        transform.SetAsLastSibling(); 
        
        canvasGroup.blocksRaycasts = false;
        canvasGroup.alpha = 0.8f; 
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        canvasGroup.alpha = 1f;

        if (mainCanvas == null) mainCanvas = GetComponentInParent<Canvas>();

        // Comprobamos si el padre del dado es la mesa principal (Canvas) o su zona original
        if (mainCanvas != null && (transform.parent == mainCanvas.transform || transform.parent == originalParent))
        {
            // Si no está en una ranura, reactivamos colisiones para poder volver a tocarlo
            canvasGroup.blocksRaycasts = true; 
            
            if (transform.parent == mainCanvas.transform)
            {
                ReturnToOriginalPosition();
            }
        }
        else
        {
            // Si el dado se quedó dentro de la ranura (AbilitySlot), lo hacemos intocable
            canvasGroup.blocksRaycasts = false;
        }
    }

    public void ReturnToOriginalPosition()
    {
        AudioManager.Instance?.PlayDiceReturn();
        if (originalParent != null)
        {
            transform.SetParent(originalParent);
            transform.SetSiblingIndex(Mathf.Clamp(originalSiblingIndex, 0, originalParent.childCount - 1));
            transform.localScale = Vector3.one;
            if (originalParent is RectTransform parentRect)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(parentRect);
            }
        }
        DiceManager.NotifyDicePoolChanged();
        returnFeedback?.PlayFeedbacks();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (mainCanvas == null) return;
        rectTransform.anchoredPosition += eventData.delta / mainCanvas.scaleFactor;
    }
}