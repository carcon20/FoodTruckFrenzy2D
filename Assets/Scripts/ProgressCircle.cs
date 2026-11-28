using UnityEngine;
using UnityEngine.UI;

// Shows a circle above the station that fills up while it is busy.
// Works on any object with a component that implements StationProgress.
public class ProgressCircle : MonoBehaviour
{
    [Header("Look")]
    public Vector3 offset = new Vector3(0f, 1f, 0f);  // position above the station
    public float size = 0.6f;                          // in world units
    public Color backgroundColor = new Color(0f, 0f, 0f, 0.5f);
    public Color fillColor = new Color(0.3f, 0.85f, 0.4f, 1f);
    public int sortingOrder = 100;                     // drawn on top of the sprites

    private static Sprite circleSprite;

    private StationProgress source;
    private GameObject root;
    private Image fill;

    private void Awake()
    {
        source = GetComponent<StationProgress>();

        if (source == null)
        {
            Debug.LogWarning(name + ": ProgressCircle needs a station that implements StationProgress.");
            enabled = false;
            return;
        }

        BuildCircle();
        root.SetActive(false);
    }

    private void LateUpdate()
    {
        // Follows the station, so you can tweak the offset while playing.
        root.transform.position = transform.position + offset;

        bool show = source.IsBusy;

        if (root.activeSelf != show)
            root.SetActive(show);

        if (show)
            fill.fillAmount = source.Progress;
    }

    private void OnDestroy()
    {
        if (root != null)
            Destroy(root);
    }

    private void BuildCircle()
    {
        if (circleSprite == null)
            circleSprite = CreateCircleSprite(64);

        // Not a child of the station: the stations are scaled
        // unevenly, which would squash the circle.
        root = new GameObject(name + " Progress");
        root.transform.position = transform.position + offset;

        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = sortingOrder;

        RectTransform rect = root.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(size, size);

        CreateImage("Background", backgroundColor, 0f);

        // The fill is a bit smaller, so a dark ring stays visible.
        fill = CreateImage("Fill", fillColor, size * 0.12f);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Radial360;
        fill.fillOrigin = (int)Image.Origin360.Top;
        fill.fillClockwise = true;
        fill.fillAmount = 0f;
    }

    private Image CreateImage(string imageName, Color color, float inset)
    {
        GameObject go = new GameObject(imageName, typeof(RectTransform));
        go.transform.SetParent(root.transform, false);

        RectTransform r = go.GetComponent<RectTransform>();
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(inset, inset);
        r.offsetMax = new Vector2(-inset, -inset);

        Image image = go.AddComponent<Image>();
        image.sprite = circleSprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    // Draws a white circle in code, so no image file is needed.
    private static Sprite CreateCircleSprite(int resolution)
    {
        Texture2D texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;

        float radius = resolution / 2f;

        for (int y = 0; y < resolution; y++)
        {
            for (int x = 0; x < resolution; x++)
            {
                float dx = x + 0.5f - radius;
                float dy = y + 0.5f - radius;
                float distance = Mathf.Sqrt(dx * dx + dy * dy);

                // Soft 1-pixel edge.
                float alpha = Mathf.Clamp01(radius - distance);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        texture.Apply();

        return Sprite.Create(
            texture,
            new Rect(0, 0, resolution, resolution),
            new Vector2(0.5f, 0.5f),
            resolution
        );
    }
}