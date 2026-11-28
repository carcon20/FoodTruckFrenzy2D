using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Collects dirty plates. When it is full, the cooking
// stations are blocked until every plate is clean.
public class CleaningStation : MonoBehaviour, StationProgress
{
    public Transform interactionPoint;
    public float interactionDistance = 1.2f;

    [Header("Plates")]
    public int maxPlates = 5;
    public float cleanTimePerPlate = 1.5f;

    [Header("Plate stack")]
    public Sprite plateSprite;            // dirty_plate
    public Transform stackPoint;          // where the bottom plate sits
    public float plateWidth = 0.5f;       // in world units
    public float plateSpacing = 0.06f;    // height between plates
    public float plateJitter = 0.03f;     // small sideways wobble
    public int plateSortingOrder = 11;    // the station itself is 10

    private readonly List<GameObject> plateStack = new List<GameObject>();
    private int platesBeingCleaned;

    public int DirtyPlates { get; private set; }
    public bool IsBusy { get; private set; }
    public float Progress { get; private set; }

    // True from the moment the station is full
    // until every plate is clean again.
    public bool IsBlocking { get; private set; }

    // Called by CustomerOrder for every delivered item.
    public void AddDirtyPlate()
    {
        DirtyPlates++;

        if (DirtyPlates >= maxPlates && !IsBlocking)
        {
            IsBlocking = true;
            Debug.Log("Cleaning station full! Cooking is blocked.");
        }
    }

    // Starts cleaning. The character needs
    // empty hands and must stand at the station.
    public bool TryStartCleaning(FoodCarrier character)
    {
        if (IsBusy || DirtyPlates <= 0 ||
            character == null || character.HasFood ||
            interactionPoint == null)
            return false;

        float distance = Vector2.Distance(
            character.transform.position,
            interactionPoint.position
        );

        if (distance > interactionDistance)
            return false;

        StartCoroutine(CleanAllPlates(character));
        return true;
    }

    private IEnumerator CleanAllPlates(FoodCarrier character)
    {
        IsBusy = true;

        // Plates that arrive while cleaning are left
        // for the next round.
        int platesToClean = DirtyPlates;
        platesBeingCleaned = platesToClean;

        Debug.Log("Cleaning " + platesToClean + " plates...");

        // More plates take longer.
        float duration = cleanTimePerPlate * platesToClean;
        float elapsed = 0f;
        Progress = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            Progress = Mathf.Clamp01(elapsed / duration);
            yield return null;
        }

        // Only counts if the character stayed at the station.
        if (character != null &&
            Vector2.Distance(character.transform.position,
                             interactionPoint.position) <= interactionDistance)
        {
            DirtyPlates = Mathf.Max(0, DirtyPlates - platesToClean);

            if (DirtyPlates == 0 && IsBlocking)
            {
                IsBlocking = false;
                Debug.Log("All plates clean. Cooking is possible again.");
            }
        }

        IsBusy = false;
    }

    private void Update()
    {
        UpdatePlateStack();
    }

    // How many plates to show right now. While cleaning,
    // plates disappear one by one as the circle fills.
    private int VisiblePlates()
    {
        if (!IsBusy)
            return DirtyPlates;

        int cleaned = Mathf.FloorToInt(Progress * platesBeingCleaned);
        return Mathf.Max(0, DirtyPlates - cleaned);
    }

    // Adds or removes plate sprites until the stack
    // matches the number of plates to show.
    private void UpdatePlateStack()
    {
        if (plateSprite == null || stackPoint == null)
            return;

        int wanted = VisiblePlates();

        while (plateStack.Count < wanted)
            plateStack.Add(CreatePlate(plateStack.Count));

        while (plateStack.Count > wanted)
        {
            int last = plateStack.Count - 1;
            Destroy(plateStack[last]);
            plateStack.RemoveAt(last);
        }
    }

    private GameObject CreatePlate(int index)
    {
        GameObject plate = new GameObject("Dirty Plate " + (index + 1));
        plate.transform.SetParent(stackPoint, false);

        SpriteRenderer sr = plate.AddComponent<SpriteRenderer>();
        sr.sprite = plateSprite;
        // Higher plates are drawn on top of lower ones.
        sr.sortingOrder = plateSortingOrder + index;

        // Same size on screen, whatever the image size
        // or the station's scale.
        float scale = plateWidth / plateSprite.bounds.size.x / stackPoint.lossyScale.x;
        plate.transform.localScale = new Vector3(scale, scale, 1f);

        // Each plate a bit higher, with a small fixed wobble
        // so the stack doesn't look perfectly straight.
        float wobble = Mathf.Sin(index * 12.9898f) * plateJitter;
        plate.transform.position = stackPoint.position
            + new Vector3(wobble, index * plateSpacing, 0f);

        return plate;
    }

    // Plate counter above the station.
    private void OnGUI()
    {
        if (Camera.main == null)
            return;

        Vector3 screen = Camera.main.WorldToScreenPoint(
            transform.position + Vector3.up * 1.2f
        );

        if (screen.z <= 0f)
            return;

        string text;

        if (IsBusy)
            text = "Cleaning...";
        else if (IsBlocking)
            text = "FULL " + DirtyPlates + "/" + maxPlates + ": clean!";
        else
            text = "Plates " + DirtyPlates + "/" + maxPlates;

        GUI.Box(
            new Rect(screen.x - 70f, Screen.height - screen.y, 140f, 24f),
            text
        );
    }
}
