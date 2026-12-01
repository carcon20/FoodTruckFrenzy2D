using UnityEngine;

// Everything the behavior tree needs: scene references,
// the Utility AI scoring, and what the tree picked.
[RequireComponent(typeof(FoodCarrier))]
public class EmployeeContext : MonoBehaviour
{
    [Header("Scene references")]
    public CustomerSpawner customerSpawner;
    public BurgerStation burgerStation;
    public FriesStation friesStation;
    public MilkshakeStation milkshakeStation;
    public TrashStation trashStation;
    public FoodCarrier playerFoodCarrier;
    public CleaningStation cleaningStation;

    [Header("Movement")]
    public float moveSpeed = 2f;
    public float stoppingDistance = 0.4f;

    [Header("Utility weights (add up to 1)")]
    public float patienceWeight = 0.8f;
    public float prepTimeWeight = 0.15f;
    public float distanceWeight = 0.05f;

    // A walk this long counts as "as far as it gets".
    public float maxDistance = 12f;

    public FoodCarrier Carrier { get; private set; }

    // Set by PickCookTask / FindCustomerForFood,
    // read by the steps that come after them.
    public CustomerOrder TargetCustomer { get; private set; }
    public FoodType TargetFood { get; private set; }

    private void Awake()
    {
        Carrier = GetComponent<FoodCarrier>();
    }

    // ===== Preparing =====

    // Utility AI: pick the most urgent item to cook.
    // Returns false when there is nothing to cook.
    public bool PickCookTask()
    {
        TargetCustomer = null;

        if (Carrier.HasFood)
            return false;

        if (cleaningStation != null && cleaningStation.IsBlocking)
            return false;    

        CustomerOrder customer;
        FoodType food;

        if (!ChooseCookTask(out customer, out food))
            return false;

        TargetCustomer = customer;
        TargetFood = food;
        return true;
    }

    // Is the picked item still worth cooking?
    public bool IsCookTaskValid()
    {
        return !Carrier.HasFood
            && TargetCustomer != null
            && GetAvailableWork(TargetCustomer, TargetFood) > 0;
    }

    public Vector3 StationPosition
    {
        get { return GetStationPoint(TargetFood).position; }
    }

    // ===== Serving =====

    // Utility AI: the most urgent customer who needs
    // the item the employee is holding.
    // Returns false when nobody needs it.
    public bool FindCustomerForFood()
    {
        TargetCustomer = null;

        if (!Carrier.HasFood || Carrier.CarriedItem == null)
            return false;

        TargetFood = Carrier.CarriedItem.foodType;
        TargetCustomer = ChooseDeliveryCustomer(TargetFood);

        return TargetCustomer != null;
    }

    // Does the target customer still want this item?
    public bool IsDeliveryValid()
    {
        return Carrier.HasFood
            && TargetCustomer != null
            && GetAvailableWork(TargetCustomer, TargetFood) > 0;
    }

    // Keeps the delivery going if there is still another customer who needs the item.
    public bool KeepDeliveryTarget()
    {
        if (IsDeliveryValid())
            return true;

        return FindCustomerForFood();
    }

    // ===== Cleaning =====

    // Are there dirty plates, and no customers?
    public bool NeedsCleaning()
    {
        if (cleaningStation == null ||
            cleaningStation.interactionPoint == null ||
            cleaningStation.DirtyPlates <= 0 ||
            Carrier.HasFood)
            return false;

        // Station full: cleaning is the only way forward.
        if (cleaningStation.IsBlocking)
            return true;

        // Otherwise only in spare time: when no customer
        // needs anything the employee could cook.
        return !HasCookWork();
    }

    // Is there anything the employee could cook right now?
    public bool HasCookWork()
    {
        CustomerOrder customer;
        FoodType food;
        return ChooseCookTask(out customer, out food);
    }

        public Vector3 CleaningPosition
    {
        get { return cleaningStation.interactionPoint.position; }
    }

    // ===== Movement =====

    // Moves one frame towards the destination.
    // Returns true once it has arrived.
    public bool StepTowards(Vector3 destination)
    {
        destination.z = transform.position.z;

        if (Vector2.Distance(transform.position, destination)
            <= stoppingDistance)
            return true;

        transform.position = Vector3.MoveTowards(
            transform.position,
            destination,
            moveSpeed * Time.deltaTime
        );

        return false;
    }

    // ===== Copied from AIEmployeeController =====

    // The player's item is reserved for the most
    // urgent customer who needs that item.
    private CustomerOrder GetPlayerReservedCustomer()
    {
        if (customerSpawner == null ||
            playerFoodCarrier == null ||
            playerFoodCarrier.CarriedItem == null)
            return null;

        FoodType type = playerFoodCarrier.CarriedItem.foodType;
        CustomerOrder reserved = null;

        foreach (CustomerOrder customer in customerSpawner.ActiveCustomers)
        {
            if (customer == null || !customer.IsProductNeeded(type))
                continue;

            if (reserved == null ||
                customer.RemainingPatience < reserved.RemainingPatience)
                reserved = customer;
        }

        return reserved;
    }

