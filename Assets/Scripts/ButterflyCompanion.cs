using UnityEngine;

public class ButterflyCompanion : MonoBehaviour
{
    [SerializeField] private SpriteRenderer playerSprite;

    [Header("Orbit")]
    [SerializeField] private Vector2 orbitCentre = new Vector2(0f, 1.35f);
    [SerializeField] private Vector2 orbitRadius = new Vector2(1.2f, 0.35f);
    [SerializeField, Min(0.1f)] private float secondsPerOrbit = 3f;
    [SerializeField] private float bobHeight = 0.1f;
    [SerializeField] private float bobsPerSecond = 1.3f;
    [SerializeField] private Color behindTint = new Color(0.72f, 0.72f, 0.8f, 1f);

    [Header("Transformation")]
    [SerializeField] private Vector2 swordDrawPoint = new Vector2(0.108f, 1.082f);
    [SerializeField, Min(0.1f)] private float flightTime = 0.28f;
    [SerializeField] private float flightArc = 0.4f;

    private SpriteRenderer butterflySprite;
    private Animator butterflyAnimator;
    private float angle;
    private float bobTime;
    private bool transforming;
    private Vector3 flightStart;
    private float flightElapsed;

    public bool SwordReady { get; private set; }

    private void Awake()
    {
        butterflySprite = GetComponent<SpriteRenderer>();
        butterflyAnimator = GetComponent<Animator>();
        butterflySprite.sortingLayerID = playerSprite.sortingLayerID;
    }

    public bool TransformIntoSword()
    {
        if (transforming || SwordReady || !isActiveAndEnabled || butterflyAnimator == null ||
            butterflyAnimator.runtimeAnimatorController == null)
            return false;

        transforming = true;
        flightStart = transform.localPosition;
        flightElapsed = 0f;
        butterflySprite.sortingOrder = playerSprite.sortingOrder + 3;
        butterflySprite.color = Color.white;
        butterflyAnimator.SetTrigger("Transform");
        return true;
    }

    // Animation event on the brightest flash frame.
    public void RevealSword()
    {
        SwordReady = true;
        transform.localPosition = DrawPosition();
    }

    // Animation event at the end of the flash.
    public void FinishTransformation()
    {
        SwordReady = true;
        transforming = false;
        butterflySprite.enabled = false;
    }

    private Vector3 DrawPosition()
    {
        float x = playerSprite.flipX ? -swordDrawPoint.x : swordDrawPoint.x;
        // The 64 pixel sprites have a bottom pivot; centre the flash on the hilt.
        return new Vector3(x, swordDrawPoint.y - 0.32f, 0f);
    }

    private void LateUpdate()
    {
        if (transforming)
        {
            flightElapsed += Time.deltaTime;
            float t = Mathf.Clamp01(flightElapsed / flightTime);
            Vector3 position = Vector3.Lerp(flightStart, DrawPosition(), t * t);
            position.y += Mathf.Sin(t * Mathf.PI) * flightArc;
            transform.localPosition = SwordReady ? DrawPosition() : position;

            // Make sure the weapon is not stuck waiting if an animation event is missed.
            if (flightElapsed >= 0.65f)
                FinishTransformation();
            return;
        }

        if (SwordReady)
            return;

        angle += Time.deltaTime * 2f * Mathf.PI / secondsPerOrbit;
        angle = Mathf.Repeat(angle, 2f * Mathf.PI);
        bobTime += Time.deltaTime * bobsPerSecond * 2f * Mathf.PI;
        bobTime = Mathf.Repeat(bobTime, 2f * Mathf.PI);

        float depth = Mathf.Sin(angle);
        float x = orbitCentre.x + Mathf.Cos(angle) * orbitRadius.x;
        float y = orbitCentre.y + depth * orbitRadius.y + Mathf.Sin(bobTime) * bobHeight;
        transform.localPosition = new Vector3(x, y, 0f);

        // The upper part of the orbit passes behind Luna.
        if (depth > 0f)
        {
            butterflySprite.sortingOrder = playerSprite.sortingOrder - 1;
            butterflySprite.color = Color.Lerp(Color.white, behindTint, depth);
        }
        else
        {
            butterflySprite.sortingOrder = playerSprite.sortingOrder + 3;
            butterflySprite.color = Color.white;
        }
    }
}
