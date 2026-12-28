using UnityEngine;

// A purely visual projectile. No collider, rigidbody, hit detection or damage.
public sealed class LunaChargePhoenix : MonoBehaviour
{
    private static readonly int[] StartTimes = { 40, 40, 50 };
    private static readonly int[] FlyTimes = { 60, 60, 60, 60, 60, 60, 60, 60 };
    private static readonly int[] FadeTimes = { 50, 60, 60, 70, 80 };

    private Sprite[] startFrames, flyFrames, fadeFrames;
    private SpriteRenderer spriteRenderer;
    private float direction, speed, range, travelled, clock;
    private bool fading;

    public static void Spawn(Sprite[] start, Sprite[] fly, Sprite[] fade, SpriteRenderer owner, float ppu)
    {
        if (start == null || start.Length != StartTimes.Length || fly == null || fly.Length != FlyTimes.Length
            || fade == null || fade.Length != FadeTimes.Length) return;
        var obj = new GameObject("Charge Phoenix (visual)");
        var phoenix = obj.AddComponent<LunaChargePhoenix>();
        phoenix.startFrames = start;
        phoenix.flyFrames = fly;
        phoenix.fadeFrames = fade;
        phoenix.direction = owner.flipX ? -1f : 1f;
        phoenix.speed = 800f / ppu;
        phoenix.range = 1400f / ppu;
        obj.transform.position = owner.transform.TransformPoint(new Vector3(150f / ppu * phoenix.direction, 160f / ppu, 0f));
        phoenix.spriteRenderer = obj.AddComponent<SpriteRenderer>();
        phoenix.spriteRenderer.sharedMaterial = owner.sharedMaterial;
        phoenix.spriteRenderer.sortingLayerID = owner.sortingLayerID;
        phoenix.spriteRenderer.sortingOrder = owner.sortingOrder + 3;
        phoenix.spriteRenderer.flipX = owner.flipX;
        phoenix.spriteRenderer.sprite = start[0];
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (!fading)
        {
            float step = Mathf.Min(speed * dt, range - travelled);
            transform.position += Vector3.right * (direction * step);
            travelled += step;
            if (travelled >= range) { fading = true; clock = 0f; }
        }
        clock += dt;
        if (fading)
        {
            spriteRenderer.sprite = PlayerWeaponAttack.ChargeSpriteAt(fadeFrames, FadeTimes, clock);
            if (spriteRenderer.sprite == null) Destroy(gameObject);
            return;
        }

        float startDuration = PlayerWeaponAttack.ChargeDuration(StartTimes);
        spriteRenderer.sprite = clock < startDuration
            ? PlayerWeaponAttack.ChargeSpriteAt(startFrames, StartTimes, clock)
            : PlayerWeaponAttack.ChargeSpriteAt(flyFrames, FlyTimes, clock - startDuration, true);
    }
}
