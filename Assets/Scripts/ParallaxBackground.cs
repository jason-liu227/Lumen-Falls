using UnityEngine;

[DefaultExecutionOrder(1000)]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class ParallaxBackground : MonoBehaviour
{
    public Camera cam;
    [Range(-0.5f, 1f)] public float follow = 0.5f;
    [Range(0f, 1f)] public float followVertical = 1f;

    private SpriteRenderer layer;
    private Vector3 home;
    private Vector3 cameraHome;
    private Vector3 initialScale;
    private Vector2 tileSize;
    private float baseTileWidth;
    private float baseTileHeight;

    private void Start()
    {
        if (cam == null)
            cam = Camera.main;

        layer = GetComponent<SpriteRenderer>();
        if (cam == null || !cam.orthographic || layer.sprite == null)
        {
            enabled = false;
            return;
        }

        tileSize = layer.sprite.rect.size / layer.sprite.pixelsPerUnit;
        baseTileWidth = tileSize.x * Mathf.Abs(transform.lossyScale.x);
        baseTileHeight = tileSize.y * Mathf.Abs(transform.lossyScale.y);
        if (baseTileWidth <= 0f || baseTileHeight <= 0f)
        {
            enabled = false;
            return;
        }

        initialScale = transform.localScale;
        home = transform.position;
        cameraHome = cam.transform.position;
        layer.drawMode = SpriteDrawMode.Tiled;
        layer.tileMode = SpriteTileMode.Continuous;
    }

    private void LateUpdate()
    {
        Vector3 cameraPosition = cam.transform.position;
        float viewHeight = cam.orthographicSize * 2f;
        float bottom = home.y - baseTileHeight * 0.5f +
                       (cameraPosition.y - cameraHome.y) * followVertical;
        float requiredHeight = cameraPosition.y + viewHeight * 0.5f - bottom;
        float scale = Mathf.Max(1f, requiredHeight / baseTileHeight);
        float y = bottom + baseTileHeight * scale * 0.5f;
        transform.localScale = new Vector3(initialScale.x * scale, initialScale.y * scale, initialScale.z);

        float width = baseTileWidth * scale;
        float viewWidth = viewHeight * cam.aspect;
        // Keep a centered tile and enough room for the center to shift half a tile on either side.
        int repeatCount = Mathf.Max(3, (Mathf.CeilToInt(viewWidth / width) + 1) | 1);
        Vector2 size = new Vector2(tileSize.x * repeatCount, tileSize.y);
        if (layer.size != size)
            layer.size = size;

        float x = home.x + (cameraPosition.x - cameraHome.x) * follow;
        x += Mathf.Round((cameraPosition.x - x) / width) * width;
        transform.position = new Vector3(x, y, home.z);
    }
}
