
using UnityEngine;

[RequireComponent(typeof(FoodCarrier))]
public class PlayerInteraction : MonoBehaviour
{
    public BurgerStation burgerStation;
    public FriesStation friesStation;
    public MilkshakeStation milkshakeStation;
    public TrashStation trashStation;
    public CleaningStation cleaningStation;

    public CustomerSpawner customerSpawner;

    private FoodCarrier foodCarrier;

    private void Awake()
    {
        foodCarrier = GetComponent<FoodCarrier>();
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Space))
            return;

        if (foodCarrier.HasFood)
        {
            // Deliver to a nearby customer
            CustomerOrder target = FindNearbyCustomer();

            if (target != null)
            {
                if (target.TryDeliver(foodCarrier))
                    return;
            }

            // Discard food if near the trash station
            if (trashStation != null)
                trashStation.TryDiscard(foodCarrier);

            return;
        }

        // Clean a plate when standing at the cleaning station.
        if (cleaningStation != null && cleaningStation.TryStartCleaning(foodCarrier))
            return;

        // Prepare food
        if (burgerStation != null &&
            burgerStation.TryPrepare(foodCarrier))
            return;

        if (friesStation != null &&
            friesStation.TryPrepare(foodCarrier))
            return;

        if (milkshakeStation != null)
            milkshakeStation.TryPrepare(foodCarrier);
    }

    private CustomerOrder FindNearbyCustomer()
    {
        if (customerSpawner == null ||
            foodCarrier.CarriedItem == null)
            return null;

        CustomerOrder nearest = null;
        float bestDistance = float.MaxValue;

        FoodType type =
            foodCarrier.CarriedItem.foodType;

        foreach (CustomerOrder customer
                 in customerSpawner.ActiveCustomers)
        {
            if (customer == null ||
                customer.interactionPoint == null ||
                !customer.IsProductNeeded(type))
                continue;

            float distance = Vector2.Distance(
                transform.position,
                customer.interactionPoint.position
            );

            if (distance <= customer.interactionDistance &&
                distance < bestDistance)
            {
                nearest = customer;
                bestDistance = distance;
            }
        }

        return nearest;
    }
}
