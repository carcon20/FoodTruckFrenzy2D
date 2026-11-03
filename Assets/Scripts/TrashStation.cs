
using UnityEngine;

public class TrashStation : MonoBehaviour
{
    public Transform interactionPoint;
    public float interactionDistance = 1.2f;

    public bool TryDiscard(FoodCarrier character)
    {
        if (character == null || !character.HasFood)
            return false;

        if (interactionPoint == null)
            return false;

        float distance = Vector2.Distance(
            character.transform.position,
            interactionPoint.position
        );

        if (distance > interactionDistance)
            return false;

        character.RemoveFood();

        Debug.Log("Food discarded!");

        return true;
    }
}
