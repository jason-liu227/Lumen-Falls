using UnityEngine;

/// Put this on each start screen layer that should move. It drifts sideways by itself and repeats for ever.
/// The sprite needs Mesh Type: Full Rect in its import settings, because it is drawn tiled.
[RequireComponent(typeof(SpriteRenderer))]
public class MenuParralax : MonoBehaviour
{
    public float speed = 0.2f;      // units per second to the left; a minus number goes right

    Vector3 home;
    float width, moved;

    void Start()
    {
        var sr = GetComponent<SpriteRenderer>();
        width = sr.sprite.bounds.size.x;
        float height = sr.sprite.bounds.size.y;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = new Vector2(width * 3f, height);
        width *= Mathf.Abs(transform.lossyScale.x);
        home = transform.position;
    }

    void Update()
    {
        moved = Mathf.Repeat(moved + speed * Time.unscaledDeltaTime, width);    // starts again after one whole picture, so the join never shows
        transform.position = home + Vector3.left * moved;
    }
}

