
using System.Collections;
using UnityEngine;

public class FriesStation : MonoBehaviour
{
    public Transform interactionPoint;
    public GameObject friesPrefab;
    public float preparationTime = 1f;
    public float interactionDistance = 1.2f;

    public bool IsBusy { get; private set; }

    public bool TryPrepare(FoodCarrier character)
    {
        if (IsBusy || character == null || character.HasFood)
            return false;

        if (interactionPoint == null || friesPrefab == null)
            return false;

        if (character.holdPoint == null)
            return false;

        float distance = Vector2.Distance(
            character.transform.position,
            interactionPoint.position
        );

        if (distance > interactionDistance)
            return false;

        StartCoroutine(PrepareFries(character));
        return true;
    }

    private IEnumerator PrepareFries(FoodCarrier character)
    {
        IsBusy = true;
        Debug.Log("Preparing fries...");

        yield return new WaitForSeconds(preparationTime);

        if (character != null && interactionPoint != null)
        {
            float distance = Vector2.Distance(
                character.transform.position,
                interactionPoint.position
            );

            if (distance <= interactionDistance)
                character.TryReceiveFood(friesPrefab);
        }

        IsBusy = false;
    }
}
