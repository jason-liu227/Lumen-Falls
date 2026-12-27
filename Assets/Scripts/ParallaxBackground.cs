using UnityEngine;

[DefaultExecutionOrder(1000)]
[RequireComponent(typeof(SpriteRenderer))]
public sealed class ParallaxBackground : MonoBehaviour
{
    private const float ViewportPadding = 0.05f;

    public Camera cam;
    [Range(-0.5f, 1f)] public float follow = 0.5f;
    [Range(0f, 1f)] public float followVertical = 0f;

    private SpriteRenderer layer;
    private Vector3 home;
    private Vector3 cameraHome;
    private Vector2 tileSize;
    private float baseTileWidth;
    private float baseTileHeight;
    private SpriteRenderer topEdge;
    private SpriteRenderer bottomEdge;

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

        home = transform.position;
        cameraHome = cam.transform.position;
        layer.drawMode = SpriteDrawMode.Tiled;
        layer.tileMode = SpriteTileMode.Continuous;

        // These layers use standalone, full-rect sprites. Extend their outermost
        // pixel rows instead of resizing the artwork when the camera moves.
        if (!layer.sprite.packed)
        {
            topEdge = CreateEdge(true);
            bottomEdge = CreateEdge(false);
        }
    }

    private void LateUpdate()
    {
        Vector3 cameraPosition = cam.transform.position;
        float viewHeight = cam.orthographicSize * 2f;
        // Keep the painted ground at its authored world height and keep the
        // horizontal tile size unchanged throughout a jump.
        float y = home.y + (cameraPosition.y - cameraHome.y) * followVertical;
        float width = baseTileWidth;
        float viewWidth = viewHeight * cam.aspect + ViewportPadding * 2f;
        // Keep a centered tile and enough room for the center to shift half a tile on either side.
        int repeatCount = Mathf.Max(3, (Mathf.CeilToInt(viewWidth / width) + 1) | 1);
        Vector2 size = new Vector2(tileSize.x * repeatCount, tileSize.y);
        if (layer.size != size)
            layer.size = size;

        float x = home.x + (cameraPosition.x - cameraHome.x) * follow;
        x += Mathf.Round((cameraPosition.x - x) / width) * width;
        transform.position = new Vector3(x, y, home.z);

        float halfTileHeight = baseTileHeight * 0.5f;
        float halfViewHeight = viewHeight * 0.5f + ViewportPadding;
        UpdateEdge(topEdge, cameraPosition.y + halfViewHeight - (y + halfTileHeight), size.x, true);
        UpdateEdge(bottomEdge, (y - halfTileHeight) - (cameraPosition.y - halfViewHeight), size.x, false);
    }

    private SpriteRenderer CreateEdge(bool top)
    {
        Sprite source = layer.sprite;
        Rect rect = source.rect;
        rect.y = top ? rect.yMax - 1f : rect.yMin;
        rect.height = 1f;
        Sprite edgeSprite = Sprite.Create(source.texture, rect, new Vector2(0.5f, 0.5f),
            source.pixelsPerUnit, 0, SpriteMeshType.FullRect);

        GameObject edgeObject = new GameObject(top ? "Top Edge Fill" : "Bottom Edge Fill");
        edgeObject.layer = gameObject.layer;
        edgeObject.transform.SetParent(transform, false);
        SpriteRenderer edge = edgeObject.AddComponent<SpriteRenderer>();
        edge.sprite = edgeSprite;
        edge.sharedMaterial = layer.sharedMaterial;
        edge.color = layer.color;
        edge.sortingLayerID = layer.sortingLayerID;
        edge.sortingOrder = layer.sortingOrder;
        edge.maskInteraction = layer.maskInteraction;
        edge.drawMode = SpriteDrawMode.Tiled;
        edge.tileMode = SpriteTileMode.Continuous;
        edge.enabled = false;
        return edge;
    }

    private void UpdateEdge(SpriteRenderer edge, float worldHeight, float localWidth, bool top)
    {
        if (edge == null)
            return;

        edge.enabled = worldHeight > 0f && layer.enabled;
        if (!edge.enabled)
            return;

        float localHeight = worldHeight * tileSize.y / baseTileHeight;
        float rowHeight = 1f / layer.sprite.pixelsPerUnit;
        edge.size = new Vector2(localWidth, rowHeight);
        edge.transform.localScale = new Vector3(1f, localHeight / rowHeight, 1f);
        edge.transform.localPosition = new Vector3(0f,
            (top ? 1f : -1f) * (tileSize.y + localHeight) * 0.5f, 0f);
    }

    private void OnDisable()
    {
        if (topEdge != null) topEdge.enabled = false;
        if (bottomEdge != null) bottomEdge.enabled = false;
    }

    private void OnDestroy()
    {
        DestroyEdge(topEdge);
        DestroyEdge(bottomEdge);
    }

    private static void DestroyEdge(SpriteRenderer edge)
    {
        if (edge == null)
            return;
        Destroy(edge.sprite);
        Destroy(edge.gameObject);
    }
}
