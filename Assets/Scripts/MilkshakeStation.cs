
using System.Collections;
using UnityEngine;

public class MilkshakeStation : MonoBehaviour, StationProgress
{
    public Transform interactionPoint;
    public GameObject milkshakePrefab;
    public float preparationTime = 1f;
    public float interactionDistance = 1.2f;
    public CleaningStation cleaningStation;

    public bool IsBusy { get; private set; }
    public float Progress { get; private set; }

    public bool TryPrepare(FoodCarrier character)
    {
        if (cleaningStation != null && cleaningStation.IsBlocking)
            return false;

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

        // Count up instead of one long wait,
        // so the progress circle can follow along.
        float elapsed = 0f;
        Progress = 0f;

        while (elapsed < preparationTime)
        {
            elapsed += Time.deltaTime;
            Progress = Mathf.Clamp01(elapsed / preparationTime);
            yield return null;
        }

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
