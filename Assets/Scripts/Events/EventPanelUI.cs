using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EventPanelUI : MonoBehaviour
{
    private Canvas parentCanvas;
    private GameObject modalOverlay;
    private Transform choicesContainer;
    private GameObject diceRollBox;
    private Image diceRollBg;
    private TextMeshProUGUI diceRollNumberText;
    private TextMeshProUGUI diceRollStatusText;
    private TextMeshProUGUI narrativeBodyText;
    private GameObject continueBtnObj;

    private CasinoEventSO currentEvent;
    private Action onEventFinishedCallback;
    private bool playerDiedInEvent = false;
    private bool isRollingDie = false;

    public void ShowEvent(Canvas canvas, CasinoEventSO casinoEvent, Action onCompleted)
    {
        if (canvas == null || casinoEvent == null)
        {
            onCompleted?.Invoke();
            return;
        }

        CloseImmediate();

        parentCanvas = canvas;
        currentEvent = casinoEvent;
        onEventFinishedCallback = onCompleted;
        playerDiedInEvent = false;
        isRollingDie = false;

        BuildEventModalUI();
    }

    public void CloseImmediate()
    {
        if (modalOverlay != null)
        {
            Destroy(modalOverlay);
            modalOverlay = null;
        }
    }

    private void BuildEventModalUI()
    {
        modalOverlay = new GameObject("CasinoEventModalOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        modalOverlay.transform.SetParent(parentCanvas.transform, false);
        modalOverlay.transform.SetAsLastSibling();

        RectTransform overlayRt = modalOverlay.GetComponent<RectTransform>();
        overlayRt.anchorMin = Vector2.zero;
        overlayRt.anchorMax = Vector2.one;
        overlayRt.offsetMin = Vector2.zero;
        overlayRt.offsetMax = Vector2.zero;
        modalOverlay.GetComponent<Image>().color = new Color(0.04f, 0.03f, 0.08f, 0.92f);

        // Tarjeta principal del Evento de Casino
        GameObject card = new GameObject("EventCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        card.transform.SetParent(modalOverlay.transform, false);
        RectTransform cardRt = card.GetComponent<RectTransform>();
        cardRt.sizeDelta = new Vector2(1140f, 700f);
        cardRt.anchoredPosition = Vector2.zero;
        card.GetComponent<Image>().color = new Color(0.13f, 0.10f, 0.20f, 0.99f);

        Outline cardOutline = card.GetComponent<Outline>();
        cardOutline.effectColor = new Color(1f, 0.80f, 0.25f, 0.85f);
        cardOutline.effectDistance = new Vector2(2f, -2f);

        // Cabecera
        CreateLabel(card.transform,
            $"<color=#FFD700><b>🎲 EVENTO DE CASINO — {currentEvent.eventTitle.ToUpperInvariant()}</b></color>",
            new Vector2(0f, 295f), new Vector2(1060f, 54f), 30f, TextAlignmentOptions.Center);

        // Marco de Ilustración a la izquierda
        GameObject artFrame = new GameObject("IllustrationFrame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        artFrame.transform.SetParent(card.transform, false);
        RectTransform artFrameRt = artFrame.GetComponent<RectTransform>();
        artFrameRt.anchoredPosition = new Vector2(-375f, 95f);
        artFrameRt.sizeDelta = new Vector2(240f, 240f);
        artFrame.GetComponent<Image>().color = new Color(0.08f, 0.06f, 0.13f, 1f);
        artFrame.GetComponent<Outline>().effectColor = new Color(0.65f, 0.48f, 0.90f, 0.7f);

        GameObject artImgObj = new GameObject("Illustration", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        artImgObj.transform.SetParent(artFrame.transform, false);
        RectTransform artRt = artImgObj.GetComponent<RectTransform>();
        artRt.anchorMin = new Vector2(0.1f, 0.1f);
        artRt.anchorMax = new Vector2(0.9f, 0.9f);
        artRt.offsetMin = Vector2.zero;
        artRt.offsetMax = Vector2.zero;

        Image artImg = artImgObj.GetComponent<Image>();
        artImg.sprite = currentEvent.illustration != null ? currentEvent.illustration : AbilityIconFactory.GetEventDiceIcon();
        artImg.preserveAspect = true;

        // Texto narrativo a la derecha de la ilustración
        narrativeBodyText = CreateLabel(card.transform,
            currentEvent.narrativeDescription,
            new Vector2(145f, 125f), new Vector2(740f, 190f), 21f, TextAlignmentOptions.TopLeft);

        // Caja visual de Tirada de Dado 1d6 (oculta hasta que el jugador elige una opción de apuesta)
        diceRollBox = new GameObject("DiceRollAnimationBox", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        diceRollBox.transform.SetParent(card.transform, false);
        RectTransform diceRt = diceRollBox.GetComponent<RectTransform>();
        diceRt.anchoredPosition = new Vector2(145f, -35f);
        diceRt.sizeDelta = new Vector2(420f, 118f);
        diceRollBg = diceRollBox.GetComponent<Image>();
        diceRollBg.color = new Color(0.18f, 0.15f, 0.28f, 1f);
        diceRollBox.GetComponent<Outline>().effectColor = new Color(1f, 0.85f, 0.30f, 0.9f);

        GameObject dieSquare = new GameObject("VisualDie1d6", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        dieSquare.transform.SetParent(diceRollBox.transform, false);
        RectTransform dieSqRt = dieSquare.GetComponent<RectTransform>();
        dieSqRt.anchorMin = new Vector2(0f, 0.5f);
        dieSqRt.anchorMax = new Vector2(0f, 0.5f);
        dieSqRt.pivot = new Vector2(0.5f, 0.5f);
        dieSqRt.anchoredPosition = new Vector2(64f, 0f);
        dieSqRt.sizeDelta = new Vector2(86f, 86f);
        dieSquare.GetComponent<Image>().color = new Color(0.96f, 0.94f, 0.88f, 1f);
        dieSquare.GetComponent<Outline>().effectColor = Color.black;

        diceRollNumberText = CreateLabel(dieSquare.transform, "?", Vector2.zero, new Vector2(86f, 86f), 44f, TextAlignmentOptions.Center);
        diceRollNumberText.color = new Color(0.12f, 0.08f, 0.18f, 1f);
        diceRollNumberText.fontStyle = FontStyles.Bold;

        diceRollStatusText = CreateLabel(diceRollBox.transform, "Lanzando 1d6...", new Vector2(54f, 0f), new Vector2(280f, 96f), 19f, TextAlignmentOptions.MidlineLeft);
        diceRollBox.SetActive(false);

        // Contenedor de botones de decisión
        GameObject choicesObj = new GameObject("ChoicesList", typeof(RectTransform), typeof(VerticalLayoutGroup));
        choicesObj.transform.SetParent(card.transform, false);
        RectTransform choicesRt = choicesObj.GetComponent<RectTransform>();
        choicesRt.anchoredPosition = new Vector2(0f, -155f);
        choicesRt.sizeDelta = new Vector2(1020f, 230f);

        VerticalLayoutGroup vlg = choicesObj.GetComponent<VerticalLayoutGroup>();
        vlg.spacing = 12f;
        vlg.childAlignment = TextAnchor.MiddleCenter;
        vlg.childControlWidth = true;
        vlg.childControlHeight = true;
        vlg.childForceExpandWidth = true;
        vlg.childForceExpandHeight = false;
        choicesContainer = choicesObj.transform;

        for (int i = 0; i < currentEvent.choices.Count; i++)
        {
            EventChoice choice = currentEvent.choices[i];
            if (choice == null) continue;

            bool canPick = currentEvent.CanSelectChoice(choice, out string blockReason);
            string tag = choice.isDiceGamble
                ? $"<color=#FFE066>[🎲 Apuesta 1d6: {choice.minRollForSuccess}+]</color> "
                : "<color=#88EEFF>[Directo]</color> ";
            string suffix = !canPick && !string.IsNullOrEmpty(blockReason)
                ? $"  <color=#FF7777>({blockReason})</color>"
                : "";

            Button btn = CreateChoiceButton(choicesContainer, $"{tag}{choice.choiceLabel}{suffix}", canPick, () =>
            {
                OnChoiceSelected(choice);
            });
            btn.interactable = canPick;
        }

        // Botón Continuar (oculto hasta resolver el evento)
        Button contBtn = CreateActionButton(card.transform, "Continuar (Volver al Mapa) >>", new Vector2(0f, -275f), new Vector2(380f, 58f), new Color(0.22f, 0.68f, 0.34f, 1f), () =>
        {
            FinishAndCloseEvent();
        });
        continueBtnObj = contBtn.gameObject;
        continueBtnObj.SetActive(false);
    }

    private void OnChoiceSelected(EventChoice choice)
    {
        if (isRollingDie || choice == null || GameManager.Instance == null) return;

        if (choice.goldCost > 0)
        {
            if (GameManager.Instance.gold < choice.goldCost) return;
            GameManager.Instance.gold -= choice.goldCost;
        }

        if (choicesContainer != null)
        {
            choicesContainer.gameObject.SetActive(false);
        }

        if (choice.isDiceGamble)
        {
            StartCoroutine(RollEventDieCoroutine(choice));
        }
        else
        {
            CasinoEventSO.ApplyOutcome(
                choice.successOutcome,
                choice.successAmount,
                choice.successSecondaryAmount,
                out string summary,
                out playerDiedInEvent);

            narrativeBodyText.text =
                $"{choice.successResultText}\n\n" +
                $"<b>Resultado:</b> {summary}";

            continueBtnObj.SetActive(true);
        }
    }

    private IEnumerator RollEventDieCoroutine(EventChoice choice)
    {
        isRollingDie = true;
        diceRollBox.SetActive(true);
        diceRollBg.color = new Color(0.18f, 0.15f, 0.28f, 1f);
        diceRollStatusText.text = $"<color=#FFE066><b>Apostando 1d6...</b></color>\nNecesitas <b>{choice.minRollForSuccess} o más</b>";

        AudioManager.Instance?.PlayDiceRoll();

        int finalRoll = UnityEngine.Random.Range(1, 7);
        RectTransform dieSquareRt = diceRollNumberText.transform.parent.GetComponent<RectTransform>();

        const float rollDuration = 1.05f;
        float elapsed = 0f;
        float nextFaceSwap = 0f;

        while (elapsed < rollDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / rollDuration);

            if (elapsed >= nextFaceSwap)
            {
                int previewFace = UnityEngine.Random.Range(1, 7);
                diceRollNumberText.text = previewFace.ToString();
                nextFaceSwap = elapsed + Mathf.Lerp(0.04f, 0.16f, t * t);
                AudioManager.Instance?.PlayDicePickup();
            }

            float bounce = 1f + (Mathf.Sin(t * Mathf.PI * 6f) * 0.14f * (1f - t));
            dieSquareRt.localScale = new Vector3(bounce, bounce, 1f);
            dieSquareRt.localEulerAngles = new Vector3(0f, 0f, Mathf.Sin(t * Mathf.PI * 8f) * 14f * (1f - t));
            yield return null;
        }

        dieSquareRt.localScale = Vector3.one * 1.22f;
        dieSquareRt.localRotation = Quaternion.identity;
        diceRollNumberText.text = finalRoll.ToString();

        bool success = finalRoll >= choice.minRollForSuccess;
        if (success)
        {
            diceRollBg.color = new Color(0.12f, 0.36f, 0.20f, 1f);
            diceRollStatusText.text = $"<color=#66FF88><b>¡HAS SACADO UN {finalRoll}!</b></color>\n¡Apuesta ganada ({choice.minRollForSuccess}+)!";
            CasinoEventSO.ApplyOutcome(choice.successOutcome, choice.successAmount, choice.successSecondaryAmount, out string summary, out playerDiedInEvent);
            narrativeBodyText.text = $"{choice.successResultText}\n\n<b>Recompensa:</b> {summary}";
        }
        else
        {
            diceRollBg.color = new Color(0.40f, 0.14f, 0.16f, 1f);
            diceRollStatusText.text = $"<color=#FF6666><b>HAS SACADO UN {finalRoll}...</b></color>\nApuesta perdida (necesitabas {choice.minRollForSuccess}+)";
            CasinoEventSO.ApplyOutcome(choice.failOutcome, choice.failAmount, choice.failSecondaryAmount, out string summary, out playerDiedInEvent);
            narrativeBodyText.text = $"{choice.failResultText}\n\n<b>Consecuencia:</b> {summary}";
        }

        // Suave asentado final del dado
        float settle = 0f;
        while (settle < 0.18f)
        {
            settle += Time.unscaledDeltaTime;
            float s = Mathf.Lerp(1.22f, 1f, settle / 0.18f);
            dieSquareRt.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        dieSquareRt.localScale = Vector3.one;

        isRollingDie = false;
        continueBtnObj.SetActive(true);
    }

    private void FinishAndCloseEvent()
    {
        if (playerDiedInEvent && GameManager.Instance != null)
        {
            CloseImmediate();
            GameManager.Instance.OnCombatDefeatPermadeath();
            return;
        }

        Action cb = onEventFinishedCallback;
        CloseImmediate();
        cb?.Invoke();
    }

    private TextMeshProUGUI CreateLabel(Transform parent, string text, Vector2 pos, Vector2 size, float fontSize, TextAlignmentOptions align)
    {
        GameObject obj = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = fontSize;
        tmp.alignment = align;
        tmp.color = Color.white;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;
        return tmp;
    }

    private Button CreateChoiceButton(Transform parent, string label, bool enabledState, UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = new GameObject("ChoiceBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button), typeof(LayoutElement));
        btnObj.transform.SetParent(parent, false);
        LayoutElement le = btnObj.GetComponent<LayoutElement>();
        le.preferredHeight = 62f;
        le.minHeight = 58f;

        btnObj.GetComponent<Image>().color = enabledState
            ? new Color(0.24f, 0.20f, 0.36f, 1f)
            : new Color(0.18f, 0.16f, 0.22f, 0.65f);

        Button btn = btnObj.GetComponent<Button>();
        btn.onClick.AddListener(() => AudioManager.Instance?.PlayButtonClick());
        btn.onClick.AddListener(onClick);

        GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        txtObj.transform.SetParent(btnObj.transform, false);
        RectTransform txtRt = txtObj.GetComponent<RectTransform>();
        txtRt.anchorMin = Vector2.zero;
        txtRt.anchorMax = Vector2.one;
        txtRt.offsetMin = new Vector2(18f, 6f);
        txtRt.offsetMax = new Vector2(-18f, -6f);

        TextMeshProUGUI tmp = txtObj.GetComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 18.5f;
        tmp.alignment = TextAlignmentOptions.MidlineLeft;
        tmp.color = enabledState ? Color.white : new Color(0.7f, 0.7f, 0.75f, 0.8f);
        tmp.raycastTarget = false;
        return btn;
    }

    private Button CreateActionButton(Transform parent, string label, Vector2 pos, Vector2 size, Color bgColor, UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = new GameObject("ContinueBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(parent, false);
        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        btnObj.GetComponent<Image>().color = bgColor;

        Button btn = btnObj.GetComponent<Button>();
        btn.onClick.AddListener(() => AudioManager.Instance?.PlayButtonClick());
        btn.onClick.AddListener(onClick);

        CreateLabel(btnObj.transform, $"<b>{label}</b>", Vector2.zero, size, 20f, TextAlignmentOptions.Center);
        return btn;
    }
}
