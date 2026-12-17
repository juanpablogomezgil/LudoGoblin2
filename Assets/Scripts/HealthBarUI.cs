using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro; // Necesario para TextMeshPro
using MoreMountains.Feedbacks;

public class HealthBarUI : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private HealthSystem healthSystem;
    [SerializeField] private Slider healthSlider;
    [SerializeField] private TextMeshProUGUI healthText;
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private TextMeshProUGUI nameText;
    [SerializeField] private StatusEffectHUD statusEffectHUD;

    [Header("Feel Feedbacks")]
    public MMF_Player barPulseFeedback;

    private EnemyController linkedEnemy;
    private int lastObservedHealth = -1;
    private int lastObservedShield = -1;

    public HealthSystem LinkedHealthSystem => healthSystem;
    public RectTransform HealthSliderRect => healthSlider != null ? healthSlider.GetComponent<RectTransform>() : GetComponent<RectTransform>();

    private void OnEnable()
    {
        if (healthSystem != null)
        {
            healthSystem.OnHealthChanged += UpdateUI;
            UpdateUI();
        }
    }

    private void Start()
    {
        EnsureEnemyNameTextExists();
        AlignHealthTextWithSlider();
        EnsureStatusHUDExists();
        if (barPulseFeedback == null && healthSlider != null)
        {
            barPulseFeedback = FeelFeedbackFactory.CreatePunchScalePlayer(gameObject, healthSlider.transform, 1.07f, 0.16f, "Feel_BarPulse");
        }
        UpdateUI();
    }

    private void EnsureStatusHUDExists()
    {
        if (statusEffectHUD == null)
        {
            statusEffectHUD = GetComponent<StatusEffectHUD>();
            if (statusEffectHUD == null)
            {
                statusEffectHUD = gameObject.AddComponent<StatusEffectHUD>();
            }
        }

        RectTransform sliderRt = healthSlider != null ? healthSlider.GetComponent<RectTransform>() : null;
        statusEffectHUD.ConfigureContainerUnder(sliderRt);
    }

    private void EnsureEnemyNameTextExists()
    {
        if (healthSystem == null) return;
        if (linkedEnemy == null)
        {
            linkedEnemy = healthSystem.GetComponent<EnemyController>();
        }
        if (linkedEnemy == null) return;

        if (nameText == null)
        {
            GameObject nameObj = new GameObject("EnemyNameText", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            nameObj.transform.SetParent(transform, false);
            nameText = nameObj.GetComponent<TextMeshProUGUI>();
            if (healthText != null && healthText.font != null)
            {
                nameText.font = healthText.font;
            }
        }
    }

    private void AlignHealthTextWithSlider()
    {
        if (healthSlider != null && healthText != null)
        {
            RectTransform sliderRt = healthSlider.GetComponent<RectTransform>();
            RectTransform textRt = healthText.GetComponent<RectTransform>();
            if (sliderRt != null && textRt != null)
            {
                textRt.anchorMin = sliderRt.anchorMin;
                textRt.anchorMax = sliderRt.anchorMax;
                textRt.pivot = new Vector2(0.5f, 0.5f);
                textRt.anchoredPosition = sliderRt.anchoredPosition + new Vector2(0f, -34f);
                textRt.sizeDelta = new Vector2(360f, 44f);
            }
            healthText.alignment = TextAlignmentOptions.Center;
            healthText.fontSize = 22f;
            healthText.color = Color.white;
            healthText.outlineWidth = 0.25f;
            healthText.outlineColor = Color.black;
        }

        if (healthSlider != null && nameText != null)
        {
            RectTransform sliderRt = healthSlider.GetComponent<RectTransform>();
            RectTransform nameRt = nameText.GetComponent<RectTransform>();
            if (sliderRt != null && nameRt != null)
            {
                nameRt.anchorMin = sliderRt.anchorMin;
                nameRt.anchorMax = sliderRt.anchorMax;
                nameRt.pivot = new Vector2(0.5f, 0.5f);
                nameRt.anchoredPosition = sliderRt.anchoredPosition + new Vector2(0f, 36f);
                nameRt.sizeDelta = new Vector2(420f, 44f);
            }
            nameText.alignment = TextAlignmentOptions.Center;
            nameText.fontSize = 24f;
            nameText.color = Color.white;
            nameText.outlineWidth = 0.25f;
            nameText.outlineColor = Color.black;
            nameText.raycastTarget = false;
        }
    }

    private void OnDisable()
    {
        if (healthSystem != null)
        {
            healthSystem.OnHealthChanged -= UpdateUI;
        }
    }

    public void BindHealthSystem(HealthSystem newHealthSystem)
    {
        if (healthSystem != null)
        {
            healthSystem.OnHealthChanged -= UpdateUI;
        }

        healthSystem = newHealthSystem;
        linkedEnemy = healthSystem != null ? healthSystem.GetComponent<EnemyController>() : null;

        if (healthSystem != null && isActiveAndEnabled)
        {
            healthSystem.OnHealthChanged += UpdateUI;
            UpdateUI();
        }
    }

    private void UpdateUI()
    {
        if (healthSystem == null) return;

        UpdateEnemyNameUI();

        if (healthSlider != null)
        {
            healthSlider.maxValue = healthSystem.MaxHealth;
            healthSlider.value = healthSystem.CurrentHealth;
        }

        if ((lastObservedHealth >= 0 && lastObservedHealth != healthSystem.CurrentHealth) ||
            (lastObservedShield >= 0 && lastObservedShield != healthSystem.CurrentShield))
        {
            barPulseFeedback?.PlayFeedbacks();
        }
        lastObservedHealth = healthSystem.CurrentHealth;
        lastObservedShield = healthSystem.CurrentShield;

        string statusSummary = BuildStatusSummary();

        if (healthText != null)
        {
            string baseHp = $"{healthSystem.CurrentHealth}/{healthSystem.MaxHealth}";
            if (healthSystem.CurrentShield > 0)
            {
                baseHp += $" <color=#66CCFF>[Esc:{healthSystem.CurrentShield}]</color>";
            }

            if (statusText == null && statusEffectHUD == null && !string.IsNullOrEmpty(statusSummary))
            {
                healthText.text = $"{baseHp} {statusSummary}";
            }
            else
            {
                healthText.text = baseHp;
            }
        }

        if (statusText != null)
        {
            statusText.text = statusSummary;
        }

        if (statusEffectHUD != null)
        {
            statusEffectHUD.RefreshStatusEffects(healthSystem.ActiveEffects);
        }
    }

    public void UpdateEnemyNameUI()
    {
        if (healthSystem == null) return;
        if (linkedEnemy == null)
        {
            linkedEnemy = healthSystem.GetComponent<EnemyController>();
        }
        if (linkedEnemy == null) return;

        if (nameText == null)
        {
            EnsureEnemyNameTextExists();
            AlignHealthTextWithSlider();
        }

        if (nameText != null)
        {
            bool isBoss = linkedEnemy.enemyType == EnemyType.Boss;
            bool isElite = !isBoss && linkedEnemy.isEliteInstance;
            nameText.text = isBoss
                ? $"<color=#FF6666><b>[JEFE] {linkedEnemy.enemyName}</b></color>"
                : (isElite
                    ? $"<color=#FFB84D><b>[ÉLITE] {linkedEnemy.enemyName}</b></color>"
                    : $"<color=#FFD700><b>{linkedEnemy.enemyName}</b></color>");
        }
    }

    private string BuildStatusSummary()
    {
        if (healthSystem == null || healthSystem.ActiveEffects.Count == 0) return string.Empty;

        StringBuilder sb = new StringBuilder();
        foreach (var kvp in healthSystem.ActiveEffects)
        {
            if (kvp.Value <= 0) continue;

            string label = kvp.Key switch
            {
                StatusEffectType.Poison => $"<color=#66FF66>Ven:{kvp.Value}</color>",
                StatusEffectType.Vulnerability => $"<color=#FF9933>Vuln:{kvp.Value}</color>",
                StatusEffectType.Weakness => $"<color=#CCCCCC>Deb:{kvp.Value}</color>",
                StatusEffectType.Stun => $"<color=#FFFF66>Aturd:{kvp.Value}</color>",
                _ => $"{kvp.Key}:{kvp.Value}"
            };

            if (sb.Length > 0) sb.Append(" ");
            sb.Append(label);
        }

        return sb.ToString();
    }
}