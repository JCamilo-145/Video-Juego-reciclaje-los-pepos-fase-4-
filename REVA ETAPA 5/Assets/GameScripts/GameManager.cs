using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Controls the end of the game. The player wins by depositing all the waste that the bins
/// in the scene can take (per waste type, the smaller of: waste in the scene, bin capacity)
/// before the timer reaches zero, and loses if the time runs out first.
/// The goal is computed at Start from the scene, so bins and waste can be changed
/// without touching this script. Waste of a type that has no bin is ignored.
/// </summary>
public class GameManager : MonoBehaviour
{
    private enum GameState { ChoosingDifficulty, Playing, Won, Lost }
    private enum Difficulty { Easy, Normal, Hard }

    [Tooltip("Total time in seconds in Normal mode (the time of the other modes is set below).")]
    [SerializeField] private float timeLimitSeconds = 270f;

    [Header("Difficulty (chosen by the player at the start)")]
    [Tooltip("Easy mode: total time in seconds.")]
    [SerializeField] private float easyTimeSeconds = 330f;
    [Tooltip("Easy mode: seconds taken off the timer for each wrong deposit.")]
    [SerializeField] private float easyPenaltySeconds = 5f;
    [Tooltip("Normal mode: seconds taken off the timer for each wrong deposit.")]
    [SerializeField] private float normalPenaltySeconds = 10f;
    [Tooltip("Hard mode: total time in seconds.")]
    [SerializeField] private float hardTimeSeconds = 180f;
    [Tooltip("Hard mode: seconds taken off the timer for each wrong deposit.")]
    [SerializeField] private float hardPenaltySeconds = 15f;

    [Header("Rules")]
    [Tooltip("Share of the possible deposits (per waste type) needed to win. 0.8 = 80 %. " +
             "Some waste can be out of reach, so 1 (100 %) may be impossible to reach.")]
    [Range(0.1f, 1f)]
    [SerializeField] private float requiredShare = 0.8f;
    [Tooltip("If on, waste whose type has no bin in the scene (for example metal) is removed when the game starts.")]
    [SerializeField] private bool removeWasteWithoutBin = true;
    [Tooltip("Size of the timer and end-screen text. 1 is large, 0.8 is smaller. It also scales with the window height.")]
    [Range(0.5f, 1.5f)]
    [SerializeField] private float uiScale = 0.8f;
    [Tooltip("Key that restarts the game from the win/lose screen.")]
    [SerializeField] private KeyCode restartKey = KeyCode.R;
    [Tooltip("Gamepad alternative to the restart key (A button on most controllers).")]
    [SerializeField] private KeyCode gamepadRestartButton = KeyCode.JoystickButton0;

    private SortingBin[] bins;
    private string[] binTypeNames;
    private readonly Dictionary<string, int> goalPerType = new Dictionary<string, int>();
    private readonly Dictionary<string, int> depositedPerType = new Dictionary<string, int>();

    private ControlsHelp helpPanel;
    private GameState state = GameState.ChoosingDifficulty;
    private Difficulty difficulty = Difficulty.Normal;
    private float penaltySeconds = 10f;
    private float timeLeft;
    private int totalDeposited;
    private int totalGoal;
    private int mistakes;

    // True while the game is running (not won or lost). Other scripts use it to hide their HUD.
    public bool IsPlaying => state == GameState.Playing;

    // Called when the player deposits in the wrong bin: counts the mistake and takes time off.
    public void RegisterMistake(float penaltySeconds)
    {
        if (state != GameState.Playing) return;

        mistakes++;
        timeLeft = Mathf.Max(0f, timeLeft - penaltySeconds);
    }

    private GUIStyle timerStyle;
    private GUIStyle titleStyle;
    private GUIStyle bodyStyle;
    private GUIStyle buttonStyle;
    private Texture2D panelTexture;

