
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(FoodCarrier))]
public class AIEmployeeController : MonoBehaviour
{
    public CustomerSpawner customerSpawner;

    public BurgerStation burgerStation;
    public FriesStation friesStation;
    public MilkshakeStation milkshakeStation;
    public TrashStation trashStation;

    public FoodCarrier playerFoodCarrier;

    public float moveSpeed = 2f;
    public float stoppingDistance = 0.4f;

    private FoodCarrier foodCarrier;

    private void Awake()
    {
        foodCarrier = GetComponent<FoodCarrier>();
    }

    private void Start()
    {
        StartCoroutine(WorkLoop());
    }

    // The player's item is reserved for the most
    // urgent customer who needs that item.
    private CustomerOrder GetPlayerReservedCustomer()
    {
        if (customerSpawner == null ||
            playerFoodCarrier == null ||
            playerFoodCarrier.CarriedItem == null)
            return null;

        FoodType type =
            playerFoodCarrier.CarriedItem.foodType;

        CustomerOrder reserved = null;

        foreach (CustomerOrder customer
                 in customerSpawner.ActiveCustomers)
        {
            if (customer == null ||
                !customer.IsProductNeeded(type))
                continue;

            if (reserved == null ||
                customer.RemainingPatience <
                reserved.RemainingPatience)
            {
                reserved = customer;
            }
        }

        return reserved;
    }

    // Number of items not already handled
    // by the player.
    private int GetAvailableWork(
        CustomerOrder customer,
        FoodType type)
    {
        if (customer == null)
            return 0;

        int remaining =
            customer.GetRemainingCount(type);

        CustomerOrder reserved =
            GetPlayerReservedCustomer();

        if (reserved == customer &&
            playerFoodCarrier != null &&
            playerFoodCarrier.CarriedItem != null &&
            playerFoodCarrier.CarriedItem.foodType == type)
        {
            remaining--;
        }

        return Mathf.Max(0, remaining);
    }

    // Higher score = more urgent.
    // Waiting time matters much more than distance.
    private float CalculateUtility(
        CustomerOrder customer,
        Vector3 destination)
    {
        float distance = Vector2.Distance(
            transform.position,
            destination
        );

        return -customer.RemainingPatience * 10f
               - distance * 0.1f;
    }

    // Select the highest-priority preparation.
    private bool ChooseTask(
        out CustomerOrder chosenCustomer,
        out FoodType chosenFood)
    {
        chosenCustomer = null;
        chosenFood = FoodType.Burger;

        if (customerSpawner == null)
            return false;

        float bestScore = float.NegativeInfinity;

        foreach (CustomerOrder customer
                 in customerSpawner.ActiveCustomers)
        {
            if (customer == null)
                continue;

            foreach (FoodType type
                     in (FoodType[])System.Enum.GetValues(
                         typeof(FoodType)))
            {
                if (GetAvailableWork(customer, type) <= 0)
                    continue;

                Transform point = GetStationPoint(type);

                if (point == null)
                    continue;

                float score = CalculateUtility(
                    customer,
                    point.position
                );

                if (score > bestScore)
                {
                    bestScore = score;
                    chosenCustomer = customer;
                    chosenFood = type;
                }
            }
        }

        return chosenCustomer != null;
    }

    // Select an urgent customer needing
    // the item already carried by the AI.
    private CustomerOrder ChooseDeliveryCustomer(
        FoodType type)
    {
        if (customerSpawner == null)
            return null;

        CustomerOrder best = null;
        float bestScore = float.NegativeInfinity;

        foreach (CustomerOrder customer
                 in customerSpawner.ActiveCustomers)
        {
            if (customer == null ||
                customer.interactionPoint == null ||
                GetAvailableWork(customer, type) <= 0)
                continue;

            float score = CalculateUtility(
                customer,
                customer.interactionPoint.position
            );

            if (score > bestScore)
            {
                bestScore = score;
                best = customer;
            }
        }

        return best;
    }

