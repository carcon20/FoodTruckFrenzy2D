using UnityEngine;

public class CustomerOrder : MonoBehaviour
{
    public enum CustomerState
    {
        Waiting,
        Served,
        Left
    }

    [Header("Interaction")]
    public Transform interactionPoint;
    public float interactionDistance = 1.5f;

    [Header("Order")]
    public FoodType firstProduct = FoodType.Burger;
    public FoodType secondProduct = FoodType.Fries;
    public FoodType thirdProduct = FoodType.Milkshake;

    [Range(1, 3)]
    public int productCount = 2;

    [Header("Patience")]
    public float maxPatience = 60f;

    [Header("Order icons")]
    public Sprite burgerIcon;
    public Sprite friesIcon;
    public Sprite milkshakeIcon;

    [Header("Order appearance")]
    public float iconSize = 22f;
    public float cardGapAboveHead = 6f;

    public float RemainingPatience { get; private set; }
    public CustomerState State { get; private set; }

    private bool firstDelivered;
    private bool secondDelivered;
    private bool thirdDelivered;
    private bool showCardBelow;

    private CustomerSpawner spawner;
    private GUIStyle fallbackStyle;

    public void Initialize(
        CustomerSpawner owner,
        FoodType first,
        FoodType second,
        FoodType third,
        int count,
        float patience)
    {
        spawner = owner;

        firstProduct = first;
        secondProduct = second;
        thirdProduct = third;

        productCount = Mathf.Clamp(count, 1, 3);

        maxPatience = patience;
        RemainingPatience = patience;

        firstDelivered = false;
        secondDelivered = false;
        thirdDelivered = false;

        State = CustomerState.Waiting;

        SetCardPlacement(owner);

        Debug.Log(
            "New order: " + firstProduct +
            (productCount >= 2 ? " + " + secondProduct : "") +
            (productCount >= 3 ? " + " + thirdProduct : "")
        );
    }

    private void SetCardPlacement(CustomerSpawner owner)
    {
        showCardBelow = false;

        if (owner == null || owner.customerSlots == null)
            return;

        // Find the slot this customer was spawned at.
        Transform closestSlot = null;
        float closestDistance = float.PositiveInfinity;

        foreach (Transform slot in owner.customerSlots)
        {
            if (slot == null)
                continue;

            float distance = Vector2.Distance(
                transform.position,
                slot.position
            );

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closestSlot = slot;
            }
        }

        if (closestSlot == null)
            return;

        // Identify the middle by position, regardless of list order.
        int slotsToLeft = 0;
        int slotsToRight = 0;

        foreach (Transform slot in owner.customerSlots)
        {
            if (slot == null || slot == closestSlot)
                continue;

            if (slot.position.x < closestSlot.position.x)
                slotsToLeft++;
            else if (slot.position.x > closestSlot.position.x)
                slotsToRight++;
        }

