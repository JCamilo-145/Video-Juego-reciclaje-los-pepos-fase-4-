using UnityEngine;

/// <summary>
/// Shows a controls and goal help panel. It opens at the start of the game (the game stays
/// paused until the player closes it, so reading is never rushed) and can be opened again
/// at any time. A small reminder is always visible at the bottom of the screen.
/// Works with keyboard and gamepad, and uses text (not only color) with high contrast.
/// </summary>
[DefaultExecutionOrder(100)] // Runs after GameManager so the pause at start is not undone.
public class ControlsHelp : MonoBehaviour
{
    [Header("Input")]
    [Tooltip("Key that opens or closes the help panel.")]
    [SerializeField] private KeyCode toggleKey = KeyCode.H;
    [Tooltip("Gamepad alternative to open or close the panel (Back / View button).")]
    [SerializeField] private KeyCode gamepadToggleButton = KeyCode.JoystickButton6;

    [Header("Behavior")]
    [Tooltip("If on, the panel is open when the game starts and the game waits until it is closed.")]
    [SerializeField] private bool showAtStart = true;

    private static readonly string[,] Rows =
    {
        { "W A S D / Stick izquierdo", "Mover a Allen" },
        { "Mouse / Stick derecho", "Mover la cámara" },
        { "Shift", "Correr" },
        { "Espacio / A", "Saltar" },
        { "Q / Botón Y", "Absorber los residuos cercanos" },
        { "E / Botón X", "Depositar el tipo elegido en el contenedor más cercano" },
        { "1 - 4 / Rueda del mouse / LB y RB", "Elegir el tipo de residuo de la mochila" },
        { "R / Botón A", "Jugar de nuevo (en la pantalla final)" },
        { "H / Botón Back", "Abrir o cerrar esta ayuda" }
    };

    // True while the help panel is open. Other scripts (like the difficulty menu) wait for it to close.
    public static bool IsPanelOpen { get; private set; }

    private bool isOpen;
    private float timeScaleBeforeOpen = 1f;
    private Texture2D panelTexture;
    private GUIStyle titleStyle;
    private GUIStyle goalStyle;
    private GUIStyle keyStyle;
    private GUIStyle actionStyle;
    private GUIStyle hintStyle;
    private int styleFontBase;

    private void Start()
    {
        panelTexture = new Texture2D(1, 1);
        panelTexture.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.92f));
        panelTexture.Apply();

        if (showAtStart) Open();
    }

    private void Update()
    {
        if (Input.GetKeyDown(toggleKey) || Input.GetKeyDown(gamepadToggleButton))
        {
            if (isOpen) Close(); else Open();
        }
        else if (isOpen && (Input.GetKeyDown(KeyCode.Return) ||
                            Input.GetKeyDown(KeyCode.Escape) ||
                            Input.GetKeyDown(KeyCode.JoystickButton0)))
        {
            Close();
        }
    }

    private void Open()
    {
        if (isOpen) return;

        isOpen = true;
        IsPanelOpen = true;
        timeScaleBeforeOpen = Time.timeScale;
        Time.timeScale = 0f;
    }

    private void Close()
    {
        if (!isOpen) return;

        isOpen = false;
        IsPanelOpen = false;
        Time.timeScale = timeScaleBeforeOpen;
    }

    private void OnDisable()
    {
        // Never leave the game paused if this object is switched off while the panel is open.
        if (isOpen) Close();
    }

    private void OnGUI()
    {
        GUI.depth = -10; // Lower depth is drawn on top, so the panel covers the timer.
        CreateStyles();

        if (!isOpen)
        {
            GUI.Label(new Rect(0f, Screen.height - styleFontBase * 2.2f, Screen.width, styleFontBase * 2f),
                      "H: ver controles", hintStyle);
            return;
        }

        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), panelTexture);

        float width = Mathf.Min(Screen.width * 0.92f, 1100f);
        float left = (Screen.width - width) / 2f;
        float line = styleFontBase * 1.9f;
        float y = Mathf.Max(10f, Screen.height * 0.5f - (Rows.GetLength(0) + 6) * line / 2f);

        GUI.Label(new Rect(left, y, width, line * 1.4f), "Controles", titleStyle);
        y += line * 1.5f;

        GUI.Label(new Rect(left, y, width, line * 3.3f),
                  "Objetivo: Allen limpia el Plano Contaminado. Absorbe los residuos con Q, elige su tipo " +
                  "en la mochila y deposítalo en el contenedor correcto (orgánico, vidrio o plástico) con E. " +
                  "Si te equivocas, pierdes tiempo. Así aprendes a separar para poder reciclar.", goalStyle);
        y += line * 3.5f;

        for (int i = 0; i < Rows.GetLength(0); i++)
        {
            GUI.Label(new Rect(left, y, width * 0.38f, line), Rows[i, 0], keyStyle);
            GUI.Label(new Rect(left + width * 0.40f, y, width * 0.60f, line), Rows[i, 1], actionStyle);
            y += line;
        }

        y += line * 0.5f;
        GUI.Label(new Rect(left, y, width, line * 1.2f),
                  "El juego está en pausa. Pulsa Enter, Esc, H o el botón A para empezar.", hintStyle);
    }

    private void CreateStyles()
    {
        // Sized from the screen height so the whole panel always fits, even in a small window.
        int fontBase = Mathf.Max(10, Mathf.FloorToInt(Screen.height / 32f));
        if (titleStyle != null && fontBase == styleFontBase) return;

        styleFontBase = fontBase;

        titleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.RoundToInt(fontBase * 1.8f),
            fontStyle = FontStyle.Bold
        };
        titleStyle.normal.textColor = Color.white;

        goalStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.UpperLeft,
            fontSize = fontBase,
            wordWrap = true
        };
        goalStyle.normal.textColor = Color.white;

        keyStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = fontBase,
            fontStyle = FontStyle.Bold,
            wordWrap = true
        };
        keyStyle.normal.textColor = new Color(1f, 0.9f, 0.4f);

        actionStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleLeft,
            fontSize = fontBase,
            wordWrap = true
        };
        actionStyle.normal.textColor = Color.white;

        hintStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.RoundToInt(fontBase * 0.9f)
        };
        hintStyle.normal.textColor = Color.white;
    }
}