    private void Start()
    {
        // The game waits (paused) until the player chooses a difficulty.
        Time.timeScale = 0f;
        timeLeft = timeLimitSeconds;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (removeWasteWithoutBin)
        {
            RemoveWasteWithoutBin();
        }

        BuildGoal();

        panelTexture = new Texture2D(1, 1);
        panelTexture.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.85f));
        panelTexture.Apply();
    }

    // Destroys the waste items whose type has no bin, because the player could never deposit them.
    private void RemoveWasteWithoutBin()
    {
        HashSet<string> typesWithBin = new HashSet<string>();
        foreach (SortingBin bin in FindObjectsByType<SortingBin>())
        {
            typesWithBin.Add(ReadWasteType(bin));
        }

        if (typesWithBin.Count == 0) return;

        int removed = 0;
        foreach (WasteItem item in FindObjectsByType<WasteItem>())
        {
            if (typesWithBin.Contains(ReadWasteType(item))) continue;

            Destroy(item.gameObject);
            removed++;
        }

        Debug.Log("GameManager: removed " + removed + " waste items that have no bin.", this);
    }

    // Works out how many items must be deposited, per waste type, to win.
    private void BuildGoal()
    {
        bins = FindObjectsByType<SortingBin>();
        WasteItem[] wasteItems = FindObjectsByType<WasteItem>();

        Dictionary<string, int> capacityPerType = new Dictionary<string, int>();
        Dictionary<string, int> itemsPerType = new Dictionary<string, int>();
        binTypeNames = new string[bins.Length];

        for (int i = 0; i < bins.Length; i++)
        {
            string typeName = ReadWasteType(bins[i]);
            binTypeNames[i] = typeName;
            capacityPerType[typeName] = Get(capacityPerType, typeName) + bins[i].BinCapacity;
        }

        foreach (WasteItem item in wasteItems)
        {
            string typeName = ReadWasteType(item);
            itemsPerType[typeName] = Get(itemsPerType, typeName) + 1;
        }

        totalGoal = 0;
        goalPerType.Clear();

        foreach (KeyValuePair<string, int> pair in capacityPerType)
        {
            int possible = Mathf.Min(pair.Value, Get(itemsPerType, pair.Key));
            if (possible <= 0) continue;

            int goal = Mathf.Max(1, Mathf.FloorToInt(possible * requiredShare + 0.0001f));

            goalPerType[pair.Key] = goal;
            totalGoal += goal;
        }

        // One summary line in the Console, to check that the goal matches what can really be deposited.
        string report = "GameManager goal report (required share " + requiredShare + ")\n";
        for (int i = 0; i < bins.Length; i++)
        {
            report += "  bin '" + bins[i].name + "': type " + binTypeNames[i] + ", capacity " + bins[i].BinCapacity +
                      ", position " + bins[i].transform.position.ToString("F1") + "\n";
        }

        foreach (KeyValuePair<string, int> pair in goalPerType)
        {
            report += "  " + pair.Key + ": items in scene " + Get(itemsPerType, pair.Key) +
                      ", total bin capacity " + Get(capacityPerType, pair.Key) + ", goal " + pair.Value + "\n";
        }

        Debug.Log(report, this);

        if (totalGoal == 0)
        {
            Debug.LogError("GameManager: there is nothing to deposit (no bins or no waste in the scene).", this);
        }
    }

    private void Update()
    {
        if (state == GameState.ChoosingDifficulty)
        {
            HandleDifficultyInput();
            return;
        }

        if (state != GameState.Playing)
        {
            if (Input.GetKeyDown(restartKey) || Input.GetKeyDown(gamepadRestartButton))
            {
                RestartGame();
            }

            return;
        }

        timeLeft -= Time.deltaTime;

        if (CountProgress())
        {
            EndGame(GameState.Won);
        }
        else if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            EndGame(GameState.Lost);
        }
    }

    // Seconds taken off the timer for each wrong deposit in the chosen difficulty.
    public float WrongBinPenaltySeconds => penaltySeconds;

    // F1 / F2 / F3 on the keyboard, X / Y / B on a gamepad (A is used to close the help panel).
    private void HandleDifficultyInput()
    {
        if (Input.GetKeyDown(KeyCode.F1) || Input.GetKeyDown(KeyCode.JoystickButton2))
        {
            StartGame(Difficulty.Easy);
        }
        else if (Input.GetKeyDown(KeyCode.F2) || Input.GetKeyDown(KeyCode.JoystickButton3))
        {
            StartGame(Difficulty.Normal);
        }
        else if (Input.GetKeyDown(KeyCode.F3) || Input.GetKeyDown(KeyCode.JoystickButton1))
        {
            StartGame(Difficulty.Hard);
        }
    }

    private float TimeFor(Difficulty level)
    {
        switch (level)
        {
            case Difficulty.Easy: return easyTimeSeconds;
            case Difficulty.Hard: return hardTimeSeconds;
            default: return timeLimitSeconds;
        }
    }

    private float PenaltyFor(Difficulty level)
    {
        switch (level)
        {
            case Difficulty.Easy: return easyPenaltySeconds;
            case Difficulty.Hard: return hardPenaltySeconds;
            default: return normalPenaltySeconds;
        }
    }

    private static string NameOf(Difficulty level)
    {
        switch (level)
        {
            case Difficulty.Easy: return "Fácil";
            case Difficulty.Hard: return "Difícil";
            default: return "Normal";
        }
    }

    private void StartGame(Difficulty level)
    {
        // The controls panel also pauses the game, so wait until the player closes it.
        if (IsHelpPanelOpen()) return;

        difficulty = level;
        timeLeft = TimeFor(level);
        penaltySeconds = PenaltyFor(level);
        state = GameState.Playing;

        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // Asks the ControlsHelp script if its panel is open. It reads the private flag by name, so this
    // script compiles with any version of ControlsHelp.
    private bool IsHelpPanelOpen()
    {
        if (helpPanel == null)
        {
            helpPanel = FindAnyObjectByType<ControlsHelp>();
            if (helpPanel == null) return false;
        }

        FieldInfo field = typeof(ControlsHelp).GetField("isOpen", BindingFlags.Instance | BindingFlags.NonPublic);
        return field != null && (bool)field.GetValue(helpPanel);
    }

    private void DrawDifficultyMenu()
    {
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), panelTexture);

        float titleHeight = titleStyle.fontSize * 1.6f;
        float top = Screen.height * 0.12f;
        GUI.Label(new Rect(0f, top, Screen.width, titleHeight), "Elige la dificultad", titleStyle);

        float width = bodyStyle.fontSize * 26f;
        float height = bodyStyle.fontSize * 3.4f;
        float y = top + titleHeight + 10f;
        string[] keys = { "F1 / X", "F2 / Y", "F3 / B" };

        for (int i = 0; i < 3; i++)
        {
            Difficulty level = (Difficulty)i;
            int seconds = Mathf.RoundToInt(TimeFor(level));
            string label = NameOf(level) + "  (" + keys[i] + ")\n" +
                           (seconds / 60) + ":" + (seconds % 60).ToString("00") + " de tiempo, cada error resta " +
                           Mathf.RoundToInt(PenaltyFor(level)) + " s";

            if (GUI.Button(new Rect((Screen.width - width) / 2f, y, width, height), label, buttonStyle))
            {
                StartGame(level);
            }

            y += height + 12f;
        }

        GUI.Label(new Rect(Screen.width * 0.1f, y, Screen.width * 0.8f, bodyStyle.fontSize * 3f),
                  "Cuando domines un nivel, prueba el siguiente.", bodyStyle);
    }

    // Updates the deposited counters. Returns true when every goal has been reached.
    private bool CountProgress()
    {
        depositedPerType.Clear();

        for (int i = 0; i < bins.Length; i++)
        {
            depositedPerType[binTypeNames[i]] = Get(depositedPerType, binTypeNames[i]) + bins[i].DepositedCount;
        }

        totalDeposited = 0;
        bool allReached = totalGoal > 0;

        foreach (KeyValuePair<string, int> goal in goalPerType)
        {
            int deposited = Get(depositedPerType, goal.Key);
            totalDeposited += Mathf.Min(deposited, goal.Value);
            if (deposited < goal.Value) allReached = false;
        }

        return allReached;
    }

    private void EndGame(GameState result)
    {
        state = result;
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void OnGUI()
    {
        CreateStyles();

        if (state == GameState.ChoosingDifficulty)
        {
            DrawDifficultyMenu();
            return;
        }

        if (state == GameState.Playing)
        {
            int minutes = Mathf.FloorToInt(timeLeft / 60f);
            int seconds = Mathf.FloorToInt(timeLeft % 60f);
            string text = "Tiempo: " + minutes.ToString("00") + ":" + seconds.ToString("00") +
                          "   Residuos: " + totalDeposited + "/" + totalGoal;

            // Turns red in the last 30 seconds. The text also changes, so color is not the only cue.
            timerStyle.normal.textColor = timeLeft <= 30f ? new Color(1f, 0.4f, 0.4f) : Color.white;
            if (timeLeft <= 30f) text = "¡Poco tiempo!  " + text;

            GUI.Label(new Rect(0f, 10f, Screen.width, 50f), text, timerStyle);
            return;
        }

        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), panelTexture);

        string title = state == GameState.Won
            ? "¡Limpiaste el Plano Contaminado!"
            : "Se acabó el tiempo";
        string body = state == GameState.Won
            ? "Allen separó los residuos. Residuos depositados: " + totalDeposited + "/" + totalGoal +
              "\nErrores de clasificación: " + mistakes + "   Tiempo restante: " + Mathf.CeilToInt(timeLeft) + " s" +
              "\nModo: " + NameOf(difficulty) +
              (difficulty != Difficulty.Hard ? ". ¡Ahora prueba el modo " + NameOf(difficulty + 1) + "!" : ". ¡Dominaste el nivel más alto!") +
              "\nSeparar los residuos en la fuente permite reciclarlos y cuidar el ambiente."
            : "Faltaron residuos por clasificar. Residuos depositados: " + totalDeposited + "/" + totalGoal +
              "\nErrores de clasificación: " + mistakes +
              "\nCada residuo en su contenedor es un residuo que se puede reciclar. ¡Inténtalo de nuevo!";

        // Positions follow the font sizes, so the layout still fits when the text is scaled.
        float titleHeight = titleStyle.fontSize * 1.6f;
        float bodyHeight = bodyStyle.fontSize * 1.5f * 6f;
        float top = Screen.height * 0.18f;

        GUI.Label(new Rect(0f, top, Screen.width, titleHeight), title, titleStyle);
        GUI.Label(new Rect(Screen.width * 0.1f, top + titleHeight, Screen.width * 0.8f, bodyHeight), body, bodyStyle);

        float buttonHeight = bodyStyle.fontSize * 2.2f;
        if (GUI.Button(new Rect(Screen.width / 2f - bodyStyle.fontSize * 8f, top + titleHeight + bodyHeight + 10f,
                                bodyStyle.fontSize * 16f, buttonHeight),
                       "Jugar de nuevo (" + restartKey + ")", buttonStyle))
        {
            RestartGame();
        }
    }

    private void CreateStyles()
    {
        if (timerStyle != null) return;

        timerStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.UpperCenter,
            fontSize = Mathf.Max(14, Mathf.RoundToInt(Screen.height / 30f * uiScale)),
            fontStyle = FontStyle.Bold
        };

        titleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = Mathf.Max(18, Mathf.RoundToInt(Screen.height / 20f * uiScale)),
            fontStyle = FontStyle.Bold
        };
        titleStyle.normal.textColor = Color.white;

        bodyStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.UpperCenter,
            fontSize = Mathf.Max(14, Mathf.RoundToInt(Screen.height / 34f * uiScale)),
            wordWrap = true
        };
        bodyStyle.normal.textColor = Color.white;

        buttonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = bodyStyle.fontSize
        };
    }

    private static int Get(Dictionary<string, int> dictionary, string key)
    {
        return dictionary.TryGetValue(key, out int value) ? value : 0;
    }

    // Reads the WasteType stored in a SortingBin or WasteItem, whatever the field is called,
    // so those scripts do not need to be changed.
    private static string ReadWasteType(object target)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        foreach (FieldInfo field in target.GetType().GetFields(flags))
        {
            if (field.FieldType.Name == "WasteType") return field.GetValue(target).ToString();
        }

        foreach (PropertyInfo property in target.GetType().GetProperties(flags))
        {
            if (property.PropertyType.Name == "WasteType" && property.CanRead)
            {
                return property.GetValue(target).ToString();
            }
        }

        return "unknown";
    }
}