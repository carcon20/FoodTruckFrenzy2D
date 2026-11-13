
using UnityEngine;

public class GameManager : MonoBehaviour
{
    [Header("Scoring")]
    public int pointsPerOrder = 100;
    public int maxPatienceBonus = 50;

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

    // Called when an order is completed.
    public void RegisterCompletedOrder(
        float waitTime,
        float remainingPatience,
        float maxPatience)
    {
        CompletedOrders++;

        totalWaitTime += Mathf.Max(0f, waitTime);

        float patienceRatio = maxPatience > 0f
            ? Mathf.Clamp01(
                remainingPatience / maxPatience
            )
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

    // Called when a customer leaves without
    // receiving the full order.
    public void RegisterLostCustomer()
    {
        LostCustomers++;

        Debug.Log(
            "Customer lost! Total lost: " +
            LostCustomers
        );
    }

    private void OnGUI()
    {
        GUI.Box(
            new Rect(
                Screen.width - 220,
                10,
                210,
                130
            ),
            "GAME STATS"
        );

        GUI.Label(
            new Rect(Screen.width - 205, 35, 190, 20),
            "Score: " + Score
        );

        GUI.Label(
            new Rect(Screen.width - 205, 58, 190, 20),
            "Completed: " + CompletedOrders
        );

        GUI.Label(
            new Rect(Screen.width - 205, 81, 190, 20),
            "Lost: " + LostCustomers
        );

        GUI.Label(
            new Rect(Screen.width - 205, 104, 190, 20),
            "Avg wait: " +
            AverageWaitTime.ToString("F1") + "s"
        );
    }
}
