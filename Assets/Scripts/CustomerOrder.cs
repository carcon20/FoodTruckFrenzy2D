
using UnityEngine;

public class CustomerOrder : MonoBehaviour
{
    public Transform interactionPoint;
    public float interactionDistance = 1.5f;

    public FoodType firstProduct = FoodType.Burger;
    public FoodType secondProduct = FoodType.Milkshake;

    private bool firstDelivered;
    private bool secondDelivered;
    private bool completed;

    private CustomerSpawner spawner;

    public void Initialize(CustomerSpawner owner)
    {
        spawner = owner;

        firstDelivered = false;
        secondDelivered = false;
        completed = false;

        Debug.Log("New customer order: "
            + firstProduct + " + " + secondProduct);
    }

    public bool TryDeliver(FoodCarrier character)
    {
        if (completed || character == null || !character.HasFood)
            return false;

        if (interactionPoint == null)
            return false;

        float distance = Vector2.Distance(
            character.transform.position,
            interactionPoint.position
        );

        if (distance > interactionDistance)
            return false;

        FoodItem item = character.CarriedItem;

        if (item == null)
        {
            Debug.LogWarning("FoodItem component missing!");
            return false;
        }

        FoodType deliveredType = item.foodType;

        if (!firstDelivered && deliveredType == firstProduct)
        {
            firstDelivered = true;
        }
        else if (!secondDelivered && deliveredType == secondProduct)
        {
            secondDelivered = true;
        }
        else
        {
            Debug.Log("Customer did not order this item!");
            return false;
        }

        character.RemoveFood();

        Debug.Log("Delivered: " + deliveredType);

        if (firstDelivered && secondDelivered)
        {
            CompleteOrder();
        }

        return true;
    }

    private void CompleteOrder()
    {
        completed = true;

        Debug.Log("Order completed!");

        if (spawner != null)
            spawner.CustomerCompleted(this);
    }

    private void OnGUI()
    {
        if (completed)
            return;

        GUI.Box(
            new Rect(15, 15, 270, 105),
            "CUSTOMER ORDER"
        );

        GUI.Label(
            new Rect(30, 45, 240, 25),
            (firstDelivered ? "[OK] " : "[ ] ")
            + firstProduct
        );

        GUI.Label(
            new Rect(30, 75, 240, 25),
            (secondDelivered ? "[OK] " : "[ ] ")
            + secondProduct
        );
    }
}
