
using UnityEngine;

public class FoodCarrier : MonoBehaviour
{
    public Transform holdPoint;

    private GameObject carriedFood;

    public bool HasFood => carriedFood != null;

    public FoodItem CarriedItem
    {
        get
        {
            if (carriedFood == null)
                return null;

            return carriedFood.GetComponent<FoodItem>();
        }
    }

    public bool TryReceiveFood(GameObject foodPrefab)
    {
        if (HasFood || holdPoint == null || foodPrefab == null)
            return false;

        carriedFood = Instantiate(foodPrefab, holdPoint);

        carriedFood.transform.localPosition = Vector3.zero;
        carriedFood.transform.localRotation = Quaternion.identity;

        return true;
    }

    public void RemoveFood()
    {
        if (!HasFood)
            return;

        Destroy(carriedFood);
        carriedFood = null;
    }
}