    private IEnumerator WorkLoop()
    {
        while (true)
        {
            if (customerSpawner == null)
            {
                yield return null;
                continue;
            }

            // CASE 1: AI already carries food.
            // Serving is preferred over preparing.
            if (foodCarrier.HasFood)
            {
                FoodItem item = foodCarrier.CarriedItem;

                if (item == null)
                {
                    foodCarrier.RemoveFood();
                    yield return null;
                    continue;
                }

                FoodType type = item.foodType;

                CustomerOrder target =
                    ChooseDeliveryCustomer(type);

                
if (target == null)
{
    // No customer currently needs this food.
    // Go to the trash station instead of
    // making the food disappear instantly.

    if (trashStation == null ||
        trashStation.interactionPoint == null)
    {
        Debug.LogWarning(
            "AI: TrashStation is not assigned!"
        );

        yield return new WaitForSeconds(0.2f);
        continue;
    }

    Debug.Log(
        "AI: No customer needs " + type +
        ". Going to trash."
    );

    yield return MoveTo(
        trashStation.interactionPoint.position
    );

    // A new customer may have arrived while
    // the AI was walking to the trash.
    CustomerOrder newTarget =
        ChooseDeliveryCustomer(type);

    if (newTarget != null)
    {
        Debug.Log(
            "AI: Food needed again. Keeping it!"
        );

        continue;
    }

    // Discard using the actual trash station
    bool discarded = trashStation.TryDiscard(
        foodCarrier
    );

    if (discarded)
    {
        Debug.Log("AI discarded: " + type);
    }

    yield return null;
    continue;
}


                
                yield return MoveToCustomer(target, type);


                // Customer may have left while moving.
                if (target != null &&
                    GetAvailableWork(target, type) > 0)
                {
                    target.TryDeliver(foodCarrier);
                }

                yield return null;
                continue;
            }

            // CASE 2: Find the most useful task.
            CustomerOrder customer;
            FoodType neededFood;

            if (!ChooseTask(out customer, out neededFood))
            {
                yield return new WaitForSeconds(0.2f);
                continue;
            }

            Transform stationPoint =
                GetStationPoint(neededFood);

            if (stationPoint == null)
            {
                yield return null;
                continue;
            }

            Debug.Log(
                "AI selected " + neededFood +
                " for customer with " +
                Mathf.CeilToInt(customer.RemainingPatience) +
                "s remaining"
            );

            // Travel to the workstation.
            yield return MoveTo(stationPoint.position);

            if (customer == null ||
                GetAvailableWork(customer, neededFood) <= 0)
                continue;

            // Wait while the workstation is occupied.
            while (IsStationBusy(neededFood))
            {
                if (customer == null ||
                    GetAvailableWork(customer, neededFood) <= 0)
                    break;

                yield return null;
            }

            if (customer == null ||
                GetAvailableWork(customer, neededFood) <= 0)
                continue;

            // Prepare the selected item.
            bool started = TryPrepare(neededFood);

            if (!started)
            {
                yield return new WaitForSeconds(0.2f);
                continue;
            }

            Debug.Log("AI preparing: " + neededFood);

            while (IsStationBusy(neededFood))
                yield return null;

            // Go back to task selection / delivery.
            yield return null;
        }
    }

    private Transform GetStationPoint(FoodType type)
    {
        switch (type)
        {
            case FoodType.Burger:
                return burgerStation != null
                    ? burgerStation.interactionPoint : null;

            case FoodType.Fries:
                return friesStation != null
                    ? friesStation.interactionPoint : null;

            case FoodType.Milkshake:
                return milkshakeStation != null
                    ? milkshakeStation.interactionPoint : null;
        }

        return null;
    }

    private bool IsStationBusy(FoodType type)
    {
        switch (type)
        {
            case FoodType.Burger:
                return burgerStation != null
                    && burgerStation.IsBusy;

            case FoodType.Fries:
                return friesStation != null
                    && friesStation.IsBusy;

            case FoodType.Milkshake:
                return milkshakeStation != null
                    && milkshakeStation.IsBusy;
        }

        return false;
    }

    private bool TryPrepare(FoodType type)
    {
        switch (type)
        {
            case FoodType.Burger:
                return burgerStation != null
                    && burgerStation.TryPrepare(foodCarrier);

            case FoodType.Fries:
                return friesStation != null
                    && friesStation.TryPrepare(foodCarrier);

            case FoodType.Milkshake:
                return milkshakeStation != null
                    && milkshakeStation.TryPrepare(foodCarrier);
        }

        return false;
    }

    private IEnumerator MoveTo(Vector3 destination)
    {
        destination.z = transform.position.z;

        while (Vector2.Distance(
            transform.position,
            destination
        ) > stoppingDistance)
        {
            transform.position = Vector3.MoveTowards(
                transform.position,
                destination,
                moveSpeed * Time.deltaTime
            );

            yield return null;
        }
    }

private IEnumerator MoveToCustomer(
    CustomerOrder target,
    FoodType foodType)
{
    while (true)
    {
        // Stop if the customer has left
        if (target == null)
        {
            Debug.Log("AI: Customer left! Stopping delivery.");
            yield break;
        }

        // Stop if this customer no longer needs the food
        if (GetAvailableWork(target, foodType) <= 0)
        {
            Debug.Log("AI: Food no longer needed. Changing task.");
            yield break;
        }

        // Check the interaction point
        if (target.interactionPoint == null)
        {
            Debug.LogWarning("AI: Customer has no interaction point!");
            yield break;
        }

        Vector3 destination = target.interactionPoint.position;
        destination.z = transform.position.z;

        float distance = Vector2.Distance(
            transform.position,
            destination
        );

        // We reached the customer
        if (distance <= stoppingDistance)
            yield break;

        // Move towards the customer
        transform.position = Vector3.MoveTowards(
            transform.position,
            destination,
            moveSpeed * Time.deltaTime
        );

        yield return null;
    }
}


}
