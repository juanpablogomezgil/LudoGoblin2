using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using TMPro;

public class MainMenuController : MonoBehaviour
{
    private Canvas menuCanvas;
    private GameObject epiloguePanel;
    private GameObject creditsPanel;
    private GameObject optionsPanel;
    private GameObject tutorialPanel;
    private Transform tutorialPageContainer;
    private TextMeshProUGUI tutorialPageIndicatorText;
    private Button tutorialPrevBtn;
    private Button tutorialNextBtn;
    private readonly List<Button> tutorialTabButtons = new List<Button>();
    private int currentTutorialPage = 0;
    private const int TotalTutorialPages = 5;
    private bool isWaitingForKeyRebind = false;
    private CombatKeyAction pendingRebindAction;
    private int rebindListenStartFrame = -1;
    private TextMeshProUGUI rebindHintText;
    private readonly Dictionary<CombatKeyAction, Button> keybindButtons = new Dictionary<CombatKeyAction, Button>();
    private readonly Dictionary<CombatKeyAction, TextMeshProUGUI> keybindButtonLabels = new Dictionary<CombatKeyAction, TextMeshProUGUI>();
    public bool alwaysShowSplash = true;
    private static bool splashAlreadyShown = false;
    private GameObject splashPanel;
    private bool splashSkipped = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSplashState()
    {
        splashAlreadyShown = false;
    }

    private void Start()
    {
        EnsureEventSystem();
        ApplySavedDisplaySettings();
        BuildMainMenuUI();

        if (alwaysShowSplash || !splashAlreadyShown)
        {
            ShowSplashScreen();
        }
    }

    private void Update()
    {
        if (tutorialPanel != null && Keyboard.current != null)
        {
            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                AudioManager.Instance?.PlayButtonClick();
                Destroy(tutorialPanel);
                tutorialPanel = null;
                return;
            }
            if (Keyboard.current.leftArrowKey.wasPressedThisFrame && currentTutorialPage > 0)
            {
                AudioManager.Instance?.PlayButtonClick();
                SetTutorialPage(currentTutorialPage - 1);
                return;
            }
            if (Keyboard.current.rightArrowKey.wasPressedThisFrame && currentTutorialPage < TotalTutorialPages - 1)
            {
                AudioManager.Instance?.PlayButtonClick();
                SetTutorialPage(currentTutorialPage + 1);
                return;
            }
        }

        if (!isWaitingForKeyRebind) return;
        if (optionsPanel == null)
        {
            isWaitingForKeyRebind = false;
            return;
        }

        if (Time.frameCount <= rebindListenStartFrame || Keyboard.current == null) return;

