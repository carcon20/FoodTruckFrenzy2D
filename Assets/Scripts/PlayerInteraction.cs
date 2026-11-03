
using UnityEngine;

[RequireComponent(typeof(FoodCarrier))]
public class PlayerInteraction : MonoBehaviour
{
    public BurgerStation burgerStation;
    public FriesStation friesStation;
    public MilkshakeStation milkshakeStation;
    public TrashStation trashStation;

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

        // Le joueur porte un aliment
        if (foodCarrier.HasFood)
        {
            // Essayer de livrer au client
            if (customerSpawner != null)
            {
                CustomerOrder customer =
                    customerSpawner.CurrentCustomer;

                if (customer != null)
                {
                    if (customer.TryDeliver(foodCarrier))
                        return;
                }
            }

            // Sinon essayer de jeter à la poubelle
            if (trashStation != null)
            {
                trashStation.TryDiscard(foodCarrier);
            }

            return;
        }

        // Le joueur a les mains vides
        if (burgerStation != null)
        {
            if (burgerStation.TryPrepare(foodCarrier))
                return;
        }

        if (friesStation != null)
        {
            if (friesStation.TryPrepare(foodCarrier))
                return;
        }

        if (milkshakeStation != null)
        {
            milkshakeStation.TryPrepare(foodCarrier);
        }
    }
}
