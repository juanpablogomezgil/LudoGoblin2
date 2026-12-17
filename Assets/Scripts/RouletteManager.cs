using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using MoreMountains.Feedbacks;

public class RouletteManager : MonoBehaviour
{
    [Header("Deck y Ruleta Visual")]
    public List<AbilitySO> playerDeck = new List<AbilitySO>();
    public List<RouletteSlice> rouletteSlices = new List<RouletteSlice>(); 
    public RectTransform rouletteWheel; 

    [Header("Configuración de Segmentos Variables (GDD: 6 a 8)")]
    [Range(4, 12)]
    public int targetSegmentCount = 8;
    public float sliceRadius = 66f;

    [Header("Ranuras de Juego (Abajo)")]
    public List<AbilitySlot> playableSlots = new List<AbilitySlot>(); 

    [Header("Configuración del Giro")]
    public float spinDuration = 2.5f;
    public float initialSpinSpeed = 700f;

    [Header("Referencias")]
    public Button rouletteButton; 
    public TurnManager turnManager; 

    [Header("Feel Feedbacks")]
    public MMF_Player spinStartFeedback;
    public MMF_Player spinStopFeedback;

    private bool isSpinning = false;
    private int remainingSpinsThisTurn = 2;

    public bool IsSpinning => isSpinning;
    public int RemainingSpinsThisTurn => remainingSpinsThisTurn;
    public bool HasBonusSpinsRemaining => remainingSpinsThisTurn > 0;

    // Evento desacoplado para reliquias y sistemas reactivos cuando la ruleta frena en una habilidad
    public static event System.Action<AbilitySO> OnRouletteResultSelected;

    private Sprite cachedDefaultAbilityIcon;
    private RectTransform roulettePointer;
    private Vector2 pointerBaseAnchoredPos;

    private void Awake()
    {
        CacheDefaultAbilityIcon();
        if (GameManager.Instance != null)
        {
            GameManager.Instance.InitializeCatalogsIfNeeded();
            targetSegmentCount = Mathf.Clamp(GameManager.Instance.rouletteSegmentCount, 4, 10);
        }
        else if (targetSegmentCount < 4)
        {
            targetSegmentCount = 4;
        }
        if (sliceRadius < 20f)
        {
            sliceRadius = 66f;
        }
        EnsureDefaultGDDAbilitiesInDeck();
        ConfigureDynamicSegments(targetSegmentCount);
        EnsurePointerIndicatorExists();
        PopulateSlicesFromDeck();
        EnsureFeelFeedbacks();
    }

    private void EnsureFeelFeedbacks()
    {
        if (spinStartFeedback == null && rouletteWheel != null)
        {
            spinStartFeedback = FeelFeedbackFactory.CreateSquashStretchPlayer(gameObject, rouletteWheel, 1.15f, 0.22f, "Feel_RouletteSpinStart");
        }
        if (spinStopFeedback == null && rouletteWheel != null)
        {
            spinStopFeedback = FeelFeedbackFactory.CreatePunchScalePlayer(gameObject, rouletteWheel, 1.16f, 0.24f, "Feel_RouletteSpinStop");
        }
    }

    public Sprite GetDefaultAbilityIcon()
    {
        CacheDefaultAbilityIcon();
        return cachedDefaultAbilityIcon;
    }

    private void CacheDefaultAbilityIcon()
    {
        if (cachedDefaultAbilityIcon != null) return;

        foreach (AbilitySO ab in playerDeck)
        {
            if (ab != null && ab.icon != null)
            {
                cachedDefaultAbilityIcon = ab.icon;
                return;
            }
        }

        foreach (RouletteSlice slice in rouletteSlices)
        {
            if (slice != null && slice.assignedAbility != null && slice.assignedAbility.icon != null)
            {
                cachedDefaultAbilityIcon = slice.assignedAbility.icon;
                return;
            }
        }
    }

    private static readonly Color[] SlicePalette = new Color[]
    {
        new Color(0.85f, 0.20f, 0.20f, 1f), // Rojo Carmesí
        new Color(0.15f, 0.48f, 0.85f, 1f), // Azul Real
        new Color(0.18f, 0.65f, 0.28f, 1f), // Verde Esmeralda
        new Color(0.92f, 0.52f, 0.12f, 1f), // Naranja Fuego
        new Color(0.58f, 0.22f, 0.80f, 1f), // Púrpura Real
        new Color(0.08f, 0.65f, 0.70f, 1f), // Cian / Turquesa
        new Color(0.88f, 0.20f, 0.50f, 1f), // Magenta
        new Color(0.95f, 0.76f, 0.15f, 1f), // Dorado Ámbar
        new Color(0.22f, 0.58f, 0.48f, 1f),
        new Color(0.78f, 0.38f, 0.22f, 1f),
        new Color(0.38f, 0.32f, 0.68f, 1f),
        new Color(0.88f, 0.68f, 0.32f, 1f)
    };