        foreach (KeyControl kc in Keyboard.current.allKeys)
        {
            if (kc == null || kc.keyCode == Key.None || kc.keyCode == Key.IMESelected) continue;
            if (!kc.wasPressedThisFrame) continue;

            if (kc.keyCode == Key.Escape)
            {
                isWaitingForKeyRebind = false;
                AudioManager.Instance?.PlayButtonClick();
                RefreshKeybindButtonsUI();
                return;
            }

            KeybindManager.SetKey(pendingRebindAction, kc.keyCode);
            isWaitingForKeyRebind = false;
            AudioManager.Instance?.PlayButtonClick();
            RefreshKeybindButtonsUI();
            return;
        }
    }

    private void ApplySavedDisplaySettings()
    {
        if (PlayerPrefs.HasKey("Settings_ScreenWidth") && PlayerPrefs.HasKey("Settings_ScreenHeight"))
        {
            int w = PlayerPrefs.GetInt("Settings_ScreenWidth");
            int h = PlayerPrefs.GetInt("Settings_ScreenHeight");
            FullScreenMode mode = (FullScreenMode)PlayerPrefs.GetInt("Settings_ScreenMode", (int)Screen.fullScreenMode);
            if (w > 0 && h > 0)
            {
                Screen.SetResolution(w, h, mode);
            }
        }
    }

    private void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem", typeof(EventSystem), typeof(UnityEngine.InputSystem.UI.InputSystemUIInputModule));
        }
    }

    private void BuildMainMenuUI()
    {
        menuCanvas = FindFirstObjectByType<Canvas>();
        if (menuCanvas == null)
        {
            GameObject canvasObj = new GameObject("MainMenuCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            menuCanvas = canvasObj.GetComponent<Canvas>();
            menuCanvas.renderMode = RenderMode.ScreenSpaceOverlay;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
        }

        // Fondo del Casino-Mazmorra
        GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bgObj.transform.SetParent(menuCanvas.transform, false);
        RectTransform bgRt = bgObj.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;

        Sprite bgSprite = GetMenuBackgroundSprite();
        Image bgImg = bgObj.GetComponent<Image>();
        if (bgSprite != null)
        {
            bgImg.sprite = bgSprite;
            bgImg.type = Image.Type.Simple;
            bgImg.color = new Color(0.40f, 0.38f, 0.45f, 1f); // Tinte oscuro para resaltar logo y botones
        }
        else
        {
            bgImg.color = new Color(0.09f, 0.06f, 0.14f, 1f);
        }

        // Capa de viñeta / contraste para máxima legibilidad
        GameObject darkOverlay = new GameObject("DarkOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        darkOverlay.transform.SetParent(bgObj.transform, false);
        RectTransform doRt = darkOverlay.GetComponent<RectTransform>();
        doRt.anchorMin = Vector2.zero;
        doRt.anchorMax = Vector2.one;
        doRt.offsetMin = Vector2.zero;
        doRt.offsetMax = Vector2.zero;
        Image doImg = darkOverlay.GetComponent<Image>();
        doImg.color = new Color(0.06f, 0.04f, 0.10f, 0.60f);
        doImg.raycastTarget = false;

        // Título del juego con la imagen del Logo
        Sprite logoSprite = GetLogoSprite();
        if (logoSprite != null)
        {
            CreateImage(bgObj.transform, logoSprite, new Vector2(0f, 335f), new Vector2(580f, 185f), Color.white);
        }
        else
        {
            CreateText(bgObj.transform, "<b><color=#44EE44>LUDOGOBLIN</color></b>", new Vector2(0f, 330f), new Vector2(900f, 90f), 64f, new Color(0.3f, 0.95f, 0.3f, 1f));
        }

        CreateText(bgObj.transform, "<i>El Casino-Mazmorra del Rey Goblin Brujo</i>", new Vector2(0f, 225f), new Vector2(900f, 38f), 24f, new Color(0.90f, 0.85f, 0.98f, 1f));

        string loreIntro =
            "Kael apostó su propia alma contra el avaricioso Rey Goblin Brujo y perdió.\n" +
            "Despojado de sus armas y arrojado a las profundidades del Casino-Mazmorra,\n" +
            "solo podrá recuperar su libertad dominando la Ruleta Mágica y los Dados de Poder.";
        CreateText(bgObj.transform, loreIntro, new Vector2(0f, 145f), new Vector2(1050f, 90f), 19f, new Color(0.92f, 0.92f, 0.92f, 1f));

        // Botón Nueva Partida
        CreateButton(bgObj.transform, "NUEVA PARTIDA (Nueva Run)", new Vector2(0f, 50f), new Vector2(380f, 52f), new Color(0.22f, 0.65f, 0.35f, 1f), () =>
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.StartNewRun();
                GameManager.Instance.LoadSceneSafe(GameManager.BuildSceneName, GameManager.CombatSceneName);
            }
        });

        // Botón Continuar Run (si existe archivo de guardado)
        bool hasSave = GameManager.Instance != null && GameManager.Instance.HasSavedRun();
        Button continueBtn = CreateButton(bgObj.transform,
            hasSave ? "CONTINUAR RUN GUARDADA" : "SIN PARTIDA GUARDADA",
            new Vector2(0f, -8f), new Vector2(380f, 52f),
            hasSave ? new Color(0.25f, 0.48f, 0.82f, 1f) : new Color(0.3f, 0.3f, 0.35f, 1f),
            () =>
            {
                if (GameManager.Instance != null && GameManager.Instance.LoadRun())
                {
                    GameManager.Instance.LoadSceneSafe(GameManager.BuildSceneName, GameManager.CombatSceneName);
                }
            });
        continueBtn.interactable = hasSave;

        // Botón Combate Directo (Atajo de prueba rápida)
        CreateButton(bgObj.transform, "COMBATE RÁPIDO", new Vector2(0f, -65f), new Vector2(380f, 48f), new Color(0.55f, 0.38f, 0.72f, 1f), () =>
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.PrepareQuickCombat();
                GameManager.Instance.LoadSceneSafe(GameManager.CombatSceneName, GameManager.CombatSceneName);
            }
        });

        // Botón Tutorial (Cómo Jugar)
        CreateButton(bgObj.transform, "TUTORIAL (CÓMO JUGAR)", new Vector2(0f, -121f), new Vector2(380f, 48f), new Color(0.18f, 0.58f, 0.52f, 1f), () =>
        {
            ShowTutorialModal();
        });

        // Botón Opciones
        CreateButton(bgObj.transform, "OPCIONES", new Vector2(0f, -177f), new Vector2(380f, 48f), new Color(0.24f, 0.48f, 0.65f, 1f), () =>
        {
            ShowOptionsModal();
        });

        // Botón Créditos
        CreateButton(bgObj.transform, "CRÉDITOS", new Vector2(0f, -233f), new Vector2(380f, 48f), new Color(0.85f, 0.65f, 0.18f, 1f), () =>
        {
            ShowCreditsModal();
        });

        // Botón Salir
        CreateButton(bgObj.transform, "SALIR DEL JUEGO", new Vector2(0f, -289f), new Vector2(380f, 48f), new Color(0.68f, 0.24f, 0.24f, 1f), () =>
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        });

        // Mostrar Epílogo del GDD si venimos de terminar una Run (Victoria o Permadeath)
        if (GameManager.Instance != null && GameManager.Instance.ShowEpilogueOnMenu)
        {
            GameManager.Instance.ShowEpilogueOnMenu = false;
            ShowEpilogueModal(GameManager.Instance.LastRunEndedInVictory);
        }
    }

    private void ShowEpilogueModal(bool victory)
    {
        epiloguePanel = new GameObject("EpilogueModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        epiloguePanel.transform.SetParent(menuCanvas.transform, false);
        RectTransform rt = epiloguePanel.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        epiloguePanel.GetComponent<Image>().color = new Color(0.04f, 0.03f, 0.07f, 0.96f);

        string title = victory
            ? "<color=#66FF66><b>EPÍLOGO DE VICTORIA — BANCARROTA DEL CASINO</b></color>"
            : "<color=#FF5555><b>EPÍLOGO DE DERROTA — ALMA ENGRANADA</b></color>";

        string body = victory
            ? "Tras derrotar al Rey Goblin Brujo y llevar su Casino-Mazmorra a la bancarrota,\n" +
              "Kael recupera su alma y emerge finalmente a la superficie con su libertad.\n\n" +
              "Sin embargo, mientras observa los dados brillar en su mano, queda la duda:\n" +
              "¿Habrá aprendido la lección, o su sed de adrenalina lo llevará a buscar apuestas aún mayores?"
            : "Las fuerzas de Kael se agotan en las profundidades del Casino-Mazmorra.\n" +
              "El Rey Goblin Brujo reclama definitivamente su deuda.\n\n" +
              "El alma de Kael se transforma en una pieza más de la maquinaria del casino para toda la eternidad,\n" +
              "esperando al próximo temerario que se atreva a desafiar a la ruleta.";

        CreateText(epiloguePanel.transform, title, new Vector2(0f, 170f), new Vector2(1000f, 70f), 34f, Color.white);
        CreateText(epiloguePanel.transform, body, new Vector2(0f, 20f), new Vector2(980f, 220f), 22f, new Color(0.92f, 0.92f, 0.92f, 1f));

        CreateButton(epiloguePanel.transform, "Volver al Menú Principal", new Vector2(0f, -160f), new Vector2(340f, 60f), new Color(0.3f, 0.55f, 0.8f, 1f), () =>
        {
            Destroy(epiloguePanel);
        });
    }

    private void ShowCreditsModal()
    {
        if (creditsPanel != null)
        {
            Destroy(creditsPanel);
        }
        if (optionsPanel != null)
        {
            Destroy(optionsPanel);
            optionsPanel = null;
        }
        if (tutorialPanel != null)
        {
            Destroy(tutorialPanel);
            tutorialPanel = null;
        }

        creditsPanel = new GameObject("CreditsModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        creditsPanel.transform.SetParent(menuCanvas.transform, false);
        RectTransform rt = creditsPanel.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        creditsPanel.GetComponent<Image>().color = new Color(0.04f, 0.03f, 0.07f, 0.96f);

        // Tarjeta central de créditos
        GameObject cardObj = new GameObject("CreditsCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        cardObj.transform.SetParent(creditsPanel.transform, false);
        RectTransform cardRt = cardObj.GetComponent<RectTransform>();
        cardRt.sizeDelta = new Vector2(760f, 420f);
        cardRt.anchoredPosition = Vector2.zero;
        cardObj.GetComponent<Image>().color = new Color(0.12f, 0.09f, 0.18f, 1f);

        // Título y Subtítulo
        CreateText(cardObj.transform, "<color=#FFD700><b>CRÉDITOS</b></color>", new Vector2(0f, 140f), new Vector2(700f, 50f), 36f, Color.white);
        CreateText(cardObj.transform, "<i>LudoGoblin</i>", new Vector2(0f, 95f), new Vector2(700f, 30f), 18f, new Color(0.8f, 0.7f, 0.95f, 1f));

        // Nombres solicitados
        string creditsText =
            "<size=22><b>Creado por:</b></size>\n\n" +
            "<size=24><color=#66FF99>Vicenç Martín de Vidales \nJuan Pablo Gómez \nJordi Puig</color></size>";
        CreateText(cardObj.transform, creditsText, new Vector2(0f, 0f), new Vector2(700f, 130f), 22f, Color.white);

        // Botón Volver
        CreateButton(cardObj.transform, "VOLVER", new Vector2(0f, -145f), new Vector2(260f, 52f), new Color(0.3f, 0.55f, 0.8f, 1f), () =>
        {
            if (creditsPanel != null)
            {
                Destroy(creditsPanel);
                creditsPanel = null;
            }
        });
    }

    private void ShowTutorialModal()
    {
        isWaitingForKeyRebind = false;
        if (tutorialPanel != null)
        {
            Destroy(tutorialPanel);
            tutorialPanel = null;
        }
        if (optionsPanel != null)
        {
            Destroy(optionsPanel);
            optionsPanel = null;
        }
        if (creditsPanel != null)
        {
            Destroy(creditsPanel);
            creditsPanel = null;
        }

        tutorialTabButtons.Clear();

        tutorialPanel = new GameObject("TutorialModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        tutorialPanel.transform.SetParent(menuCanvas.transform, false);
        RectTransform rt = tutorialPanel.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        tutorialPanel.GetComponent<Image>().color = new Color(0.04f, 0.03f, 0.07f, 0.96f);

        // Tarjeta principal del Tutorial
        GameObject cardObj = new GameObject("TutorialCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        cardObj.transform.SetParent(tutorialPanel.transform, false);
        RectTransform cardRt = cardObj.GetComponent<RectTransform>();
        cardRt.sizeDelta = new Vector2(1440f, 820f);
        cardRt.anchoredPosition = Vector2.zero;
        cardObj.GetComponent<Image>().color = new Color(0.12f, 0.09f, 0.18f, 1f);

        Outline cardOutline = cardObj.GetComponent<Outline>();
        cardOutline.effectColor = new Color(0.88f, 0.72f, 0.25f, 0.65f);
        cardOutline.effectDistance = new Vector2(2f, -2f);

        // Cabecera
        CreateText(cardObj.transform, "<color=#FFD700><b>TUTORIAL — CÓMO JUGAR A LUDOGOBLIN</b></color>",
            new Vector2(0f, 358f), new Vector2(1280f, 44f), 32f, Color.white);
        CreateText(cardObj.transform, "<i>Domina la Ruleta Mágica, los Dados de Poder y conquista los 3 Pisos del Casino-Mazmorra</i>",
            new Vector2(0f, 320f), new Vector2(1280f, 28f), 17.5f, new Color(0.80f, 0.72f, 0.96f, 1f));

        // Pestañas de capítulos (5 secciones interactivas)
        string[] tabTitles = new string[]
        {
            "1. Turno y Ruleta",
            "2. Dados y Sinergias",
            "3. Combate y Estados",
            "4. Mapa (3 Pisos)",
            "5. Controles"
        };

        for (int i = 0; i < TotalTutorialPages; i++)
        {
            int pageIdx = i;
            float tabX = -552f + (i * 276f);
            Button tabBtn = CreateButton(cardObj.transform, tabTitles[i], new Vector2(tabX, 262f), new Vector2(262f, 44f),
                new Color(0.22f, 0.19f, 0.32f, 1f), () =>
                {
                    SetTutorialPage(pageIdx);
                });
            TextMeshProUGUI tabTmp = tabBtn.GetComponentInChildren<TextMeshProUGUI>();
            if (tabTmp != null) tabTmp.fontSize = 17.5f;
            tutorialTabButtons.Add(tabBtn);
        }

        // Contenedor central donde se dibujan las 3 tarjetas explicativas de cada página
        GameObject pageBoard = new GameObject("TutorialPageBoard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        pageBoard.transform.SetParent(cardObj.transform, false);
        RectTransform boardRt = pageBoard.GetComponent<RectTransform>();
        boardRt.anchoredPosition = new Vector2(0f, -16f);
        boardRt.sizeDelta = new Vector2(1366f, 466f);
        pageBoard.GetComponent<Image>().color = new Color(0.08f, 0.06f, 0.13f, 0.92f);
        tutorialPageContainer = pageBoard.transform;

        // Barra inferior de navegación
        tutorialPrevBtn = CreateButton(cardObj.transform, "<< Anterior", new Vector2(-455f, -335f), new Vector2(210f, 48f),
            new Color(0.26f, 0.34f, 0.48f, 1f), () =>
            {
                if (currentTutorialPage > 0) SetTutorialPage(currentTutorialPage - 1);
            });

        tutorialPageIndicatorText = CreateText(cardObj.transform, "Página 1 / 5", new Vector2(-215f, -335f), new Vector2(220f, 44f),
            19f, new Color(1f, 0.88f, 0.35f, 1f));

        tutorialNextBtn = CreateButton(cardObj.transform, "Siguiente >>", new Vector2(25f, -335f), new Vector2(210f, 48f),
            new Color(0.26f, 0.34f, 0.48f, 1f), () =>
            {
                if (currentTutorialPage < TotalTutorialPages - 1) SetTutorialPage(currentTutorialPage + 1);
            });

        CreateButton(cardObj.transform, "VOLVER AL MENÚ", new Vector2(455f, -335f), new Vector2(290f, 50f),
            new Color(0.22f, 0.62f, 0.36f, 1f), () =>
            {
                if (tutorialPanel != null)
                {
                    Destroy(tutorialPanel);
                    tutorialPanel = null;
                }
            });

        SetTutorialPage(0);
    }

    private void SetTutorialPage(int pageIndex)
    {
        currentTutorialPage = Mathf.Clamp(pageIndex, 0, TotalTutorialPages - 1);

        if (tutorialPageIndicatorText != null)
        {
            tutorialPageIndicatorText.text = $"<b>Página {currentTutorialPage + 1} / {TotalTutorialPages}</b>";
        }

        if (tutorialPrevBtn != null) tutorialPrevBtn.interactable = currentTutorialPage > 0;
        if (tutorialNextBtn != null) tutorialNextBtn.interactable = currentTutorialPage < TotalTutorialPages - 1;

        for (int i = 0; i < tutorialTabButtons.Count; i++)
        {
            Button btn = tutorialTabButtons[i];
            if (btn == null || !btn.TryGetComponent(out Image img)) continue;
            img.color = (i == currentTutorialPage)
                ? new Color(0.18f, 0.58f, 0.52f, 1f)
                : new Color(0.22f, 0.19f, 0.32f, 1f);
        }

        if (tutorialPageContainer == null) return;
        foreach (Transform child in tutorialPageContainer)
        {
            Destroy(child.gameObject);
        }

        switch (currentTutorialPage)
        {
            case 0:
                BuildTutorialPage1_TurnAndRoulette();
                break;
            case 1:
                BuildTutorialPage2_DiceAndSynergies();
                break;
            case 2:
                BuildTutorialPage3_CombatAndStatuses();
                break;
            case 3:
                BuildTutorialPage4_MapAndProgression();
                break;
            case 4:
                BuildTutorialPage5_Controls();
                break;
        }
    }

    private void BuildTutorialPage1_TurnAndRoulette()
    {
        CreateTutorialCard(
            -454f,
            AbilityIconFactory.GetEventDiceIcon(),
            new Color(0.32f, 0.20f, 0.46f, 1f),
            "<color=#FFE066>1. Gira la Ruleta (x2 / Turno)</color>",
            "• Tu <b>Ruleta Mágica</b> contiene tus habilidades equipadas (de 4 a 10 segmentos).\n\n" +
            "• En cada turno dispones de <b>2 giros base de ruleta</b> y puedes <b>ejecutar hasta 2 habilidades</b>.\n\n" +
            "• Tras activar tu 1ª habilidad (o si prefieres cambiarla antes de usarla), vuelve a girar la ruleta para desbloquear tu 2ª jugada.");

        CreateTutorialCard(
            0f,
            AbilityIconFactory.GetDefaultIcon(),
            new Color(0.18f, 0.34f, 0.48f, 1f),
            "<color=#88EEFF>2. Única Tirada del Dadopool</color>",
            "• Al realizar el primer giro del turno se lanzan tus dados en la mesa inferior (<b>Dadopool</b>).\n\n" +
            "• <b>Los dados solo se lanzan 1 vez por turno</b>: el segundo giro de ruleta no vuelve a tirar los dados.\n\n" +
            "• Los <b>dados que uses</b> para ejecutar una habilidad <b>se borran del Dadopool</b>, quedando solo los restantes para tu 2ª habilidad.");

        CreateTutorialCard(
            454f,
            AbilityIconFactory.GetIntentDefendIcon(),
            new Color(0.18f, 0.40f, 0.30f, 1f),
            "<color=#77FF99>3. Fin de Turno y Respuesta</color>",
            "• Cuando hayas completado tus 2 jugadas (o decidas reservar recursos), pulsa <b>Finalizar Turno</b>.\n\n" +
            "• Ciertas reliquias te otorgan <b>Escudo u Oro extra</b> por cada dado que hayas dejado sin usar en la mesa.\n\n" +
            "• A continuación, el enemigo ejecutará exactamente la acción que anunciaba su <b>Intención</b>.");
    }

    private void BuildTutorialPage2_DiceAndSynergies()
    {
        CreateTutorialCard(
            -454f,
            AbilityIconFactory.GetDefaultIcon(),
            new Color(0.38f, 0.24f, 0.24f, 1f),
            "<color=#FFB870>Requisitos de Activación</color>",
            "• Cada habilidad exige cumplir una condición matemática con 1, 2 o 3 dados:\n" +
            "  - <b>Suma >= X</b> o <b>Suma <= X</b>.\n" +
            "  - <b>Dado exacto = X</b> o <b>Suma exacta = X</b>.\n" +
            "  - <b>Suma PAR / IMPAR</b> o <b>Pareja</b> de dados iguales.\n\n" +
            "• Si colocas una combinación imposible de completar, los dados regresan a tu mesa sin perderse.");

        CreateTutorialCard(
            0f,
            AbilityIconFactory.GetIntentAttackStatusIcon(),
            new Color(0.22f, 0.36f, 0.34f, 1f),
            "<color=#66FFAA>Dados Consumibles Especiales</color>",
            "• Abajo a la izquierda tienes tu cinturón de <b>Dados Consumibles</b> (Hierro <i>d6/d20</i>, Curación y Veneno <i>d12</i>).\n\n" +
            "• Haz clic sobre uno en tu turno para invocar ese dado extra en el Dadopool.\n\n" +
            "• Al usarlo en una habilidad, aporta su número al requisito <b>y además</b> activa su efecto especial (Armadura, Cura o Veneno).");

        CreateTutorialCard(
            454f,
            AbilityIconFactory.GetIntentBuffIcon(),
            new Color(0.34f, 0.26f, 0.44f, 1f),
            "<color=#DDA0FF>Previsualización y Sinergias</color>",
            "• La ranura central calcula <b>en vivo</b> el daño total (en <color=#55FF66>verde</color> si está bonificado por reliquias, escudo o estados).\n\n" +
            "• Si aparece el aviso <color=#FF9977><b>[!]</b></color>, tus dados actuales no bastan: invoca un consumible o usa tu 2º giro.\n\n" +
            "• Combina tus 2 jugadas: ej. gana Escudo o aplica Veneno en la 1ª y remata con habilidades escalables en la 2ª.");
    }

    private void BuildTutorialPage3_CombatAndStatuses()
    {
        CreateTutorialCard(
            -454f,
            AbilityIconFactory.GetIntentBuffIcon(),
            new Color(0.38f, 0.28f, 0.16f, 1f),
            "<color=#FFE066>Intención Anticipada</color>",
            "• Debajo de la barra de salud del enemigo verás siempre su próxima <b>Intención</b>:\n" +
            "  - <b>Espada:</b> atacará por esa cantidad exacta de daño.\n" +
            "  - <b>Escudo:</b> ganará bloqueo defensivo.\n" +
            "  - <b>Calavera / Daga:</b> aplicará Veneno o estados negativos.\n\n" +
            "• Pasa el ratón sobre la intención para ver el desglose completo.");

        CreateTutorialCard(
            0f,
            AbilityIconFactory.GetIntentDefendIcon(),
            new Color(0.16f, 0.32f, 0.48f, 1f),
            "<color=#88DDFF>Salud (HP) y Escudo</color>",
            "• <b>Escudo:</b> absorbe el daño de los ataques enemigos antes de restarte vida. El escudo es temporal y dura hasta el inicio de tu siguiente turno.\n\n" +
            "• <b>Salud (HP):</b> se mantiene entre combates durante toda la run. Recupérala con habilidades de curación, robo de vida, reliquias, eventos o en la Tienda.");

        CreateTutorialCard(
            454f,
            AbilityIconFactory.GetIntentStatusIcon(),
            new Color(0.28f, 0.36f, 0.20f, 1f),
            "<color=#88FF88>Estados Alterados</color>",
            "• <color=#66FF66><b>Veneno:</b></color> inflige daño directo al inicio del turno (ignora Escudo) y se reduce en 1.\n\n" +
            "• <color=#FF9933><b>Vulnerabilidad:</b></color> la unidad recibe un <b>+50%</b> de daño de ataques.\n\n" +
            "• <color=#CCCCCC><b>Debilidad:</b></color> reduce el daño de ataques (<b>-25%</b> en Kael, <b>-50%</b> en enemigos).\n\n" +
            "• <color=#FFFF66><b>Aturdir:</b></color> el enemigo pierde su turno.");
    }

    private void BuildTutorialPage4_MapAndProgression()
    {
        CreateTutorialCard(
            -454f,
            AbilityIconFactory.GetIntentBuffIcon(),
            new Color(0.44f, 0.18f, 0.22f, 1f),
            "<color=#FF8888>Mapa de 3 Pisos y Jefes</color>",
            "• El Casino-Mazmorra se divide en <b>3 Pisos</b>:\n" +
            "  1. <i>Salones Bajos</i>\n" +
            "  2. <i>Bóvedas VIP</i>\n" +
            "  3. <i>Trono del Rey Goblin</i>\n\n" +
            "• Elige tu ruta sala a sala. <b>Al vencer al Jefe de un piso avanzas al siguiente Piso</b>; derrota al Rey Goblin Brujo en el Piso 3 para ganar.");

        CreateTutorialCard(
            0f,
            AbilityIconFactory.GetEventDiceIcon(),
            new Color(0.18f, 0.40f, 0.30f, 1f),
            "<color=#77FFAA>Tienda, Forja (+) y Reliquias</color>",
            "• Tras cada victoria ganas <b>Oro</b> y puedes añadir <b>1 nueva habilidad</b> a tu ruleta/inventario o mejorar una actual a versión <b>+</b>.\n\n" +
            "• En las salas de <b>Tienda</b> puedes comprar dados consumibles, reliquias, curarte, <b>forjar mejoras (+)</b> o eliminar habilidades básicas.\n\n" +
            "• Los <b>Élites</b> y <b>Jefes</b> otorgan poderosas <b>Reliquias</b> pasivas.");

        CreateTutorialCard(
            454f,
            AbilityIconFactory.GetIntentStatusIcon(),
            new Color(0.32f, 0.22f, 0.46f, 1f),
            "<color=#DDA0FF>Eventos (?) y Permadeath</color>",
            "• <b>Eventos de Casino (?):</b> salas especiales donde podrás arriesgar Oro o Vida tirando <b>1d6</b> para ganar reliquias, mejoras o dados maestros.\n\n" +
            "• <b>Guardado Automático:</b> tu progreso se guarda sala a sala para continuar cuando quieras.\n\n" +
            "• <b>Muerte Permanente:</b> si tu HP cae a 0, pierdes la run actual.");
    }

    private void BuildTutorialPage5_Controls()
    {
        string spinKey = KeybindManager.GetFormattedKey(CombatKeyAction.SpinRoulette);
        string endKey = KeybindManager.GetFormattedKey(CombatKeyAction.EndTurn);
        string d1Key = KeybindManager.GetFormattedKey(CombatKeyAction.Dice1);
        string d9Key = KeybindManager.GetFormattedKey(CombatKeyAction.Dice9);

        CreateTutorialCard(
            -454f,
            AbilityIconFactory.GetEventDiceIcon(),
            new Color(0.20f, 0.34f, 0.48f, 1f),
            "<color=#88EEFF>Controles con Ratón</color>",
            "• <b>Clic en la Ruleta:</b> inicia el giro para seleccionar habilidad.\n\n" +
            "• <b>Arrastrar y Soltar (Drag & Drop):</b> arrastra los dados desde el Dadopool hasta la ranura central de habilidad.\n\n" +
            "• <b>Clic en Cinturón / Botones:</b> usa dados consumibles o finaliza turno.\n\n" +
            "• <b>Cursor encima (Hover):</b> muestra información detallada.");

        CreateTutorialCard(
            0f,
            AbilityIconFactory.GetDefaultIcon(),
            new Color(0.22f, 0.42f, 0.28f, 1f),
            "<color=#77FF99>Atajos de Teclado Activos</color>",
            $"• <b>Girar Ruleta:</b> pulsa <color=#FFE066><b>[{spinKey}]</b></color>.\n\n" +
            $"• <b>Usar Dados (Izquierda a Derecha):</b> pulsa <color=#FFE066><b>[{d1Key}]</b></color> a <color=#FFE066><b>[{d9Key}]</b></color> para aplicar cada dado del Dadopool directamente a la habilidad.\n\n" +
            $"• <b>Terminar Turno:</b> pulsa <color=#FFE066><b>[{endKey}]</b></color>.\n\n" +
            "• <b>Menú de Pausa:</b> pulsa <color=#FFE066><b>[ESC]</b></color>.");

        CreateTutorialCard(
            454f,
            AbilityIconFactory.GetIntentStunIcon(),
            new Color(0.38f, 0.26f, 0.44f, 1f),
            "<color=#FFE066>Personalización de Teclas</color>",
            "• En cada dado de la mesa verás una etiqueta rápida (<b>[1]</b>, <b>[2]</b>...) ordenada de izquierda a derecha que se actualiza automáticamente.\n\n" +
            "• Puedes cambiar cualquiera de estas teclas cuando quieras entrando en <b>Menú Principal > Opciones > sección «Teclado»</b>.");
    }

    private void CreateTutorialCard(float xPos, Sprite iconSprite, Color headerColor, string titleRichText, string bodyRichText)
    {
        if (tutorialPageContainer == null) return;

        GameObject card = new GameObject("TutorialInfoCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Outline));
        card.transform.SetParent(tutorialPageContainer, false);
        RectTransform cardRt = card.GetComponent<RectTransform>();
        cardRt.anchoredPosition = new Vector2(xPos, 0f);
        cardRt.sizeDelta = new Vector2(430f, 434f);
        card.GetComponent<Image>().color = new Color(0.15f, 0.12f, 0.23f, 0.98f);

        Outline outline = card.GetComponent<Outline>();
        outline.effectColor = new Color(headerColor.r + 0.2f, headerColor.g + 0.2f, headerColor.b + 0.2f, 0.55f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);

        // Franja superior del título de la tarjeta
        GameObject headerBar = new GameObject("HeaderBar", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        headerBar.transform.SetParent(card.transform, false);
        RectTransform hbRt = headerBar.GetComponent<RectTransform>();
        hbRt.anchoredPosition = new Vector2(0f, 181f);
        hbRt.sizeDelta = new Vector2(430f, 72f);
        headerBar.GetComponent<Image>().color = headerColor;

        if (iconSprite != null)
        {
            GameObject iconObj = new GameObject("CardIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconObj.transform.SetParent(headerBar.transform, false);
            RectTransform iconRt = iconObj.GetComponent<RectTransform>();
            iconRt.anchoredPosition = new Vector2(-172f, 0f);
            iconRt.sizeDelta = new Vector2(46f, 46f);
            Image iconImg = iconObj.GetComponent<Image>();
            iconImg.sprite = iconSprite;
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;
        }

        TextMeshProUGUI titleTmp = CreateText(headerBar.transform, $"<b>{titleRichText}</b>",
            new Vector2(24f, 0f), new Vector2(332f, 60f), 19.5f, Color.white, TextAlignmentOptions.MidlineLeft);
        titleTmp.textWrappingMode = TextWrappingModes.Normal;

        TextMeshProUGUI bodyTmp = CreateText(card.transform, bodyRichText,
            new Vector2(0f, -34f), new Vector2(390f, 330f), 17f, new Color(0.92f, 0.92f, 0.96f, 1f), TextAlignmentOptions.TopLeft);
        bodyTmp.textWrappingMode = TextWrappingModes.Normal;
    }

    private void ShowOptionsModal()
    {
        isWaitingForKeyRebind = false;
        keybindButtons.Clear();
        keybindButtonLabels.Clear();

        if (optionsPanel != null)
        {
            Destroy(optionsPanel);
        }
        if (creditsPanel != null)
        {
            Destroy(creditsPanel);
            creditsPanel = null;
        }
        if (tutorialPanel != null)
        {
            Destroy(tutorialPanel);
            tutorialPanel = null;
        }

        optionsPanel = new GameObject("OptionsModal", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        optionsPanel.transform.SetParent(menuCanvas.transform, false);
        RectTransform rt = optionsPanel.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        optionsPanel.GetComponent<Image>().color = new Color(0.04f, 0.03f, 0.07f, 0.96f);

        // Tarjeta central del modal (2 columnas: Audio/Pantalla a la izquierda, Teclado a la derecha)
        GameObject cardObj = new GameObject("OptionsCard", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        cardObj.transform.SetParent(optionsPanel.transform, false);
        RectTransform cardRt = cardObj.GetComponent<RectTransform>();
        cardRt.sizeDelta = new Vector2(1420f, 800f);
        cardRt.anchoredPosition = Vector2.zero;
        cardObj.GetComponent<Image>().color = new Color(0.12f, 0.09f, 0.18f, 1f);

        // Cabecera
        CreateText(cardObj.transform, "<color=#FFD700><b>AJUSTES Y OPCIONES</b></color>", new Vector2(0f, 345f), new Vector2(900f, 45f), 32f, Color.white);
        CreateText(cardObj.transform, "<i>Configuración de Audio, Pantalla, Resolución y Teclado</i>", new Vector2(0f, 308f), new Vector2(900f, 26f), 17f, new Color(0.78f, 0.68f, 0.95f, 1f));

        // Separador vertical entre columnas
        GameObject dividerObj = new GameObject("ColumnDivider", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        dividerObj.transform.SetParent(cardObj.transform, false);
        RectTransform divRt = dividerObj.GetComponent<RectTransform>();
        divRt.anchoredPosition = new Vector2(0f, 10f);
        divRt.sizeDelta = new Vector2(2f, 520f);
        dividerObj.GetComponent<Image>().color = new Color(0.45f, 0.36f, 0.62f, 0.45f);

        // ----------------------------------------------------
        // COLUMNA IZQUIERDA — SECCIÓN 1: AUDIO (Master, Música, SFX)
        // ----------------------------------------------------
        const float leftColX = -355f;
        CreateText(cardObj.transform, "<color=#88EEFF><b>VOLUMEN DE AUDIO</b></color>", new Vector2(leftColX, 250f), new Vector2(620f, 28f), 20f, Color.white);

        float currentMaster = AudioManager.Instance != null ? AudioManager.Instance.masterVolume : PlayerPrefs.GetFloat("Settings_MasterVolume", 1f);
        float currentMusic = AudioManager.Instance != null ? AudioManager.Instance.musicVolume : PlayerPrefs.GetFloat("Settings_MusicVolume", 0.75f);
        float currentSfx = AudioManager.Instance != null ? AudioManager.Instance.sfxVolume : PlayerPrefs.GetFloat("Settings_SfxVolume", 1f);

        CreateVolumeRow(cardObj.transform, "Volumen General", 195f, currentMaster, (val) =>
        {
            if (AudioManager.Instance != null) AudioManager.Instance.SetMasterVolume(val);
            else PlayerPrefs.SetFloat("Settings_MasterVolume", val);
        });

        CreateVolumeRow(cardObj.transform, "Música", 145f, currentMusic, (val) =>
        {
            if (AudioManager.Instance != null) AudioManager.Instance.SetMusicVolume(val);
            else PlayerPrefs.SetFloat("Settings_MusicVolume", val);
        });

        CreateVolumeRow(cardObj.transform, "Efectos (SFX)", 95f, currentSfx, (val) =>
        {
            if (AudioManager.Instance != null) AudioManager.Instance.SetSfxVolume(val);
            else PlayerPrefs.SetFloat("Settings_SfxVolume", val);
        });

        // ----------------------------------------------------
        // COLUMNA IZQUIERDA — SECCIÓN 2: PANTALLA Y RESOLUCIÓN
        // ----------------------------------------------------
        CreateText(cardObj.transform, "<color=#88EEFF><b>PANTALLA Y RESOLUCIÓN</b></color>", new Vector2(leftColX, 25f), new Vector2(620f, 28f), 20f, Color.white);

        List<Vector2Int> resList = GetSupportedResolutions();
        int activeWidth = PlayerPrefs.GetInt("Settings_ScreenWidth", Screen.width);
        int activeHeight = PlayerPrefs.GetInt("Settings_ScreenHeight", Screen.height);
        int currentResIndex = resList.FindIndex(r => r.x == activeWidth && r.y == activeHeight);
        if (currentResIndex < 0) currentResIndex = 0;

        CreateText(cardObj.transform, "Resolución:", new Vector2(-565f, -30f), new Vector2(180f, 35f), 18.5f, Color.white, TextAlignmentOptions.MidlineRight);

        GameObject resDisplayObj = new GameObject("ResDisplay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        resDisplayObj.transform.SetParent(cardObj.transform, false);
        RectTransform resDisplayRt = resDisplayObj.GetComponent<RectTransform>();
        resDisplayRt.anchoredPosition = new Vector2(-260f, -30f);
        resDisplayRt.sizeDelta = new Vector2(210f, 38f);
        resDisplayObj.GetComponent<Image>().color = new Color(0.20f, 0.16f, 0.28f, 1f);

        TextMeshProUGUI resText = CreateText(resDisplayObj.transform, $"{resList[currentResIndex].x} x {resList[currentResIndex].y}", Vector2.zero, new Vector2(210f, 38f), 18.5f, new Color(1f, 0.88f, 0.3f, 1f));

        FullScreenMode activeMode = (FullScreenMode)PlayerPrefs.GetInt("Settings_ScreenMode", (int)Screen.fullScreenMode);

        CreateButton(cardObj.transform, "<", new Vector2(-415f, -30f), new Vector2(64f, 38f), new Color(0.26f, 0.34f, 0.48f, 1f), () =>
        {
            currentResIndex = (currentResIndex + 1) % resList.Count;
            Vector2Int chosen = resList[currentResIndex];
            resText.text = $"{chosen.x} x {chosen.y}";
            ApplyAndSaveScreenSettings(chosen.x, chosen.y, activeMode);
        });

        CreateButton(cardObj.transform, ">", new Vector2(-105f, -30f), new Vector2(64f, 38f), new Color(0.26f, 0.34f, 0.48f, 1f), () =>
        {
            currentResIndex = (currentResIndex - 1 + resList.Count) % resList.Count;
            Vector2Int chosen = resList[currentResIndex];
            resText.text = $"{chosen.x} x {chosen.y}";
            ApplyAndSaveScreenSettings(chosen.x, chosen.y, activeMode);
        });

        // Tipo de Pantalla (Completa, Sin Bordes, Ventana)
        CreateText(cardObj.transform, "Tipo de Pantalla:", new Vector2(leftColX, -92f), new Vector2(540f, 30f), 18.5f, Color.white);

        Button btnFullscreen = null;
        Button btnBorderless = null;
        Button btnWindowed = null;

        System.Action updateModeButtons = () =>
        {
            Color activeColor = new Color(0.18f, 0.62f, 0.35f, 1f);
            Color inactiveColor = new Color(0.24f, 0.21f, 0.32f, 1f);

            if (btnFullscreen != null) btnFullscreen.GetComponent<Image>().color = (activeMode == FullScreenMode.ExclusiveFullScreen) ? activeColor : inactiveColor;
            if (btnBorderless != null) btnBorderless.GetComponent<Image>().color = (activeMode == FullScreenMode.FullScreenWindow) ? activeColor : inactiveColor;
            if (btnWindowed != null) btnWindowed.GetComponent<Image>().color = (activeMode == FullScreenMode.Windowed) ? activeColor : inactiveColor;
        };

        btnFullscreen = CreateButton(cardObj.transform, "Pantalla Completa", new Vector2(-535f, -142f), new Vector2(172f, 42f), Color.white, () =>
        {
            activeMode = FullScreenMode.ExclusiveFullScreen;
            Vector2Int chosen = resList[currentResIndex];
            ApplyAndSaveScreenSettings(chosen.x, chosen.y, activeMode);
            updateModeButtons();
        });

        btnBorderless = CreateButton(cardObj.transform, "Sin Bordes", new Vector2(-355f, -142f), new Vector2(172f, 42f), Color.white, () =>
        {
            activeMode = FullScreenMode.FullScreenWindow;
            Vector2Int chosen = resList[currentResIndex];
            ApplyAndSaveScreenSettings(chosen.x, chosen.y, activeMode);
            updateModeButtons();
        });

        btnWindowed = CreateButton(cardObj.transform, "Modo Ventana", new Vector2(-175f, -142f), new Vector2(172f, 42f), Color.white, () =>
        {
            activeMode = FullScreenMode.Windowed;
            Vector2Int chosen = resList[currentResIndex];
            ApplyAndSaveScreenSettings(chosen.x, chosen.y, activeMode);
            updateModeButtons();
        });

        updateModeButtons();

        // ----------------------------------------------------
        // COLUMNA DERECHA — SECCIÓN 3: TECLADO (Reasignación de Controles)
        // ----------------------------------------------------
        const float rightColX = 355f;
        CreateText(cardObj.transform, "<color=#88EEFF><b>TECLADO</b></color>", new Vector2(rightColX, 250f), new Vector2(620f, 28f), 20f, Color.white);
        rebindHintText = CreateText(cardObj.transform,
            "Haz clic en una acción para cambiar su tecla (Esc cancela)",
            new Vector2(rightColX, 214f), new Vector2(630f, 30f), 16f, new Color(0.85f, 0.85f, 0.94f, 1f));

        CreateText(cardObj.transform, "Girar Ruleta:", new Vector2(185f, 162f), new Vector2(220f, 36f), 18.5f, Color.white, TextAlignmentOptions.MidlineRight);
        CreateKeybindButton(cardObj.transform, CombatKeyAction.SpinRoulette, new Vector2(435f, 162f), new Vector2(230f, 40f), includeActionPrefix: false);

        CreateText(cardObj.transform, "Terminar Turno:", new Vector2(185f, 112f), new Vector2(220f, 36f), 18.5f, Color.white, TextAlignmentOptions.MidlineRight);
        CreateKeybindButton(cardObj.transform, CombatKeyAction.EndTurn, new Vector2(435f, 112f), new Vector2(230f, 40f), includeActionPrefix: false);

        CreateText(cardObj.transform, "<b>Dados del Dadopool (orden Izquierda a Derecha):</b>",
            new Vector2(rightColX, 58f), new Vector2(620f, 30f), 17f, new Color(0.92f, 0.88f, 1f, 1f));

        for (int i = 0; i < KeybindManager.MaxDiceHotkeys; i++)
        {
            int col = i % 3;
            int row = i / 3;
            float bx = 155f + (col * 200f);
            float by = 8f - (row * 52f);
            CombatKeyAction diceAction = KeybindManager.GetDiceAction(i);
            CreateKeybindButton(cardObj.transform, diceAction, new Vector2(bx, by), new Vector2(188f, 42f), includeActionPrefix: true);
        }

        CreateButton(cardObj.transform, "Restablecer Teclas por Defecto", new Vector2(rightColX, -168f), new Vector2(340f, 42f), new Color(0.38f, 0.28f, 0.48f, 1f), () =>
        {
            isWaitingForKeyRebind = false;
            KeybindManager.ResetToDefaults();
            RefreshKeybindButtonsUI();
        });

        RefreshKeybindButtonsUI();

        // ----------------------------------------------------
        // BOTÓN CERRAR / VOLVER
        // ----------------------------------------------------
        CreateButton(cardObj.transform, "GUARDAR Y VOLVER", new Vector2(0f, -325f), new Vector2(320f, 54f), new Color(0.3f, 0.55f, 0.8f, 1f), () =>
        {
            isWaitingForKeyRebind = false;
            PlayerPrefs.Save();
            if (optionsPanel != null)
            {
                Destroy(optionsPanel);
                optionsPanel = null;
            }
        });
    }

    private void CreateKeybindButton(Transform parent, CombatKeyAction action, Vector2 pos, Vector2 size, bool includeActionPrefix)
    {
        Button btn = CreateButton(parent, "", pos, size, new Color(0.22f, 0.19f, 0.32f, 1f), () =>
        {
            StartListeningForKeybind(action);
        });

        TextMeshProUGUI label = btn.GetComponentInChildren<TextMeshProUGUI>();
        if (label != null)
        {
            label.fontSize = includeActionPrefix ? 16.5f : 18f;
        }

        keybindButtons[action] = btn;
        keybindButtonLabels[action] = label;
    }

    private void StartListeningForKeybind(CombatKeyAction action)
    {
        pendingRebindAction = action;
        isWaitingForKeyRebind = true;
        rebindListenStartFrame = Time.frameCount;
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
        RefreshKeybindButtonsUI();
    }

    private void RefreshKeybindButtonsUI()
    {
        if (rebindHintText != null)
        {
            rebindHintText.text = isWaitingForKeyRebind
                ? $"<color=#FFE066><b>Pulsa la nueva tecla para «{KeybindManager.GetActionLabel(pendingRebindAction)}»... (Esc cancela)</b></color>"
                : "Haz clic en una acción para cambiar su tecla (Esc cancela)";
        }

        foreach (var kvp in keybindButtons)
        {
            CombatKeyAction action = kvp.Key;
            Button btn = kvp.Value;
            if (btn == null) continue;

            bool isPending = isWaitingForKeyRebind && pendingRebindAction == action;
            bool isDiceAction = action >= CombatKeyAction.Dice1 && action <= CombatKeyAction.Dice9;

            if (btn.TryGetComponent(out Image bg))
            {
                bg.color = isPending
                    ? new Color(0.62f, 0.46f, 0.14f, 1f)
                    : new Color(0.22f, 0.19f, 0.32f, 1f);
            }

            if (keybindButtonLabels.TryGetValue(action, out TextMeshProUGUI tmp) && tmp != null)
            {
                string keyText = isPending
                    ? "<color=#55FF66><b>[ Pulsa tecla... ]</b></color>"
                    : $"<color=#FFE066><b>[{KeybindManager.GetFormattedKey(action)}]</b></color>";

                tmp.text = isDiceAction
                    ? $"<b>{KeybindManager.GetActionLabel(action)}:</b> {keyText}"
                    : keyText;
            }
        }
    }

    private void CreateVolumeRow(Transform parent, string label, float yPos, float initialValue, System.Action<float> onValueChanged)
    {
        CreateText(parent, label, new Vector2(-565f, yPos), new Vector2(180f, 35f), 18.5f, Color.white, TextAlignmentOptions.MidlineRight);

        TextMeshProUGUI valText = CreateText(parent, $"{(int)(initialValue * 100f)}%", new Vector2(-70f, yPos), new Vector2(65f, 35f), 18f, new Color(1f, 0.88f, 0.3f, 1f));

        Slider slider = CreateSlider(parent, new Vector2(-280f, yPos), new Vector2(260f, 20f), initialValue, (val) =>
        {
            valText.text = $"{(int)(val * 100f)}%";
            onValueChanged?.Invoke(val);
        });

        CreateButton(parent, "-", new Vector2(-445f, yPos), new Vector2(34f, 32f), new Color(0.32f, 0.25f, 0.42f, 1f), () =>
        {
            slider.value = Mathf.Clamp01(slider.value - 0.05f);
        });

        CreateButton(parent, "+", new Vector2(-125f, yPos), new Vector2(34f, 32f), new Color(0.32f, 0.25f, 0.42f, 1f), () =>
        {
            slider.value = Mathf.Clamp01(slider.value + 0.05f);
        });
    }

    private Slider CreateSlider(Transform parent, Vector2 pos, Vector2 size, float initialValue, UnityEngine.Events.UnityAction<float> onValueChanged)
    {
        GameObject sliderObj = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
        sliderObj.transform.SetParent(parent, false);
        RectTransform sliderRt = sliderObj.GetComponent<RectTransform>();
        sliderRt.anchoredPosition = pos;
        sliderRt.sizeDelta = size;

        // Fondo de barra
        GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        bgObj.transform.SetParent(sliderObj.transform, false);
        RectTransform bgRt = bgObj.GetComponent<RectTransform>();
        bgRt.anchorMin = Vector2.zero;
        bgRt.anchorMax = Vector2.one;
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;
        bgObj.GetComponent<Image>().color = new Color(0.20f, 0.16f, 0.28f, 1f);

        // Área de relleno
        GameObject fillAreaObj = new GameObject("Fill Area", typeof(RectTransform));
        fillAreaObj.transform.SetParent(sliderObj.transform, false);
        RectTransform fillAreaRt = fillAreaObj.GetComponent<RectTransform>();
        fillAreaRt.anchorMin = Vector2.zero;
        fillAreaRt.anchorMax = Vector2.one;
        fillAreaRt.offsetMin = new Vector2(5f, 0f);
        fillAreaRt.offsetMax = new Vector2(-5f, 0f);

        // Barra de relleno
        GameObject fillObj = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        fillObj.transform.SetParent(fillAreaObj.transform, false);
        RectTransform fillRt = fillObj.GetComponent<RectTransform>();
        fillRt.anchorMin = Vector2.zero;
        fillRt.anchorMax = Vector2.one;
        fillRt.offsetMin = Vector2.zero;
        fillRt.offsetMax = Vector2.zero;
        fillObj.GetComponent<Image>().color = new Color(0.22f, 0.72f, 0.40f, 1f);

        // Área de manija / cursor
        GameObject handleAreaObj = new GameObject("Handle Slide Area", typeof(RectTransform));
        handleAreaObj.transform.SetParent(sliderObj.transform, false);
        RectTransform handleAreaRt = handleAreaObj.GetComponent<RectTransform>();
        handleAreaRt.anchorMin = Vector2.zero;
        handleAreaRt.anchorMax = Vector2.one;
        handleAreaRt.offsetMin = new Vector2(10f, 0f);
        handleAreaRt.offsetMax = new Vector2(-10f, 0f);

        // Manija / Ficha dorada
        GameObject handleObj = new GameObject("Handle", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        handleObj.transform.SetParent(handleAreaObj.transform, false);
        RectTransform handleRt = handleObj.GetComponent<RectTransform>();
        handleRt.sizeDelta = new Vector2(18f, size.y + 10f);
        handleObj.GetComponent<Image>().color = new Color(1f, 0.86f, 0.25f, 1f);

        Slider slider = sliderObj.GetComponent<Slider>();
        slider.fillRect = fillRt;
        slider.handleRect = handleRt;
        slider.targetGraphic = handleObj.GetComponent<Image>();
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.value = Mathf.Clamp01(initialValue);
        slider.onValueChanged.AddListener(onValueChanged);

        return slider;
    }

    private List<Vector2Int> GetSupportedResolutions()
    {
        List<Vector2Int> list = new List<Vector2Int>();
        Resolution[] resolutions = Screen.resolutions;
        if (resolutions != null && resolutions.Length > 0)
        {
            for (int i = 0; i < resolutions.Length; i++)
            {
                if (resolutions[i].width >= 1024 && resolutions[i].height >= 600)
                {
                    Vector2Int res = new Vector2Int(resolutions[i].width, resolutions[i].height);
                    if (!list.Contains(res))
                    {
                        list.Add(res);
                    }
                }
            }
        }

        if (list.Count == 0)
        {
            list.Add(new Vector2Int(2560, 1440));
            list.Add(new Vector2Int(1920, 1080));
            list.Add(new Vector2Int(1600, 900));
            list.Add(new Vector2Int(1366, 768));
            list.Add(new Vector2Int(1280, 720));
        }

        list.Sort((a, b) => (b.x * b.y).CompareTo(a.x * a.y));
        return list;
    }

    private void ApplyAndSaveScreenSettings(int width, int height, FullScreenMode mode)
    {
        Screen.SetResolution(width, height, mode);
        PlayerPrefs.SetInt("Settings_ScreenWidth", width);
        PlayerPrefs.SetInt("Settings_ScreenHeight", height);
        PlayerPrefs.SetInt("Settings_ScreenMode", (int)mode);
        PlayerPrefs.Save();
        Debug.Log($"[LudoGoblin] Pantalla configurada: {width}x{height} en modo {mode}");
    }

    private TextMeshProUGUI CreateText(Transform parent, string text, Vector2 pos, Vector2 size, float fontSize, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        GameObject obj = new GameObject("Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        TextMeshProUGUI tmp = obj.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.alignment = alignment;
        tmp.fontSize = fontSize;
        tmp.color = color;
        return tmp;
    }

    private Button CreateButton(Transform parent, string label, Vector2 pos, Vector2 size, Color bgColor, UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = new GameObject($"Btn_{label}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        btnObj.transform.SetParent(parent, false);
        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        btnObj.GetComponent<Image>().color = bgColor;
        Button btn = btnObj.GetComponent<Button>();
        btn.onClick.AddListener(() => AudioManager.Instance?.PlayButtonClick());
        btn.onClick.AddListener(onClick);

        CreateText(btnObj.transform, $"<b>{label}</b>", Vector2.zero, size, 20f, Color.white);
        return btn;
    }

    private void ShowSplashScreen()
    {
        splashAlreadyShown = true;
        splashSkipped = false;

        if (menuCanvas == null)
        {
            menuCanvas = FindFirstObjectByType<Canvas>();
        }
        if (menuCanvas == null) return;

        splashPanel = new GameObject("SplashScreen", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(CanvasGroup), typeof(Button));
        splashPanel.transform.SetParent(menuCanvas.transform, false);
        splashPanel.transform.SetAsLastSibling();

        Button clickSkipBtn = splashPanel.GetComponent<Button>();
        clickSkipBtn.transition = Selectable.Transition.None;
        clickSkipBtn.onClick.AddListener(() => splashSkipped = true);

        RectTransform rt = splashPanel.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        // Fondo oscuro temático mazmorra/casino con el arte del juego
        Sprite splashBg = GetMenuBackgroundSprite();
        Image splashBgImg = splashPanel.GetComponent<Image>();
        if (splashBg != null)
        {
            splashBgImg.sprite = splashBg;
            splashBgImg.type = Image.Type.Simple;
            splashBgImg.color = new Color(0.28f, 0.25f, 0.32f, 1f);
        }
        else
        {
            splashBgImg.color = new Color(0.05f, 0.04f, 0.09f, 1f);
        }

        // Título del juego (Logo oficial) y subtítulo
        Sprite splashLogo = GetLogoSprite();
        if (splashLogo != null)
        {
            CreateImage(splashPanel.transform, splashLogo, new Vector2(0f, 145f), new Vector2(620f, 202f), Color.white);
        }
        else
        {
            CreateText(splashPanel.transform, "<b><color=#44EE44>LUDOGOBLIN</color></b>", new Vector2(0f, 130f), new Vector2(1000f, 110f), 72f, Color.white);
        }

        CreateText(splashPanel.transform, "<i><color=#C9B3E6>El Casino-Mazmorra del Rey Goblin Brujo</color></i>", new Vector2(0f, 35f), new Vector2(900f, 40f), 24f, Color.white);

        // Autores y entrega
        string authors = "Entrega Preliminar — EVI\n<size=20><color=#77DD77>Vicenç Martín de Vidales  ·  Juan Pablo Gómez  ·  Jordi Puig</color></size>";
        CreateText(splashPanel.transform, authors, new Vector2(0f, -40f), new Vector2(900f, 75f), 22f, new Color(0.85f, 0.85f, 0.85f, 1f));

        // Barra de carga - Fondo
        float barWidth = 420f;
        GameObject barBg = new GameObject("LoadingBarBg", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        barBg.transform.SetParent(splashPanel.transform, false);
        RectTransform barBgRt = barBg.GetComponent<RectTransform>();
        barBgRt.anchoredPosition = new Vector2(0f, -135f);
        barBgRt.sizeDelta = new Vector2(barWidth, 14f);
        barBg.GetComponent<Image>().color = new Color(0.16f, 0.13f, 0.22f, 1f);

        // Barra de carga - Relleno
        GameObject barFill = new GameObject("LoadingBarFill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        barFill.transform.SetParent(barBg.transform, false);
        RectTransform barFillRt = barFill.GetComponent<RectTransform>();
        barFillRt.anchorMin = new Vector2(0f, 0f);
        barFillRt.anchorMax = new Vector2(0f, 1f);
        barFillRt.pivot = new Vector2(0f, 0.5f);
        barFillRt.anchoredPosition = Vector2.zero;
        barFillRt.sizeDelta = new Vector2(0f, 0f);
        Image fillImg = barFill.GetComponent<Image>();
        fillImg.color = new Color(0.35f, 0.80f, 0.45f, 1f);

        // Mensaje indicador
        TextMeshProUGUI hintText = CreateText(splashPanel.transform, "<i>Pulsa cualquier tecla o haz clic para continuar...</i>", new Vector2(0f, -175f), new Vector2(650f, 35f), 18f, new Color(0.75f, 0.75f, 0.85f, 1f));

        StartCoroutine(SplashScreenRoutine(splashPanel.GetComponent<CanvasGroup>(), barFillRt, barWidth, hintText));
    }

    private IEnumerator SplashScreenRoutine(CanvasGroup group, RectTransform fillRt, float totalWidth, TextMeshProUGUI hintText)
    {
        float duration = 3.5f;
        float elapsed = 0f;

        // Espera de unos segundos o pulsación de cualquier tecla / clic
        while (elapsed < duration)
        {
            if (splashSkipped || (elapsed > 0.05f && CheckAnyInput()))
            {
                break;
            }

            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / duration);

            if (fillRt != null)
            {
                fillRt.sizeDelta = new Vector2(progress * totalWidth, 0f);
            }

            if (hintText != null)
            {
                float alpha = 0.4f + 0.6f * Mathf.PingPong(elapsed * 2.5f, 1f);
                hintText.color = new Color(0.75f, 0.75f, 0.85f, alpha);
            }

            yield return null;
        }

        // Relleno completo antes del fade
        if (fillRt != null)
        {
            fillRt.sizeDelta = new Vector2(totalWidth, 0f);
        }

        // Transición suave (fade out) hacia el menú principal
        float fadeDuration = 0.45f;
        float fadeElapsed = 0f;
        while (fadeElapsed < fadeDuration)
        {
            fadeElapsed += Time.unscaledDeltaTime;
            if (group != null)
            {
                group.alpha = Mathf.Lerp(1f, 0f, fadeElapsed / fadeDuration);
            }
            yield return null;
        }

        if (splashPanel != null)
        {
            Destroy(splashPanel);
            splashPanel = null;
        }
    }

    private bool CheckAnyInput()
    {
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) return true;
        if (Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame)) return true;
        if (Gamepad.current != null && (Gamepad.current.startButton.wasPressedThisFrame || Gamepad.current.buttonSouth.wasPressedThisFrame)) return true;
        return false;
    }

    private Image CreateImage(Transform parent, Sprite sprite, Vector2 pos, Vector2 size, Color color)
    {
        GameObject obj = new GameObject("LogoImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        obj.transform.SetParent(parent, false);
        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = obj.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    private Sprite cachedLogoSprite;
    private Sprite cachedBgSprite;

    private Sprite GetLogoSprite()
    {
        if (cachedLogoSprite != null) return cachedLogoSprite;

#if UNITY_EDITOR
        cachedLogoSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/LudoGoblin_Logo.png");
        if (cachedLogoSprite != null) return cachedLogoSprite;
#endif

        cachedLogoSprite = Resources.Load<Sprite>("LudoGoblin_Logo");
        if (cachedLogoSprite != null) return cachedLogoSprite;

        string path = System.IO.Path.Combine(Application.dataPath, "Sprites", "LudoGoblin_Logo.png");
        if (System.IO.File.Exists(path))
        {
            byte[] bytes = System.IO.File.ReadAllBytes(path);
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (ImageConversion.LoadImage(tex, bytes))
            {
                tex.filterMode = FilterMode.Bilinear;
                cachedLogoSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                return cachedLogoSprite;
            }
        }
        return null;
    }

    private Sprite GetMenuBackgroundSprite()
    {
        if (cachedBgSprite != null) return cachedBgSprite;

#if UNITY_EDITOR
        cachedBgSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/BackgroundPlaceholder.jpg");
        if (cachedBgSprite != null) return cachedBgSprite;
#endif

        cachedBgSprite = Resources.Load<Sprite>("MenuBackground");
        if (cachedBgSprite != null) return cachedBgSprite;

        string path = System.IO.Path.Combine(Application.dataPath, "Sprites", "BackgroundPlaceholder.jpg");
        if (System.IO.File.Exists(path))
        {
            byte[] bytes = System.IO.File.ReadAllBytes(path);
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGB24, false);
            if (ImageConversion.LoadImage(tex, bytes))
            {
                tex.filterMode = FilterMode.Bilinear;
                cachedBgSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                return cachedBgSprite;
            }
        }
        return null;
    }
}
