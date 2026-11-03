
using System.Collections;
using UnityEngine;

public class MilkshakeStation : MonoBehaviour
{
    public Transform interactionPoint;
    public GameObject milkshakePrefab;
    public float preparationTime = 1f;
    public float interactionDistance = 1.2f;

    public bool IsBusy { get; private set; }

    public bool TryPrepare(FoodCarrier character)
    {
        if (IsBusy || character == null || character.HasFood)
            return false;

        if (interactionPoint == null || milkshakePrefab == null)
            return false;

        if (character.holdPoint == null)
            return false;

        float distance = Vector2.Distance(
            character.transform.position,
            interactionPoint.position
        );

        if (distance > interactionDistance)
            return false;

        StartCoroutine(PrepareMilkshake(character));
        return true;
    }

    private IEnumerator PrepareMilkshake(FoodCarrier character)
    {
        IsBusy = true;
        Debug.Log("Preparing milkshake...");

        yield return new WaitForSeconds(preparationTime);

        if (character != null && interactionPoint != null)
        {
            float distance = Vector2.Distance(
                character.transform.position,
                interactionPoint.position
            );

            if (distance <= interactionDistance)
                character.TryReceiveFood(milkshakePrefab);
        }

        IsBusy = false;
    }
}
