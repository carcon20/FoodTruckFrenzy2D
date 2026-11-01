using System.Collections;
using UnityEngine;

public class BurgerStation : MonoBehaviour
{
    public Transform interactionPoint;
    public GameObject burgerPrefab;
    public float preparationTime = 1f;
    public float interactionDistance = 1.2f;

    public bool IsBusy { get; private set; }

    public bool TryPrepare(FoodCarrier character)
    {
        if (IsBusy || character == null || character.HasFood)
            return false;

        if (interactionPoint == null || burgerPrefab == null)
            return false;

        if (character.holdPoint == null)
            return false;

        float distance = Vector2.Distance(
            character.transform.position,
            interactionPoint.position
        );

        if (distance > interactionDistance)
            return false;

        StartCoroutine(PrepareBurger(character));
        return true;
    }

    private IEnumerator PrepareBurger(FoodCarrier character)
    {
        IsBusy = true;
        Debug.Log("Preparing burger...");

        yield return new WaitForSeconds(preparationTime);

        if (character != null)
        {
            float distance = Vector2.Distance(
                character.transform.position,
                interactionPoint.position
            );

            if (distance <= interactionDistance)
                character.TryReceiveFood(burgerPrefab);
        }

        IsBusy = false;
    }
}