    // Number of items not already handled by the player.
    private int GetAvailableWork(CustomerOrder customer, FoodType type)
    {
        if (customer == null)
            return 0;

        int remaining = customer.GetRemainingCount(type);

        if (GetPlayerReservedCustomer() == customer &&
            playerFoodCarrier.CarriedItem != null &&
            playerFoodCarrier.CarriedItem.foodType == type)
            remaining--;

        return Mathf.Max(0, remaining);
    }

    // Higher score = more urgent.
    // U = 1 - 0.8 * patience - 0.15 * prepTime - 0.05 * distance
    private float CalculateUtility(CustomerOrder customer, Vector3 destination, float prepTime)
    {
        float patience = NormalizePatience(customer.RemainingPatience);
        float prep = NormalizePrepTime(prepTime);
        float distance = Mathf.Clamp01(
            Vector2.Distance(transform.position, destination) / maxDistance);

        return 1f
            - patienceWeight * patience
            - prepTimeWeight * prep
            - distanceWeight * distance;
    }

    // 0 = no patience left, 1 = the most patience a customer can have.
    // Uses the spawner's maximum, so 5 seconds left is
    // equally urgent for every customer.
    private float NormalizePatience(float remainingPatience)
    {
        if (customerSpawner == null || customerSpawner.maxPatience <= 0f)
            return 0f;

        return Mathf.Clamp01(remainingPatience / customerSpawner.maxPatience);
    }

    // 0 = instant, 1 = the slowest station.
    private float NormalizePrepTime(float prepTime)
    {
        float slowest = Mathf.Max(
            GetPrepTime(FoodType.Burger),
            GetPrepTime(FoodType.Fries),
            GetPrepTime(FoodType.Milkshake)
        );

        if (slowest <= 0f)
            return 0f;

        return Mathf.Clamp01(prepTime / slowest);
    }

    private float GetPrepTime(FoodType type)
    {
        switch (type)
        {
            case FoodType.Burger:
                return burgerStation != null ? burgerStation.preparationTime : 0f;
            case FoodType.Fries:
                return friesStation != null ? friesStation.preparationTime : 0f;
            case FoodType.Milkshake:
                return milkshakeStation != null ? milkshakeStation.preparationTime : 0f;
        }

        return 0f;
    }

    // Was ChooseTask in AIEmployeeController.
    private bool ChooseCookTask(
        out CustomerOrder chosenCustomer,
        out FoodType chosenFood)
    {
        chosenCustomer = null;
        chosenFood = FoodType.Burger;

        if (customerSpawner == null)
            return false;

        float bestScore = float.NegativeInfinity;

        foreach (CustomerOrder customer in customerSpawner.ActiveCustomers)
        {
            if (customer == null)
                continue;

            foreach (FoodType type in
                     (FoodType[])System.Enum.GetValues(typeof(FoodType)))
            {
                if (GetAvailableWork(customer, type) <= 0)
                    continue;

                Transform point = GetStationPoint(type);

                if (point == null)
                    continue;

                float score = CalculateUtility(customer, point.position, GetPrepTime(type));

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

    // The most urgent customer who needs this item.
    private CustomerOrder ChooseDeliveryCustomer(FoodType type)
    {
        if (customerSpawner == null)
            return null;

        CustomerOrder best = null;
        float bestScore = float.NegativeInfinity;

        foreach (CustomerOrder customer in customerSpawner.ActiveCustomers)
        {
            if (customer == null ||
                customer.interactionPoint == null ||
                GetAvailableWork(customer, type) <= 0)
                continue;

            float score = CalculateUtility(
                customer,
                customer.interactionPoint.position, 0f
            );

            if (score > bestScore)
            {
                bestScore = score;
                best = customer;
            }
        }

        return best;
    }

    private Transform GetStationPoint(FoodType type)
    {
        switch (type)
        {
            case FoodType.Burger:
                return burgerStation != null ? burgerStation.interactionPoint : null;
            case FoodType.Fries:
                return friesStation != null ? friesStation.interactionPoint : null;
            case FoodType.Milkshake:
                return milkshakeStation != null ? milkshakeStation.interactionPoint : null;
        }

        return null;
    }

    // Now public: used by the tree.
    public bool IsStationBusy(FoodType type)
    {
        switch (type)
        {
            case FoodType.Burger:
                return burgerStation != null && burgerStation.IsBusy;
            case FoodType.Fries:
                return friesStation != null && friesStation.IsBusy;
            case FoodType.Milkshake:
                return milkshakeStation != null && milkshakeStation.IsBusy;
        }

        return false;
    }

    // Now public: used by the tree.
    public bool TryPrepare(FoodType type)
    {
        switch (type)
        {
            case FoodType.Burger:
                return burgerStation != null && burgerStation.TryPrepare(Carrier);
            case FoodType.Fries:
                return friesStation != null && friesStation.TryPrepare(Carrier);
            case FoodType.Milkshake:
                return milkshakeStation != null && milkshakeStation.TryPrepare(Carrier);
        }

        return false;
    }
}
