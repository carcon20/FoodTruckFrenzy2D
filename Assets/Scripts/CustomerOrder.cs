
using UnityEngine;

public class CustomerOrder : MonoBehaviour
{
    public enum CustomerState
    {
        Waiting,
        Served,
        Left
    }

    [Header("Interaction")]
    public Transform interactionPoint;
    public float interactionDistance = 1.5f;

    [Header("Order")]
    public FoodType firstProduct = FoodType.Burger;
    public FoodType secondProduct = FoodType.Fries;
    public FoodType thirdProduct = FoodType.Milkshake;

    [Range(1, 3)]
    public int productCount = 2;

    [Header("Patience")]
    public float maxPatience = 60f;

    public float RemainingPatience { get; private set; }
    public CustomerState State { get; private set; }

    private bool firstDelivered;
    private bool secondDelivered;
    private bool thirdDelivered;

    private CustomerSpawner spawner;

    public void Initialize(
        CustomerSpawner owner,
        FoodType first,
        FoodType second,
        FoodType third,
        int count,
        float patience)
    {
        spawner = owner;

        firstProduct = first;
        secondProduct = second;
        thirdProduct = third;

        productCount = Mathf.Clamp(count, 1, 3);

        maxPatience = patience;
        RemainingPatience = patience;

        firstDelivered = false;
        secondDelivered = false;
        thirdDelivered = false;

        State = CustomerState.Waiting;

        Debug.Log(
            "New order: " + firstProduct +
            (productCount >= 2 ? " + " + secondProduct : "") +
            (productCount >= 3 ? " + " + thirdProduct : "")
        );
    }

    private void Update()
    {
        if (State != CustomerState.Waiting)
            return;

        RemainingPatience -= Time.deltaTime;

        if (RemainingPatience <= 0f)
        {
            RemainingPatience = 0f;
            State = CustomerState.Left;

            Debug.Log("Customer left: no patience!");

            if (spawner != null)
                spawner.CustomerFinished(this, false);
        }
    }

    public int GetRemainingCount(FoodType type)
    {
        if (State != CustomerState.Waiting)
            return 0;

        int count = 0;

        if (!firstDelivered && firstProduct == type)
            count++;

        if (productCount >= 2 &&
            !secondDelivered &&
            secondProduct == type)
            count++;

        if (productCount >= 3 &&
            !thirdDelivered &&
            thirdProduct == type)
            count++;

        return count;
    }

    public bool IsProductNeeded(FoodType type)
    {
        return GetRemainingCount(type) > 0;
    }

    public bool TryGetNeededProduct(out FoodType type)
    {
        type = FoodType.Burger;

        if (State != CustomerState.Waiting)
            return false;

        if (!firstDelivered)
        {
            type = firstProduct;
            return true;
        }

        if (productCount >= 2 && !secondDelivered)
        {
            type = secondProduct;
            return true;
        }

        if (productCount >= 3 && !thirdDelivered)
        {
            type = thirdProduct;
            return true;
        }

        return false;
    }

    public bool TryDeliver(FoodCarrier character)
    {
        if (State != CustomerState.Waiting ||
            character == null ||
            !character.HasFood ||
            interactionPoint == null)
            return false;

        float distance = Vector2.Distance(
            character.transform.position,
            interactionPoint.position
        );

        if (distance > interactionDistance)
            return false;

        FoodItem item = character.CarriedItem;

        if (item == null)
            return false;

        FoodType type = item.foodType;

        if (!firstDelivered && firstProduct == type)
        {
            firstDelivered = true;
        }
        else if (productCount >= 2 &&
                 !secondDelivered &&
                 secondProduct == type)
        {
            secondDelivered = true;
        }
        else if (productCount >= 3 &&
                 !thirdDelivered &&
                 thirdProduct == type)
        {
            thirdDelivered = true;
        }
        else
        {
            return false;
        }

        character.RemoveFood();

        Debug.Log("Delivered: " + type);

        bool orderComplete =
            firstDelivered &&
            (productCount < 2 || secondDelivered) &&
            (productCount < 3 || thirdDelivered);

        if (orderComplete)
        {
            State = CustomerState.Served;

            Debug.Log("Order completed!");

            if (spawner != null)
                spawner.CustomerFinished(this, true);
        }

        return true;
    }

    private void OnGUI()
    {
        if (State != CustomerState.Waiting ||
            Camera.main == null)
            return;

        Vector3 screen = Camera.main.WorldToScreenPoint(
            transform.position + Vector3.up * 1.5f
        );

        if (screen.z <= 0f)
            return;

        float x = screen.x - 75f;
        float y = Screen.height - screen.y;

        GUI.Box(
            new Rect(x, y, 150, 110),
            "ORDER"
        );

        GUI.Label(
            new Rect(x + 8, y + 22, 135, 20),
            (firstDelivered ? "[OK] " : "[ ] ") +
            firstProduct
        );

        if (productCount >= 2)
        {
            GUI.Label(
                new Rect(x + 8, y + 42, 135, 20),
                (secondDelivered ? "[OK] " : "[ ] ") +
                secondProduct
            );
        }

        if (productCount >= 3)
        {
            GUI.Label(
                new Rect(x + 8, y + 62, 135, 20),
                (thirdDelivered ? "[OK] " : "[ ] ") +
                thirdProduct
            );
        }

        GUI.Label(
            new Rect(x + 8, y + 85, 135, 20),
            "Patience: " +
            Mathf.CeilToInt(RemainingPatience) + "s"
        );
    }
}