    // Permite cambiar dinámicamente el número de segmentos de la ruleta (ej. entre 6 y 8)
    public void ConfigureDynamicSegments(int desiredCount)
    {
        targetSegmentCount = Mathf.Clamp(desiredCount, 4, 12);
        if (rouletteWheel == null) return;

        // Limpiamos referencias nulas
        rouletteSlices.RemoveAll(s => s == null);

        // Si hacen falta más segmentos que los que hay en escena, clonamos el primero como plantilla
        if (rouletteSlices.Count > 0)
        {
            RouletteSlice template = rouletteSlices[0];
            while (rouletteSlices.Count < targetSegmentCount)
            {
                GameObject newSliceObj = Instantiate(template.gameObject, rouletteWheel);
                newSliceObj.name = $"Slice{rouletteSlices.Count + 1}";
                if (newSliceObj.TryGetComponent(out RouletteSlice newSlice))
                {
                    rouletteSlices.Add(newSlice);
                }
            }
        }

        // Construir los gajos visuales multicolores y el centro de la ruleta
        BuildRouletteVisualWedges(targetSegmentCount);

        // Activamos los segmentos hasta targetSegmentCount y distribuimos en círculo
        if (sliceRadius < 20f) sliceRadius = 66f;
        float angleStep = 360f / targetSegmentCount;
        for (int i = 0; i < rouletteSlices.Count; i++)
        {
            bool active = i < targetSegmentCount;
            rouletteSlices[i].gameObject.SetActive(active);
            if (!active) continue;

            if (rouletteSlices[i].TryGetComponent(out RectTransform rt))
            {
                // El índice 0 queda arriba (90 grados) cuando la rotación Z de la rueda es 0
                float angleDeg = 90f - (i * angleStep);
                float angleRad = angleDeg * Mathf.Deg2Rad;
                rt.anchoredPosition = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad)) * sliceRadius;
                rt.sizeDelta = new Vector2(34f, 34f);
                if (!isSpinning)
                {
                    rouletteSlices[i].ResetToUprightRotation();
                }
                rt.SetAsLastSibling(); // Mantener el icono siempre encima de los gajos de fondo
            }
        }
    }

    private void BuildRouletteVisualWedges(int count)
    {
        if (rouletteWheel == null) return;

        Sprite circleSprite = null;
        if (rouletteWheel.TryGetComponent(out Image wheelImg))
        {
            circleSprite = wheelImg.sprite;
            wheelImg.color = new Color(0.14f, 0.10f, 0.18f, 1f); // Marco exterior oscuro
        }

        // 1. Contenedor de gajos de colores
        Transform existingWedges = rouletteWheel.Find("WedgesContainer");
        GameObject wedgesObj;
        if (existingWedges == null)
        {
            wedgesObj = new GameObject("WedgesContainer", typeof(RectTransform));
            wedgesObj.transform.SetParent(rouletteWheel, false);
            wedgesObj.transform.SetAsFirstSibling();
            RectTransform wcRt = wedgesObj.GetComponent<RectTransform>();
            wcRt.anchorMin = new Vector2(0.5f, 0.5f);
            wcRt.anchorMax = new Vector2(0.5f, 0.5f);
            wcRt.pivot = new Vector2(0.5f, 0.5f);
            wcRt.anchoredPosition = Vector2.zero;
            wcRt.sizeDelta = rouletteWheel.sizeDelta;
        }
        else
        {
            wedgesObj = existingWedges.gameObject;
            wedgesObj.transform.SetAsFirstSibling();
        }

        float angleStep = 360f / count;
        float fillAmount = 1f / count;

        for (int i = 0; i < count; i++)
        {
            string wedgeName = $"Wedge_{i}";
            Transform wedgeTr = wedgesObj.transform.Find(wedgeName);
            GameObject wedge;
            if (wedgeTr == null)
            {
                wedge = new GameObject(wedgeName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                wedge.transform.SetParent(wedgesObj.transform, false);
            }
            else
            {
                wedge = wedgeTr.gameObject;
            }

            wedge.SetActive(true);
            RectTransform wRt = wedge.GetComponent<RectTransform>();
            wRt.anchorMin = new Vector2(0.5f, 0.5f);
            wRt.anchorMax = new Vector2(0.5f, 0.5f);
            wRt.pivot = new Vector2(0.5f, 0.5f);
            wRt.anchoredPosition = Vector2.zero;
            wRt.sizeDelta = rouletteWheel.sizeDelta;
            // Alineación angular precisa para que el gajo 'i' quede centrado en el ángulo 90 - i*angleStep
            wRt.localRotation = Quaternion.Euler(0f, 0f, (angleStep * 0.5f) - (i * angleStep));

            Image wImg = wedge.GetComponent<Image>();
            if (circleSprite != null) wImg.sprite = circleSprite;
            wImg.type = Image.Type.Filled;
            wImg.fillMethod = Image.FillMethod.Radial360;
            wImg.fillOrigin = (int)Image.Origin360.Top;
            wImg.fillClockwise = true;
            wImg.fillAmount = fillAmount;
            wImg.color = SlicePalette[i % SlicePalette.Length];
            wImg.raycastTarget = false;
        }

        for (int i = count; i < 16; i++)
        {
            Transform extra = wedgesObj.transform.Find($"Wedge_{i}");
            if (extra != null) extra.gameObject.SetActive(false);
        }

        // 2. Embellecedor central (Casino Hub Dorado)
        Transform existingHub = rouletteWheel.Find("CenterHub");
        if (existingHub == null)
        {
            GameObject hubObj = new GameObject("CenterHub", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            hubObj.transform.SetParent(rouletteWheel, false);
            RectTransform hubRt = hubObj.GetComponent<RectTransform>();
            hubRt.anchorMin = new Vector2(0.5f, 0.5f);
            hubRt.anchorMax = new Vector2(0.5f, 0.5f);
            hubRt.pivot = new Vector2(0.5f, 0.5f);
            hubRt.anchoredPosition = Vector2.zero;
            hubRt.sizeDelta = new Vector2(44f, 44f);

            Image hubImg = hubObj.GetComponent<Image>();
            if (circleSprite != null) hubImg.sprite = circleSprite;
            hubImg.color = new Color(0.85f, 0.70f, 0.20f, 1f); // Dorado metálico
            hubImg.raycastTarget = false;

            GameObject gemObj = new GameObject("CenterGem", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            gemObj.transform.SetParent(hubObj.transform, false);
            RectTransform gemRt = gemObj.GetComponent<RectTransform>();
            gemRt.anchorMin = new Vector2(0.5f, 0.5f);
            gemRt.anchorMax = new Vector2(0.5f, 0.5f);
            gemRt.pivot = new Vector2(0.5f, 0.5f);
            gemRt.anchoredPosition = Vector2.zero;
            gemRt.sizeDelta = new Vector2(22f, 22f);

            Image gemImg = gemObj.GetComponent<Image>();
            if (circleSprite != null) gemImg.sprite = circleSprite;
            gemImg.color = new Color(0.18f, 0.12f, 0.24f, 1f); // Obsidiana casino
            gemImg.raycastTarget = false;
        }

        // 3. Topes / clavijas doradas en el borde entre cada segmento (chocan con RoulettePointer)
        Transform existingPegs = rouletteWheel.Find("RimPegsContainer");
        GameObject pegsObj;
        if (existingPegs == null)
        {
            pegsObj = new GameObject("RimPegsContainer", typeof(RectTransform));
            pegsObj.transform.SetParent(rouletteWheel, false);
            RectTransform pegsRt = pegsObj.GetComponent<RectTransform>();
            pegsRt.anchorMin = new Vector2(0.5f, 0.5f);
            pegsRt.anchorMax = new Vector2(0.5f, 0.5f);
            pegsRt.pivot = new Vector2(0.5f, 0.5f);
            pegsRt.anchoredPosition = Vector2.zero;
            pegsRt.sizeDelta = rouletteWheel.sizeDelta;
        }
        else
        {
            pegsObj = existingPegs.gameObject;
        }
        pegsObj.transform.SetAsLastSibling();

        float pegRadius = Mathf.Max(40f, (rouletteWheel.sizeDelta.x * 0.5f) - 5f);
        for (int i = 0; i < count; i++)
        {
            string pegName = $"RimPeg_{i}";
            Transform pegTr = pegsObj.transform.Find(pegName);
            GameObject peg;
            if (pegTr == null)
            {
                peg = new GameObject(pegName, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                peg.transform.SetParent(pegsObj.transform, false);
            }
            else
            {
                peg = pegTr.gameObject;
            }

            peg.SetActive(true);
            RectTransform pegRt = peg.GetComponent<RectTransform>();
            pegRt.anchorMin = new Vector2(0.5f, 0.5f);
            pegRt.anchorMax = new Vector2(0.5f, 0.5f);
            pegRt.pivot = new Vector2(0.5f, 0.5f);
            float pegAngleDeg = 90f + (angleStep * 0.5f) - (i * angleStep);
            float pegAngleRad = pegAngleDeg * Mathf.Deg2Rad;
            pegRt.anchoredPosition = new Vector2(Mathf.Cos(pegAngleRad), Mathf.Sin(pegAngleRad)) * pegRadius;
            pegRt.sizeDelta = new Vector2(8f, 8f);
            pegRt.localRotation = Quaternion.identity;

            Image pegImg = peg.GetComponent<Image>();
            if (circleSprite != null) pegImg.sprite = circleSprite;
            pegImg.color = new Color(1f, 0.88f, 0.30f, 1f);
            pegImg.raycastTarget = false;
        }

        for (int i = count; i < 16; i++)
        {
            Transform extraPeg = pegsObj.transform.Find($"RimPeg_{i}");
            if (extraPeg != null) extraPeg.gameObject.SetActive(false);
        }
    }

    private void EnsurePointerIndicatorExists()
    {
        if (rouletteWheel == null || rouletteWheel.parent == null) return;

        if (roulettePointer == null)
        {
            Transform existingPointer = rouletteWheel.parent.Find("RoulettePointer");
            if (existingPointer != null)
            {
                roulettePointer = existingPointer.GetComponent<RectTransform>();
            }
        }

        if (roulettePointer == null)
        {
            GameObject pointerObj = new GameObject("RoulettePointer", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            pointerObj.transform.SetParent(rouletteWheel.parent, false);
            roulettePointer = pointerObj.GetComponent<RectTransform>();

            TextMeshProUGUI tmp = pointerObj.GetComponent<TextMeshProUGUI>();
            tmp.text = "▼";
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 30f;
            tmp.color = new Color(1f, 0.85f, 0.2f, 1f);
            tmp.outlineWidth = 0.28f;
            tmp.outlineColor = Color.black;
            tmp.raycastTarget = false;
        }

        // Remache / eje superior sobre el que bascula la lengüeta del puntero
        if (roulettePointer.Find("PointerHingePin") == null)
        {
            GameObject pinObj = new GameObject("PointerHingePin", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            pinObj.transform.SetParent(roulettePointer, false);
            RectTransform pinRt = pinObj.GetComponent<RectTransform>();
            pinRt.anchorMin = new Vector2(0.5f, 0.85f);
            pinRt.anchorMax = new Vector2(0.5f, 0.85f);
            pinRt.pivot = new Vector2(0.5f, 0.5f);
            pinRt.anchoredPosition = Vector2.zero;
            pinRt.sizeDelta = new Vector2(8f, 8f);

            Image pinImg = pinObj.GetComponent<Image>();
            if (rouletteWheel.TryGetComponent(out Image wheelImg) && wheelImg.sprite != null)
            {
                pinImg.sprite = wheelImg.sprite;
            }
            pinImg.color = new Color(0.95f, 0.78f, 0.22f, 1f);
            pinImg.raycastTarget = false;
        }

        SyncPointerPosition();
    }

    public void SyncPointerPosition()
    {
        if (rouletteWheel == null || rouletteWheel.parent == null) return;
        if (roulettePointer == null)
        {
            Transform existingPointer = rouletteWheel.parent.Find("RoulettePointer");
            if (existingPointer != null) roulettePointer = existingPointer.GetComponent<RectTransform>();
        }
        if (roulettePointer == null) return;

        roulettePointer.anchorMin = rouletteWheel.anchorMin;
        roulettePointer.anchorMax = rouletteWheel.anchorMax;
        // Pivot arriba para que bascule como una lengüeta real de ruleta al chocar la punta inferior
        roulettePointer.pivot = new Vector2(0.5f, 0.85f);
        roulettePointer.sizeDelta = new Vector2(56f, 44f);

        float halfWheelHeight = (rouletteWheel.sizeDelta.y * 0.5f) * Mathf.Abs(rouletteWheel.localScale.y);
        pointerBaseAnchoredPos = rouletteWheel.anchoredPosition + new Vector2(0f, halfWheelHeight + 22f);
        if (!isSpinning)
        {
            roulettePointer.anchoredPosition = pointerBaseAnchoredPos;
            roulettePointer.localRotation = Quaternion.identity;
            roulettePointer.localScale = Vector3.one;
        }
        roulettePointer.SetAsLastSibling();
    }

    // Si el mazo de prueba solo tiene los 2 ataques iniciales, añade las habilidades del GDD desde Resources/Abilities (o las crea si no existen)
    private void EnsureDefaultGDDAbilitiesInDeck()
    {
        if (GameManager.Instance != null && GameManager.Instance.equippedRouletteAbilities.Count > 0)
        {
            playerDeck = new List<AbilitySO>(GameManager.Instance.equippedRouletteAbilities);
            return;
        }

        playerDeck.RemoveAll(a => a == null);
        if (playerDeck.Count >= 4) return;

#if UNITY_EDITOR
        string[] editorGuids = UnityEditor.AssetDatabase.FindAssets("t:AbilitySO", new[] { "Assets/Scripts/Abilities" });
        foreach (string guid in editorGuids)
        {
            string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
            AbilitySO editorAb = UnityEditor.AssetDatabase.LoadAssetAtPath<AbilitySO>(path);
            if (editorAb != null && !playerDeck.Exists(a => a.abilityName == editorAb.abilityName || a.name == editorAb.name))
            {
                playerDeck.Add(editorAb);
            }
        }
#endif

        // También intentamos cargar los ScriptableObjects reales desde Resources/Abilities (para builds)
        AbilitySO[] loadedFromResources = Resources.LoadAll<AbilitySO>("Abilities");
        if (loadedFromResources != null && loadedFromResources.Length > 0)
        {
            foreach (AbilitySO resAb in loadedFromResources)
            {
                if (resAb != null && !playerDeck.Exists(a => a.abilityName == resAb.abilityName || a.name == resAb.name))
                {
                    playerDeck.Add(resAb);
                }
            }
        }

        if (playerDeck.Count >= 6) return;

        Sprite fallbackIcon = (playerDeck.Count > 0 && playerDeck[0] != null) ? playerDeck[0].icon : null;

        if (!playerDeck.Exists(a => a.abilityName.Contains("Escudo")))
        {
            playerDeck.Add(CreateRuntimeAbility("Escudo Férreo", "Otorga escudo igual a la suma de dados + 2.", fallbackIcon,
                RequirementType.MinimumValue, 4, 2, useDmg: false, baseDmg: 0, useHeal: false, baseHeal: 0, useShield: true, baseShield: 2));
        }

        if (!playerDeck.Exists(a => a.abilityName.Contains("Curación") || a.abilityName.Contains("Cura")))
        {
            playerDeck.Add(CreateRuntimeAbility("Curación Arcana", "Recupera HP igual al valor del dado + 3.", fallbackIcon,
                RequirementType.MinimumValue, 3, 1, useDmg: false, baseDmg: 0, useHeal: true, baseHeal: 3, useShield: false, baseShield: 0));
        }

        if (!playerDeck.Exists(a => a.abilityName.Contains("Veneno") || a.abilityName.Contains("Toxina")))
        {
            AbilitySO poisonAb = CreateRuntimeAbility("Daga Venenosa", "Inflige 2 de daño y aplica 3 cargas de Veneno.", fallbackIcon,
                RequirementType.MaximumValue, 4, 1, useDmg: false, baseDmg: 2, useHeal: false, baseHeal: 0, useShield: false, baseShield: 0);
            poisonAb.statusEffects.Add(new StatusEffect { effectType = StatusEffectType.Poison, durationOrStacks = 3 });
            playerDeck.Add(poisonAb);
        }

        if (!playerDeck.Exists(a => a.abilityName.Contains("Bola de Fuego")))
        {
            AbilitySO fireAb = CreateRuntimeAbility("Bola de Fuego", "Suma 9 o más con hasta 2 dados para causar gran daño y Vulnerabilidad.", fallbackIcon,
                RequirementType.MinimumValue, 9, 2, useDmg: true, baseDmg: 4, useHeal: false, baseHeal: 0, useShield: false, baseShield: 0);
            fireAb.statusEffects.Add(new StatusEffect { effectType = StatusEffectType.Vulnerability, durationOrStacks = 2 });
            playerDeck.Add(fireAb);
        }
    }

    private AbilitySO CreateRuntimeAbility(
        string name, string desc, Sprite icon,
        RequirementType req, int targetVal, int maxSlots,
        bool useDmg, int baseDmg, bool useHeal, int baseHeal, bool useShield, int baseShield)
    {
        AbilitySO ab = ScriptableObject.CreateInstance<AbilitySO>();
        ab.name = name;
        ab.abilityName = name;
        ab.description = desc;
        ab.icon = AbilityIconFactory.GetIconForAbility(ab);
        ab.requirement = req;
        ab.targetValue = targetVal;
        ab.maxDiceSlots = maxSlots;
        ab.useDiceValueAsDamage = useDmg;
        ab.baseDamageAmount = baseDmg;
        ab.useDiceValueAsHeal = useHeal;
        ab.healAmount = baseHeal;
        ab.useDiceValueAsShield = useShield;
        ab.shieldAmount = baseShield;
        return ab;
    }

    public void PopulateSlicesFromDeck()
    {
        if (playerDeck.Count == 0) return;

        EnsureDeckUsesRuntimeClones();

        int activeCount = Mathf.Min(targetSegmentCount, rouletteSlices.Count);
        for (int i = 0; i < activeCount; i++)
        {
            AbilitySO ability = playerDeck[i % playerDeck.Count];
            rouletteSlices[i].SetupSlice(ability);
        }
    }

    /// <summary>
    /// Garantiza que playerDeck contiene copias en memoria (Instantiate) y nunca referencias directas a assets en disco.
    /// </summary>
    public void EnsureDeckUsesRuntimeClones()
    {
        HashSet<AbilitySO> catalogAssets = new HashSet<AbilitySO>();
        if (GameManager.Instance != null && GameManager.Instance.allAbilitiesCatalog != null)
        {
            foreach (AbilitySO asset in GameManager.Instance.allAbilitiesCatalog)
            {
                if (asset != null) catalogAssets.Add(asset);
            }
        }

        for (int i = 0; i < playerDeck.Count; i++)
        {
            AbilitySO ab = playerDeck[i];
            if (ab == null) continue;

            bool isDiskAsset = catalogAssets.Contains(ab);
#if UNITY_EDITOR
            if (!isDiskAsset && UnityEditor.AssetDatabase.Contains(ab))
            {
                isDiskAsset = true;
            }
#endif
            if (isDiskAsset)
            {
                playerDeck[i] = ab.CreateRuntimeClone();
            }
        }
    }

    /// <summary>
    /// Mejora una habilidad de playerDeck en tiempo de ejecución y actualiza las porciones visuales (RouletteSlice).
    /// </summary>
    public bool UpgradeAbility(AbilitySO targetAbility)
    {
        if (targetAbility == null) return false;
        EnsureDeckUsesRuntimeClones();

        AbilitySO match = playerDeck.Find(a => a == targetAbility);
        if (match == null)
        {
            match = playerDeck.Find(a => a != null && !a.isUpgraded && a.GetBaseAbilityName() == targetAbility.GetBaseAbilityName());
        }

        bool upgraded = false;
        if (match != null)
        {
            upgraded = match.isUpgraded || match.ApplyUpgrade();
        }
        else if (!targetAbility.isUpgraded)
        {
            upgraded = targetAbility.ApplyUpgrade();
        }

        PopulateSlicesFromDeck();
        if (playableSlots != null)
        {
            foreach (AbilitySlot slot in playableSlots)
            {
                if (slot != null && slot.abilityData != null && slot.abilityData == match)
                {
                    slot.RefreshSlotPreview();
                }
            }
        }

        return upgraded;
    }

    public void ResetTurnSpins(int bonusSpins, int baseSpins = 2)
    {
        remainingSpinsThisTurn = Mathf.Max(1, baseSpins) + Mathf.Max(0, bonusSpins);
    }

    public void EnableRouletteButton(bool enable)
    {
        if (rouletteButton != null) rouletteButton.interactable = enable;
    }

    public void SpinRoulette()
    {
        if (isSpinning || remainingSpinsThisTurn <= 0) return;
        if (turnManager != null && !turnManager.CanSpinRouletteNow()) return;

        if (playerDeck.Count == 0)
        {
            Debug.LogWarning("El playerDeck está vacío, no se puede girar.");
            return;
        }

        remainingSpinsThisTurn--;
        EnableRouletteButton(false);

        if (playableSlots != null)
        {
            foreach (AbilitySlot slot in playableSlots)
            {
                if (slot != null) slot.PrepareForRouletteSpin();
            }
        }

        ConfigureDynamicSegments(targetSegmentCount);
        PopulateSlicesFromDeck();
        SyncPointerPosition();

        int activeCount = Mathf.Min(targetSegmentCount, rouletteSlices.Count);
        int winningIndex = Random.Range(0, activeCount);

        AudioManager.Instance?.PlayRouletteSpin();
        spinStartFeedback?.PlayFeedbacks();
        StartCoroutine(SpinCoroutine(winningIndex, activeCount));
    }

    private IEnumerator SpinCoroutine(int winningIndex, int activeCount)
    {
        isSpinning = true;
        EnsurePointerIndicatorExists();
        SyncPointerPosition();
        if (roulettePointer != null)
        {
            roulettePointer.anchoredPosition = pointerBaseAnchoredPos;
            roulettePointer.localRotation = Quaternion.identity;
            roulettePointer.localScale = Vector3.one;
            roulettePointer.SetAsLastSibling();
        }

        float angleStep = 360f / Mathf.Max(1, activeCount);
        // Para que el segmento winningIndex (situado en 90 - winningIndex*angleStep) quede arriba en 90 grados,
        // el ángulo Z final de la rueda debe ser +(winningIndex * angleStep) (o su equivalente en giro horario)
        float targetAngleNormalized = Mathf.Repeat(winningIndex * angleStep, 360f);

        float startZ = rouletteWheel != null ? rouletteWheel.localEulerAngles.z : 0f;
        int fullSpins = Random.Range(4, 7);
        float deltaToTarget = Mathf.Repeat(startZ - targetAngleNormalized, 360f);
        float totalClockwiseRotation = (fullSpins * 360f) + deltaToTarget;

        // Estado físico de la lengüeta (RoulettePointer) para el efecto de rebote tic-tic-tic
        float pointerAngle = 0f;
        float pointerVelocity = 0f;
        float pointerScalePunch = 0f;
        int lastPegIndex = Mathf.FloorToInt(((-startZ) + (angleStep * 0.5f)) / angleStep);

        float timeElapsed = 0f;
        while (timeElapsed < spinDuration)
        {
            float dt = Time.deltaTime;
            timeElapsed += dt;
            float t = Mathf.Clamp01(timeElapsed / spinDuration);
            // Ease-out cúbico para frenado realista de ruleta de casino
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            float currentZ = startZ - (totalClockwiseRotation * eased);

            if (rouletteWheel != null)
            {
                rouletteWheel.localEulerAngles = new Vector3(0f, 0f, currentZ);
            }

            if (roulettePointer != null)
            {
                float unwrappedClockwise = -currentZ;
                float normalizedPegPos = (unwrappedClockwise + (angleStep * 0.5f)) / angleStep;
                int currentPegIndex = Mathf.FloorToInt(normalizedPegPos);
                float pegPhase = normalizedPegPos - currentPegIndex;

                // Empuje progresivo cuando la clavija del borde roza la punta inferior de la flecha
                float contactAngle = 0f;
                if (pegPhase > 0.76f)
                {
                    float contactT = (pegPhase - 0.76f) / 0.24f;
                    contactAngle = Mathf.SmoothStep(0f, 34f, contactT);
                }

                // Rebote / chasquido cada vez que una división de segmento supera el puntero
                if (currentPegIndex > lastPegIndex)
                {
                    lastPegIndex = currentPegIndex;
                    float speedFactor = Mathf.Clamp01(1f - (t * 0.45f));
                    pointerAngle = Mathf.Max(pointerAngle, Mathf.Lerp(26f, 38f, speedFactor));
                    pointerVelocity = -Mathf.Lerp(240f, 420f, speedFactor);
                    pointerScalePunch = Mathf.Lerp(0.08f, 0.16f, speedFactor);
                }

                // Muelle amortiguado que devuelve la lengüeta a su posición vertical
                const float stiffness = 680f;
                const float damping = 24f;
                float accel = (-stiffness * pointerAngle) - (damping * pointerVelocity);
                pointerVelocity += accel * dt;
                pointerAngle += pointerVelocity * dt;

                if (contactAngle > pointerAngle)
                {
                    pointerAngle = contactAngle;
                    if (pointerVelocity < 0f) pointerVelocity = 0f;
                }

                pointerAngle = Mathf.Clamp(pointerAngle, -16f, 44f);
                pointerScalePunch = Mathf.MoveTowards(pointerScalePunch, 0f, dt * 1.4f);

                roulettePointer.localEulerAngles = new Vector3(0f, 0f, pointerAngle);
                roulettePointer.anchoredPosition = pointerBaseAnchoredPos + new Vector2(0f, Mathf.Abs(pointerAngle) * 0.1f);
                roulettePointer.localScale = Vector3.one * (1f + pointerScalePunch);
            }

            yield return null; 
        }

        if (rouletteWheel != null)
        {
            rouletteWheel.localEulerAngles = new Vector3(0f, 0f, targetAngleNormalized);
        }

        AudioManager.Instance?.PlayRouletteStop();

        // Al acabar de girar la ruleta, asentamos el RoulettePointer y devolvemos suavemente
        // las imágenes de cada slice a su rotación original vertical (0°) para que no queden giradas
        float[] sliceStartWorldZ = new float[activeCount];
        bool anySliceNeedsReset = false;
        for (int i = 0; i < activeCount; i++)
        {
            if (rouletteSlices[i] != null)
            {
                sliceStartWorldZ[i] = rouletteSlices[i].GetIconWorldZ();
                if (Mathf.Abs(Mathf.DeltaAngle(sliceStartWorldZ[i], 0f)) > 0.5f)
                {
                    anySliceNeedsReset = true;
                }
            }
        }

        float settleDuration = 0.22f;
        float settleElapsed = 0f;
        float settleStartPointerAngle = pointerAngle;
        if (anySliceNeedsReset || Mathf.Abs(settleStartPointerAngle) > 0.5f)
        {
            while (settleElapsed < settleDuration)
            {
                float dt = Time.deltaTime;
                settleElapsed += dt;
                float u = Mathf.Clamp01(settleElapsed / settleDuration);
                float smoothU = 1f - Mathf.Pow(1f - u, 3f);

                for (int i = 0; i < activeCount; i++)
                {
                    if (rouletteSlices[i] == null) continue;
                    float deltaZ = Mathf.DeltaAngle(sliceStartWorldZ[i], 0f);
                    rouletteSlices[i].SetIconWorldZ(sliceStartWorldZ[i] + (deltaZ * smoothU));
                }

                if (roulettePointer != null)
                {
                    const float stiffness = 760f;
                    const float damping = 28f;
                    float accel = (-stiffness * pointerAngle) - (damping * pointerVelocity);
                    pointerVelocity += accel * dt;
                    pointerAngle += pointerVelocity * dt;
                    pointerScalePunch = Mathf.MoveTowards(pointerScalePunch, 0f, dt * 1.8f);

                    roulettePointer.localEulerAngles = new Vector3(0f, 0f, pointerAngle);
                    roulettePointer.anchoredPosition = pointerBaseAnchoredPos + new Vector2(0f, Mathf.Abs(pointerAngle) * 0.1f);
                    roulettePointer.localScale = Vector3.one * (1f + pointerScalePunch);
                }

                yield return null;
            }
        }

        ResetAllSlicesToUpright(activeCount);
        if (roulettePointer != null)
        {
            roulettePointer.localRotation = Quaternion.identity;
            roulettePointer.anchoredPosition = pointerBaseAnchoredPos;
            roulettePointer.localScale = Vector3.one;
        }

        AbilitySO primarySelectedAbility = null;
        for (int i = 0; i < playableSlots.Count; i++)
        {
            AbilitySlot slot = playableSlots[i];
            if (slot == null) continue;

            int sliceIdx = (winningIndex + i) % activeCount;
            RouletteSlice winningSlice = rouletteSlices[sliceIdx];
            if (primarySelectedAbility == null) primarySelectedAbility = winningSlice.assignedAbility;
            Debug.Log($"Puntero en segmento #{sliceIdx + 1}: la ranura {slot.name} desbloquea {winningSlice.assignedAbility.abilityName}");
            slot.SetupSlot(winningSlice.assignedAbility);
        }

        if (primarySelectedAbility != null)
        {
            OnRouletteResultSelected?.Invoke(primarySelectedAbility);
        }

        spinStopFeedback?.PlayFeedbacks();
        isSpinning = false;

        if (turnManager != null)
        {
            turnManager.OnRouletteSpinFinished();
        }
    }

    public void ResetAllSlicesToUpright(int count = -1)
    {
        int limit = count < 0 ? rouletteSlices.Count : Mathf.Min(count, rouletteSlices.Count);
        for (int i = 0; i < limit; i++)
        {
            if (rouletteSlices[i] != null)
            {
                rouletteSlices[i].ResetToUprightRotation();
            }
        }
    }

    private void OnDisable()
    {
        isSpinning = false;
        ResetAllSlicesToUpright();
        if (roulettePointer != null)
        {
            roulettePointer.localRotation = Quaternion.identity;
            roulettePointer.anchoredPosition = pointerBaseAnchoredPos;
            roulettePointer.localScale = Vector3.one;
        }
    }
}