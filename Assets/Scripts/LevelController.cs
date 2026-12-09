using UnityEngine;
using UnityEngine.SceneManagement;

public class LevelController : MonoBehaviour
{
    [Header("Scene references")]
    public GameManager gameManager;
    public CustomerSpawner customerSpawner;
    public CleaningStation cleaningStation;

    [Header("Level goals")]
    public int firstLevelGoal = 5;
    public int extraCustomersPerLevel = 3;
    public int cleaningUnlockLevel = 3;

    [Header("Adaptive difficulty")]
    [Range(0f, 1f)]
    public float harderThreshold = 0.9f;

    [Range(0f, 1f)]
    public float easierThreshold = 0.7f;

    public int CurrentLevel { get; private set; } = 1;

    public int CurrentLevelGoal =>
        Mathf.Max(
            1,
            firstLevelGoal +
            (CurrentLevel - 1) * extraCustomersPerLevel
        );

    private enum LevelState
    {
        Playing,
        Results,
        CleaningTutorial
    }

    private LevelState state = LevelState.Playing;

    private int servedAtStart;
    private int lostAtStart;
    private float successRate;
    private string difficultyMessage;

    private GUIStyle titleStyle;
    private GUIStyle textStyle;
    private GUIStyle buttonStyle;

    private int ServedThisLevel =>
        gameManager.CompletedOrders - servedAtStart;

    private int LostThisLevel =>
        gameManager.LostCustomers - lostAtStart;

    private void Awake()
    {
        if (gameManager == null ||
            customerSpawner == null ||
            cleaningStation == null)
        {
            Debug.LogError(
                "Assign all three references on LevelController."
            );

            enabled = false;
            return;
        }

        // Runs before customers begin spawning in Start().
        cleaningStation.SetCleaningUnlocked(
            CurrentLevel >= cleaningUnlockLevel
        );
    }

    private void Start()
    {
        servedAtStart = gameManager.CompletedOrders;
        lostAtStart = gameManager.LostCustomers;

        if (cleaningUnlockLevel <= 1)
        {
            state = LevelState.CleaningTutorial;
            Time.timeScale = 0f;
        }
    }

    private void LateUpdate()
    {
        if (state != LevelState.Playing)
            return;

        if (ServedThisLevel >= CurrentLevelGoal)
        {
            int total = ServedThisLevel + LostThisLevel;

            successRate = total > 0
                ? (float)ServedThisLevel / total
                : 0f;

            difficultyMessage = GetDifficultyMessage();

            state = LevelState.Results;
            Time.timeScale = 0f;
        }
    }

    private string GetDifficultyMessage()
    {
        if (successRate >= harderThreshold)
        {
            return "Next level: faster arrivals and less patience.";
        }

        if (successRate < easierThreshold)
        {
            return "Next level: slower arrivals and more patience.";
        }

        return "Next level: the same difficulty settings.";
    }

    private void ApplyDifficultyAdjustment()
    {
        float multiplier = 1f;

        if (successRate >= harderThreshold)
            multiplier = 0.9f;
        else if (successRate < easierThreshold)
            multiplier = 1.1f;

        if (Mathf.Approximately(multiplier, 1f))
            return;

        customerSpawner.spawnInterval = Mathf.Clamp(
            customerSpawner.spawnInterval * multiplier,
            2f,
            15f
        );

        customerSpawner.minPatience = Mathf.Clamp(
            customerSpawner.minPatience * multiplier,
            10f,
            90f
        );

        customerSpawner.maxPatience = Mathf.Clamp(
            customerSpawner.maxPatience * multiplier,
            customerSpawner.minPatience,
            120f
        );
    }

    private void StartNextLevel()
    {
        ApplyDifficultyAdjustment();

        servedAtStart = gameManager.CompletedOrders;
        lostAtStart = gameManager.LostCustomers;

        CurrentLevel++;

        bool wasUnlocked = cleaningStation.CleaningUnlocked;
        bool shouldUnlock = CurrentLevel >= cleaningUnlockLevel;

        cleaningStation.SetCleaningUnlocked(shouldUnlock);

        if (shouldUnlock && !wasUnlocked)
        {
            state = LevelState.CleaningTutorial;
            // Keep time paused until Continue is clicked.
        }
        else
        {
            ResumePlaying();
        }
    }

    private void ResumePlaying()
    {
        state = LevelState.Playing;
        Time.timeScale = 1f;
    }

