using UnityEngine;

public class GameManager : MonoBehaviour
{
    [Header("Scoring")]
    public int pointsPerOrder = 100;
    public int maxPatienceBonus = 50;

    [Header("Panel appearance")]
    public float panelWidth = 175f;
    public float panelMargin = 12f;

    public int Score { get; private set; }
    public int CompletedOrders { get; private set; }
    public int LostCustomers { get; private set; }

    public float AverageWaitTime
    {
        get
        {
            if (CompletedOrders == 0)
                return 0f;

            return totalWaitTime / CompletedOrders;
        }
    }

    private float totalWaitTime;

    private GUIStyle headingStyle;
    private GUIStyle scoreStyle;
    private GUIStyle labelStyle;
    private GUIStyle valueStyle;

    public void RegisterCompletedOrder(
        float waitTime,
        float remainingPatience,
        float maxPatience)
    {
        CompletedOrders++;

        totalWaitTime += Mathf.Max(0f, waitTime);

        float patienceRatio = maxPatience > 0f
            ? Mathf.Clamp01(remainingPatience / maxPatience)
            : 0f;

        int bonus = Mathf.RoundToInt(
            patienceRatio * maxPatienceBonus
        );

        int earnedPoints = pointsPerOrder + bonus;

        Score += earnedPoints;

        Debug.Log(
            "Order completed! +" + earnedPoints +
            " points. Total score: " + Score
        );
    }

    public void RegisterLostCustomer()
    {
        LostCustomers++;

        Debug.Log(
            "Customer lost! Total lost: " + LostCustomers
        );
    }

    private void OnGUI()
    {
        PrepareStyles();

        Color previousColor = GUI.color;
        GUI.color = Color.white;

        float width = Mathf.Max(150f, panelWidth);
        float height = 158f;
        float x = Screen.width - width - panelMargin;
        float y = panelMargin;

        Color border = new Color(0.32f, 0.23f, 0.17f);
        Color cream = new Color(1f, 0.96f, 0.86f);
        Color brown = new Color(0.32f, 0.23f, 0.17f);
        Color green = new Color(0.2f, 0.5f, 0.24f);
        Color red = new Color(0.72f, 0.25f, 0.22f);

        // Shadow.
        DrawRect(
            new Rect(x + 3, y + 3, width, height),
            new Color(0f, 0f, 0f, 0.2f)
        );

        // Border and background.
        DrawRect(new Rect(x, y, width, height), border);

        DrawRect(
            new Rect(x + 2, y + 2, width - 4, height - 4),
            cream
        );

        GUI.Label(
            new Rect(x + 12, y + 8, width - 24, 20),
            "SCORE",
            headingStyle
        );

        GUI.Label(
            new Rect(x + 12, y + 27, width - 24, 35),
            Score.ToString(),
            scoreStyle
        );

        DrawRect(
            new Rect(x + 12, y + 67, width - 24, 1),
            new Color(0.82f, 0.74f, 0.6f)
        );

        DrawStatRow(
            x, y + 77, width,
            "Served", CompletedOrders.ToString(), green
        );

        DrawStatRow(
            x, y + 101, width,
            "Lost", LostCustomers.ToString(), red
        );

        DrawStatRow(
            x, y + 125, width,
            "Avg. wait", AverageWaitTime.ToString("F1") + "s",
            brown
        );

        GUI.color = previousColor;
    }

    private void PrepareStyles()
    {
        if (headingStyle != null)
            return;

        Color brown = new Color(0.32f, 0.23f, 0.17f);

        headingStyle = new GUIStyle(GUI.skin.label);
        headingStyle.fontSize = 11;
        headingStyle.fontStyle = FontStyle.Bold;
        headingStyle.normal.textColor = brown;

        scoreStyle = new GUIStyle(GUI.skin.label);
        scoreStyle.fontSize = 28;
        scoreStyle.fontStyle = FontStyle.Bold;
        scoreStyle.normal.textColor = brown;

        labelStyle = new GUIStyle(GUI.skin.label);
        labelStyle.fontSize = 12;
        labelStyle.alignment = TextAnchor.MiddleLeft;
        labelStyle.normal.textColor = brown;

        valueStyle = new GUIStyle(GUI.skin.label);
        valueStyle.fontSize = 13;
        valueStyle.fontStyle = FontStyle.Bold;
        valueStyle.alignment = TextAnchor.MiddleRight;
    }

    private void DrawStatRow(
        float x,
        float y,
        float width,
        string label,
        string value,
        Color color)
    {
        DrawRect(
            new Rect(x + 12, y + 7, 6, 6),
            color
        );

        GUI.Label(
            new Rect(x + 25, y, width - 85, 20),
            label,
            labelStyle
        );

        valueStyle.normal.textColor = color;

        GUI.Label(
            new Rect(x + width - 65, y, 52, 20),
            value,
            valueStyle
        );
    }

    private void DrawRect(Rect rect, Color color)
    {
        Color previousColor = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previousColor;
    }
}