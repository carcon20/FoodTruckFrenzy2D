using UnityEngine;

[RequireComponent(typeof(FoodCarrier))]
public class PlayerInteraction : MonoBehaviour
{
    public BurgerStation burgerStation;

    private FoodCarrier foodCarrier;

    private void Awake()
    {
        foodCarrier = GetComponent<FoodCarrier>();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space)
            && burgerStation != null)
        {
            burgerStation.TryPrepare(foodCarrier);
        }
    }
}