    private void ReturnToMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    private void PrepareStyles()
    {
        if (titleStyle != null)
            return;

        titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.fontSize = 25;
        titleStyle.fontStyle = FontStyle.Bold;
        titleStyle.alignment = TextAnchor.MiddleCenter;
        titleStyle.normal.textColor =
            new Color(1f, 0.96f, 0.86f);

        textStyle = new GUIStyle(GUI.skin.label);
        textStyle.fontSize = 18;
        textStyle.wordWrap = true;
        textStyle.normal.textColor =
            new Color(1f, 0.96f, 0.86f);

        buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.fontSize = 18;
        buttonStyle.fontStyle = FontStyle.Bold;
    }

    private void OnGUI()
    {
        if (gameManager == null ||
            customerSpawner == null ||
            cleaningStation == null)
        {
            return;
        }

        PrepareStyles();

        Matrix4x4 oldMatrix = GUI.matrix;
        Color oldColor = GUI.color;
        int oldDepth = GUI.depth;

        // Draw above the other IMGUI displays.
        GUI.depth = -100;
        GUI.color = Color.white;

        // Keep this interface readable at different resolutions.
        float scale = Mathf.Min(
            Screen.width / 960f,
            Screen.height / 540f
        );

        GUI.matrix = Matrix4x4.TRS(
            new Vector3(
                (Screen.width - 960f * scale) / 2f,
                (Screen.height - 540f * scale) / 2f,
                0f
            ),
            Quaternion.identity,
            new Vector3(scale, scale, 1f)
        );

        if (state == LevelState.Playing)
        {
            GUI.Box(
                new Rect(12, 12, 235, 62),
                GUIContent.none
            );

            GUI.Label(
                new Rect(24, 18, 210, 25),
                "LEVEL " + CurrentLevel,
                textStyle
            );

            GUI.Label(
                new Rect(24, 43, 210, 25),
                "Served: " + ServedThisLevel +
                " / " + CurrentLevelGoal,
                textStyle
            );
        }
        else
        {
            GUI.ModalWindow(
                1001,
                new Rect(190, 65, 580, 410),
                DrawPopup,
                GUIContent.none
            );
        }

        GUI.matrix = oldMatrix;
        GUI.color = oldColor;
        GUI.depth = oldDepth;
    }

    private void DrawPopup(int windowId)
    {
        Color oldColor = GUI.color;

        GUI.color = new Color(0.12f, 0.18f, 0.27f);
        GUI.DrawTexture(
            new Rect(0, 0, 580, 410),
            Texture2D.whiteTexture
        );

        GUI.color = Color.white;

        if (state == LevelState.Results)
        {
            GUI.Label(
                new Rect(25, 20, 530, 45),
                "LEVEL " + CurrentLevel + " COMPLETE!",
                titleStyle
            );

            GUI.Label(
                new Rect(40, 85, 500, 35),
                "Customers served: " + ServedThisLevel,
                textStyle
            );

            GUI.Label(
                new Rect(40, 125, 500, 35),
                "Customers lost: " + LostThisLevel,
                textStyle
            );

            GUI.Label(
                new Rect(40, 165, 500, 35),
                "Success rate: " +
                Mathf.RoundToInt(successRate * 100f) + "%",
                textStyle
            );

            GUI.Label(
                new Rect(40, 215, 500, 60),
                difficultyMessage,
                textStyle
            );

            if (GUI.Button(
                new Rect(140, 295, 300, 45),
                "NEXT LEVEL",
                buttonStyle))
            {
                StartNextLevel();
            }

            if (GUI.Button(
                new Rect(140, 350, 300, 40),
                "MAIN MENU",
                buttonStyle))
            {
                ReturnToMenu();
            }
        }
        else
        {
            GUI.Label(
                new Rect(25, 20, 530, 45),
                "LET'S KEEP IT CLEAN!",
                titleStyle
            );

            GUI.Label(
                new Rect(40, 90, 500, 210),
                "Things are getting busy! From this level, " +
                "we need to wash the dishes too.\n\n" +
                "Go to the sink with empty hands and press SPACE. " +
                "Stay nearby until cleaning is finished.\n\n" +
                "If the sink fills up, we cannot prepare more food!",
                textStyle
            );

            if (GUI.Button(
                new Rect(140, 330, 300, 45),
                "CONTINUE",
                buttonStyle))
            {
                ResumePlaying();
            }
        }

        GUI.color = oldColor;
    }

    private void OnDestroy()
    {
        if (state != LevelState.Playing)
            Time.timeScale = 1f;
    }
}