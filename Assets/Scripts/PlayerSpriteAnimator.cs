using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class PlayerSpriteAnimator : MonoBehaviour
{
    [Header("Frames per richting (sleep de gesneden sprites hierin)")]
    public Sprite[] walkDown;  
    public Sprite[] walkRight;
    public Sprite[] walkLeft;   
    public Sprite[] walkUp; 

    [Header("Instellingen")]
    public float framesPerSecond = 8f;
    [Tooltip("Hoe lang (seconden) de speler nog als 'lopend' telt na de laatste beweging. Voorkomt flikkeren.")]
    public float stopDelay = 0.1f;
    [Tooltip("Zet aan om in de Console te zien welke richting het script detecteert.")]
    public bool debugLog = false;

    SpriteRenderer sr;
    Vector3 lastPosition;
    Sprite[] currentAnim;
    float frameTimer;
    float lastMoveTime = -999f;
    int frame;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        lastPosition = transform.position;
        currentAnim = walkDown;
    }

    void LateUpdate()
    {
        Vector2 delta = transform.position - lastPosition;
        lastPosition = transform.position;

        if (delta.sqrMagnitude > 0.000001f)
        {
            lastMoveTime = Time.time;

            Sprite[] newAnim;
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                newAnim = delta.x > 0 ? walkRight : walkLeft;
            else
                newAnim = delta.y > 0 ? walkUp : walkDown;

            if (newAnim != currentAnim)
            {
                currentAnim = newAnim;
                frame = 0;
                if (debugLog) Debug.Log("Richting: " + (newAnim == walkRight ? "rechts" : newAnim == walkLeft ? "links" : newAnim == walkUp ? "omhoog" : "omlaag"));
            }
        }

        bool moving = Time.time - lastMoveTime < stopDelay;

        if (moving)
        {
            frameTimer += Time.deltaTime;
            if (frameTimer >= 1f / framesPerSecond)
            {
                frameTimer = 0f;
                frame = (frame + 1) % currentAnim.Length;
            }
        }
        else
        {
            frame = 0;       
            frameTimer = 0f;
        }

        if (currentAnim != null && currentAnim.Length > 0)
            sr.sprite = currentAnim[Mathf.Min(frame, currentAnim.Length - 1)];
    }
}