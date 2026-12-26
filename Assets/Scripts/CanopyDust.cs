using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

[DisallowMultipleComponent]
public sealed class CanopyDust : MonoBehaviour
{
    [SerializeField] private Material spriteMaterial;
    [SerializeField, Range(1, 16)] private int motesPerShaft = 9;

    private readonly System.Random random = new System.Random();
    private Mote[] motes = System.Array.Empty<Mote>();
    private Sprite dustSprite;

    private struct Mote
    {
        public Light2D Shaft;
        public SpriteRenderer Renderer;
        public Vector3 Start;
        public Vector3 Drift;
        public float Age;
        public float Lifetime;
        public float Opacity;
    }

    private void Awake()
    {
        SpriteRenderer canopy = GetComponentInParent<SpriteRenderer>();
        if (canopy == null || spriteMaterial == null || transform.parent == null)
            return;

        var shafts = new List<Light2D>();
        foreach (Light2D light in transform.parent.GetComponentsInChildren<Light2D>())
        {
            if (light.lightType == Light2D.LightType.Freeform && light.shapePath?.Length == 4)
                shafts.Add(light);
        }

        if (shafts.Count == 0)
            return;

        Texture2D texture = Texture2D.whiteTexture;
        dustSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
            new Vector2(0.5f, 0.5f), texture.width);
        int density = Mathf.Clamp(motesPerShaft, 1, 16);
        motes = new Mote[shafts.Count * density];

        for (int i = 0; i < motes.Length; i++)
        {
            var moteObject = new GameObject("Dust Mote");
            moteObject.transform.SetParent(transform, false);
            var renderer = moteObject.AddComponent<SpriteRenderer>();
            renderer.sprite = dustSprite;
            renderer.sharedMaterial = spriteMaterial;
            renderer.sortingLayerID = canopy.sortingLayerID;
            renderer.sortingOrder = canopy.sortingOrder + 1;
            renderer.enabled = false;

            ref Mote mote = ref motes[i];
            mote.Shaft = shafts[i / density];
            mote.Renderer = renderer;
            Respawn(ref mote);
            mote.Age = Sample(0f, mote.Lifetime);
        }
    }

    private void Update()
    {
        for (int i = 0; i < motes.Length; i++)
        {
            ref Mote mote = ref motes[i];
            bool visible = mote.Shaft != null && mote.Shaft.isActiveAndEnabled && mote.Shaft.shapePath?.Length == 4;
            if (mote.Renderer.enabled != visible)
                mote.Renderer.enabled = visible;
            if (!visible)
                continue;

            mote.Age += Time.deltaTime;
            if (mote.Age >= mote.Lifetime)
                Respawn(ref mote);

            float progress = mote.Age / mote.Lifetime;
            float fadeIn = Mathf.SmoothStep(0f, 1f, progress / 0.2f);
            float fadeOut = Mathf.SmoothStep(0f, 1f, (1f - progress) / 0.45f);
            mote.Renderer.color = new Color(1f, 0.84f, 0.55f, mote.Opacity * fadeIn * fadeOut);
            mote.Renderer.transform.localPosition = mote.Start + mote.Drift * progress;
        }
    }

    private void OnDisable()
    {
        foreach (Mote mote in motes)
            mote.Renderer.enabled = false;
    }

    private void OnDestroy()
    {
        if (dustSprite != null)
            Destroy(dustSprite);
    }

    private void Respawn(ref Mote mote)
    {
        // The beam runs from the top edge (vertices 0 and 3) to the bottom edge (1 and 2).
        Vector3[] path = mote.Shaft.shapePath;
        float across = Sample(0.16f, 0.84f);
        Vector3 top = Vector3.Lerp(path[0], path[3], across);
        Vector3 bottom = Vector3.Lerp(path[1], path[2], across);
        Matrix4x4 toLocal = transform.worldToLocalMatrix * mote.Shaft.transform.localToWorldMatrix;

        mote.Start = toLocal.MultiplyPoint3x4(Vector3.Lerp(top, bottom, Sample(0.08f, 0.83f)));
        mote.Drift = toLocal.MultiplyVector((bottom - top) * Sample(0.05f, 0.11f));
        mote.Age = 0f;
        mote.Lifetime = Sample(3.2f, 5.2f);
        mote.Opacity = Sample(0.65f, 1f);
        mote.Renderer.transform.localScale = Vector3.one * Sample(0.04f, 0.085f);
    }

    private float Sample(float min, float max)
    {
        return Mathf.Lerp(min, max, (float)random.NextDouble());
    }
}