        showCardBelow = slotsToLeft == 1 && slotsToRight == 1;
    }

    private void Update()
    {
        if (State != CustomerState.Waiting)
            return;

        RemainingPatience -= Time.deltaTime;

        if (RemainingPatience <= 0f)
        {
            RemainingPatience = 0f;
            State = CustomerState.Left;

            Debug.Log("Customer left: no patience!");

            if (spawner != null)
                spawner.CustomerFinished(this, false);
        }
    }

    public int GetRemainingCount(FoodType type)
    {
        if (State != CustomerState.Waiting)
            return 0;

        int count = 0;

        if (!firstDelivered && firstProduct == type)
            count++;

        if (productCount >= 2 &&
            !secondDelivered &&
            secondProduct == type)
        {
            count++;
        }

        if (productCount >= 3 &&
            !thirdDelivered &&
            thirdProduct == type)
        {
            count++;
        }

        return count;
    }

    public bool IsProductNeeded(FoodType type)
    {
        return GetRemainingCount(type) > 0;
    }

    public bool TryGetNeededProduct(out FoodType type)
    {
        type = FoodType.Burger;

        if (State != CustomerState.Waiting)
            return false;

        if (!firstDelivered)
        {
            type = firstProduct;
            return true;
        }

        if (productCount >= 2 && !secondDelivered)
        {
            type = secondProduct;
            return true;
        }

        if (productCount >= 3 && !thirdDelivered)
        {
            type = thirdProduct;
            return true;
        }

        return false;
    }

    public bool TryDeliver(FoodCarrier character)
    {
        if (State != CustomerState.Waiting ||
            character == null ||
            !character.HasFood ||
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

        FoodItem item = character.CarriedItem;

        if (item == null)
            return false;

        FoodType type = item.foodType;

        if (!firstDelivered && firstProduct == type)
        {
            firstDelivered = true;
        }
        else if (productCount >= 2 &&
                 !secondDelivered &&
                 secondProduct == type)
        {
            secondDelivered = true;
        }
        else if (productCount >= 3 &&
                 !thirdDelivered &&
                 thirdProduct == type)
        {
            thirdDelivered = true;
        }
        else
        {
            return false;
        }

        character.RemoveFood();

        Debug.Log("Delivered: " + type);

        bool orderComplete =
            firstDelivered &&
            (productCount < 2 || secondDelivered) &&
            (productCount < 3 || thirdDelivered);

        if (orderComplete)
        {
            State = CustomerState.Served;
            Debug.Log("Order completed!");

            if (spawner != null)
                spawner.CustomerFinished(this, true);
        }

        return true;
    }

    private void OnGUI()
    {
        Camera cam = Camera.main;

        if (State != CustomerState.Waiting || cam == null)
            return;

        SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();

        Vector3 top = sr != null
            ? new Vector3(
                transform.position.x,
                sr.bounds.max.y,
                transform.position.z)
            : transform.position + Vector3.up;

        Vector3 bottom = sr != null
            ? new Vector3(
                transform.position.x,
                sr.bounds.min.y,
                transform.position.z)
            : transform.position;

        Vector3 topScreen = cam.WorldToScreenPoint(top);
        Vector3 bottomScreen = cam.WorldToScreenPoint(bottom);

        if (topScreen.z <= 0f || bottomScreen.z <= 0f)
            return;

        Color previousColor = GUI.color;
        GUI.color = Color.white;

        float barWidth = 70f;
        float barX = bottomScreen.x - barWidth / 2f;
        float barY = Screen.height - bottomScreen.y + 6f;

        float size = Mathf.Max(16f, iconSize);
        float spacing = 3f;
        float padding = 5f;
        int count = Mathf.Clamp(productCount, 1, 3);

        float width =
            padding * 2f + count * size + (count - 1) * spacing;

        float height = size + padding * 2f + 5f;
        float x = topScreen.x - width / 2f;

        // Middle slot: below the bar. Outer slots: above the head.
        float y = showCardBelow
            ? barY + 16f
            : Screen.height - topScreen.y
                - height - cardGapAboveHead;

        DrawRect(
            new Rect(x + 2, y + 2, width, height),
            new Color(0f, 0f, 0f, 0.2f)
        );

        DrawRect(
            new Rect(x, y, width, height),
            new Color(0.32f, 0.23f, 0.17f)
        );

        DrawRect(
            new Rect(x + 1, y + 1, width - 2, height - 2),
            new Color(1f, 0.96f, 0.86f)
        );

        float slotX = x + padding;
        float slotY = y + padding;

        DrawFoodIcon(
            new Rect(slotX, slotY, size, size),
            firstProduct,
            firstDelivered
        );

        if (count >= 2)
        {
            DrawFoodIcon(
                new Rect(slotX + size + spacing, slotY, size, size),
                secondProduct,
                secondDelivered
            );
        }

        if (count >= 3)
        {
            DrawFoodIcon(
                new Rect(
                    slotX + (size + spacing) * 2,
                    slotY,
                    size,
                    size),
                thirdProduct,
                thirdDelivered
            );
        }

        float fraction = maxPatience > 0f
            ? Mathf.Clamp01(RemainingPatience / maxPatience)
            : 0f;

        DrawRect(
            new Rect(barX, barY, barWidth, 10f),
            new Color(0.25f, 0.23f, 0.21f)
        );

        DrawRect(
            new Rect(barX + 2, barY + 2, barWidth - 4, 6f),
            new Color(0.55f, 0.55f, 0.53f)
        );

        if (fraction > 0f)
        {
            DrawRect(
                new Rect(
                    barX + 2,
                    barY + 2,
                    (barWidth - 4) * fraction,
                    6f),
                new Color(0.35f, 0.8f, 0.25f)
            );
        }

        GUI.color = previousColor;
    }

    private Sprite GetFoodIcon(FoodType type)
    {
        switch (type)
        {
            case FoodType.Burger:
                return burgerIcon;
            case FoodType.Fries:
                return friesIcon;
            case FoodType.Milkshake:
                return milkshakeIcon;
            default:
                return null;
        }
    }

    private void DrawFoodIcon(Rect area, FoodType type, bool delivered)
    {
        Sprite icon = GetFoodIcon(type);
        Color previousColor = GUI.color;

        if (icon != null)
        {
            Rect source = icon.rect;
            Texture2D texture = icon.texture;

            Rect uv = new Rect(
                source.x / texture.width,
                source.y / texture.height,
                source.width / texture.width,
                source.height / texture.height
            );

            float fit = Mathf.Min(
                area.width / source.width,
                area.height / source.height
            );

            float width = source.width * fit;
            float height = source.height * fit;

            Rect destination = new Rect(
                area.center.x - width / 2f,
                area.center.y - height / 2f,
                width,
                height
            );

            GUI.color = delivered
                ? new Color(1f, 1f, 1f, 0.45f)
                : Color.white;

            GUI.DrawTextureWithTexCoords(destination, texture, uv);
        }
        else
        {
            if (fallbackStyle == null)
            {
                fallbackStyle = new GUIStyle(GUI.skin.label);
                fallbackStyle.alignment = TextAnchor.MiddleCenter;
                fallbackStyle.fontSize = 10;
                fallbackStyle.normal.textColor = Color.black;
            }

            string letter = type == FoodType.Burger ? "B"
                : type == FoodType.Fries ? "F" : "M";

            GUI.color = Color.white;
            GUI.Label(area, letter, fallbackStyle);
        }

        GUI.color = previousColor;

        if (delivered)
        {
            Vector2 start = new Vector2(
                area.xMax - 12f,
                area.yMax - 1f
            );

            Color green = new Color(0.15f, 0.55f, 0.2f);

            DrawLine(start, start + new Vector2(4f, 4f), green);

            DrawLine(
                start + new Vector2(4f, 4f),
                start + new Vector2(12f, -5f),
                green
            );
        }
    }

    private void DrawLine(Vector2 start, Vector2 end, Color color)
    {
        Matrix4x4 previousMatrix = GUI.matrix;
        Vector2 direction = end - start;

        float angle = Mathf.Atan2(direction.y, direction.x)
            * Mathf.Rad2Deg;

        GUIUtility.RotateAroundPivot(angle, start);

        DrawRect(
            new Rect(start.x, start.y - 1f, direction.magnitude, 2f),
            color
        );

        GUI.matrix = previousMatrix;
    }

    private void DrawRect(Rect rect, Color color)
    {
        Color previousColor = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previousColor;
    }
}