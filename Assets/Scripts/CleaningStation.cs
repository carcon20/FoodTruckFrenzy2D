using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CleaningStation : MonoBehaviour, StationProgress
{
    public Transform interactionPoint;
    public float interactionDistance = 1.2f;

    [Header("Plates")]
    public int maxPlates = 5;
    public float cleanTimePerPlate = 1.5f;

    [Header("Plate stack")]
    public Sprite plateSprite;
    public Transform stackPoint;
    public float plateWidth = 0.5f;
    public float plateSpacing = 0.06f;
    public float plateJitter = 0.03f;
    public int plateSortingOrder = 11;

    [Header("Counter appearance")]
    public float counterWidth = 110f;
    public float counterOffsetY = 1.2f;

    public bool CleaningUnlocked { get; private set; } = true;
    public int DirtyPlates { get; private set; }
    public bool IsBusy { get; private set; }
    public float Progress { get; private set; }
    public bool IsBlocking { get; private set; }

    private readonly List<GameObject> plateStack =
        new List<GameObject>();

    private int platesBeingCleaned;
    private GUIStyle counterStyle;

    public void SetCleaningUnlocked(bool unlocked)
    {
        CleaningUnlocked = unlocked;

        if (!unlocked)
        {
            StopAllCoroutines();

            DirtyPlates = 0;
            IsBusy = false;
            Progress = 0f;
            IsBlocking = false;
            platesBeingCleaned = 0;

            foreach (GameObject plate in plateStack)
            {
                if (plate != null)
                    Destroy(plate);
            }

            plateStack.Clear();
        }
    }

    public void AddDirtyPlate()
    {
        if (!CleaningUnlocked)
            return;

        DirtyPlates++;

        if (DirtyPlates >= maxPlates && !IsBlocking)
        {
            IsBlocking = true;
            Debug.Log("Cleaning station full! Cooking is blocked.");
        }
    }

    public bool TryStartCleaning(FoodCarrier character)
    {
        if (!CleaningUnlocked || IsBusy || DirtyPlates <= 0 ||
            character == null || character.HasFood ||
            interactionPoint == null)
        {
            return false;
        }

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

        int platesToClean = DirtyPlates;
        platesBeingCleaned = platesToClean;

        Debug.Log("Cleaning " + platesToClean + " plates...");

        float duration = Mathf.Max(
            0.01f,
            cleanTimePerPlate * platesToClean
        );

        float elapsed = 0f;
        Progress = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            Progress = Mathf.Clamp01(elapsed / duration);
            yield return null;
        }

        if (character != null && interactionPoint != null &&
            Vector2.Distance(
                character.transform.position,
                interactionPoint.position
            ) <= interactionDistance)
        {
            DirtyPlates = Mathf.Max(
                0,
                DirtyPlates - platesToClean
            );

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
        if (CleaningUnlocked)
            UpdatePlateStack();
    }

    private int VisiblePlates()
    {
        if (!IsBusy)
            return DirtyPlates;

        int cleaned = Mathf.FloorToInt(
            Progress * platesBeingCleaned
        );

        return Mathf.Max(0, DirtyPlates - cleaned);
    }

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
        GameObject plate = new GameObject(
            "Dirty Plate " + (index + 1)
        );

        plate.transform.SetParent(stackPoint, false);

        SpriteRenderer sr = plate.AddComponent<SpriteRenderer>();
        sr.sprite = plateSprite;
        sr.sortingOrder = plateSortingOrder + index;

        float scale = plateWidth
            / plateSprite.bounds.size.x
            / stackPoint.lossyScale.x;

        plate.transform.localScale = new Vector3(
            scale, scale, 1f
        );

        float wobble = Mathf.Sin(index * 12.9898f)
            * plateJitter;

        plate.transform.position = stackPoint.position
            + new Vector3(wobble, index * plateSpacing, 0f);

        return plate;
    }

    private void OnGUI()
    {
        if (!CleaningUnlocked)
            return;

        Camera cam = Camera.main;

        if (cam == null)
            return;

        Vector3 screen = cam.WorldToScreenPoint(
            transform.position + Vector3.up * counterOffsetY
        );

        if (screen.z <= 0f)
            return;

        if (counterStyle == null)
        {
            counterStyle = new GUIStyle(GUI.skin.label);
            counterStyle.fontSize = 12;
            counterStyle.fontStyle = FontStyle.Bold;
            counterStyle.alignment = TextAnchor.MiddleCenter;
        }

        Color previousColor = GUI.color;
        GUI.color = Color.white;

        Color brown = new Color(0.32f, 0.23f, 0.17f);
        Color cream = new Color(1f, 0.96f, 0.86f);
        Color red = new Color(0.72f, 0.25f, 0.22f);
        Color blue = new Color(0.25f, 0.58f, 0.78f);

        float width = Mathf.Max(90f, counterWidth);
        float height = IsBusy ? 36f : 26f;
        float x = screen.x - width / 2f;
        float y = Screen.height - screen.y;

        DrawRect(
            new Rect(x + 2, y + 2, width, height),
            new Color(0f, 0f, 0f, 0.2f)
        );

        DrawRect(
            new Rect(x, y, width, height),
            IsBlocking && !IsBusy ? red : brown
        );

        DrawRect(
            new Rect(x + 2, y + 2, width - 4, height - 4),
            cream
        );

        string text;

        if (IsBusy)
        {
            text = "Cleaning...";
            counterStyle.normal.textColor = blue;
        }
        else if (IsBlocking)
        {
            text = "FULL  " + DirtyPlates + "/" + maxPlates;
            counterStyle.normal.textColor = red;
        }
        else
        {
            text = "Plates  " + DirtyPlates + "/" + maxPlates;
            counterStyle.normal.textColor = brown;
        }

        GUI.Label(
            new Rect(x + 4, y + 2, width - 8, 22),
            text,
            counterStyle
        );

        if (IsBusy)
        {
            float barWidth = width - 16f;

            DrawRect(
                new Rect(x + 8, y + 26, barWidth, 5),
                new Color(0.76f, 0.75f, 0.7f)
            );

            float fill = Mathf.Clamp01(Progress);

            if (fill > 0f)
            {
                DrawRect(
                    new Rect(x + 8, y + 26, barWidth * fill, 5),
                    blue
                );
            }
        }

        GUI.color = previousColor;
    }

    private void DrawRect(Rect rect, Color color)
    {
        Color previousColor = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previousColor;
    }
}