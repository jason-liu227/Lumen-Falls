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

    private SpriteRenderer butterflySprite;
    private float angle;
    private float bobTime;

    private void Awake()
    {
        butterflySprite = GetComponent<SpriteRenderer>();
        butterflySprite.sortingLayerID = playerSprite.sortingLayerID;
    }

    private void LateUpdate()
    {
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
