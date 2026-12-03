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
    private enum GameState { Playing, Won, Lost }

    [Tooltip("Total time in seconds the player has to deposit all the waste.")]
    [SerializeField] private float timeLimitSeconds = 180f;
    [Tooltip("Share of the possible deposits (per waste type) needed to win. 0.8 = 80 %. " +
             "Some waste can be out of reach, so 1 (100 %) may be impossible to reach.")]
    [Range(0.1f, 1f)]
    [SerializeField] private float requiredShare = 0.8f;
    [Tooltip("Key that restarts the game from the win/lose screen.")]
    [SerializeField] private KeyCode restartKey = KeyCode.R;
    [Tooltip("Gamepad alternative to the restart key (A button on most controllers).")]
    [SerializeField] private KeyCode gamepadRestartButton = KeyCode.JoystickButton0;

    private SortingBin[] bins;
    private string[] binTypeNames;
    private readonly Dictionary<string, int> goalPerType = new Dictionary<string, int>();
    private readonly Dictionary<string, int> depositedPerType = new Dictionary<string, int>();

    private GameState state = GameState.Playing;
    private float timeLeft;
    private int totalDeposited;
    private int totalGoal;

    private GUIStyle timerStyle;
    private GUIStyle titleStyle;
    private GUIStyle bodyStyle;
    private Texture2D panelTexture;

    private void Start()
    {
        Time.timeScale = 1f;
        timeLeft = timeLimitSeconds;

        BuildGoal();

        panelTexture = new Texture2D(1, 1);
        panelTexture.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.85f));
        panelTexture.Apply();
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

        if (totalGoal == 0)
        {
            Debug.LogError("GameManager: there is nothing to deposit (no bins or no waste in the scene).", this);
        }
    }

    private void Update()
    {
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
            ? "Allen separó todos los residuos. Residuos depositados: " + totalDeposited + "/" + totalGoal +
              "\nTiempo restante: " + Mathf.CeilToInt(timeLeft) + " s"
            : "Faltaron residuos por clasificar. Residuos depositados: " + totalDeposited + "/" + totalGoal +
              "\n¡Inténtalo de nuevo!";

        GUI.Label(new Rect(0f, Screen.height * 0.30f, Screen.width, 80f), title, titleStyle);
        GUI.Label(new Rect(0f, Screen.height * 0.30f + 90f, Screen.width, 120f), body, bodyStyle);

        if (GUI.Button(new Rect(Screen.width / 2f - 150f, Screen.height * 0.30f + 230f, 300f, 60f),
                       "Jugar de nuevo (" + restartKey + ")"))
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
            fontSize = 28,
            fontStyle = FontStyle.Bold
        };

        titleStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 44,
            fontStyle = FontStyle.Bold
        };
        titleStyle.normal.textColor = Color.white;

        bodyStyle = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.UpperCenter,
            fontSize = 26
        };
        bodyStyle.normal.textColor = Color.white;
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