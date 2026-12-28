using System.Collections.Generic;
using UnityEngine;

// Visual projectile with a swept 2D hitbox. It stops on the first enemy or solid wall.
public sealed class LunaChargePhoenix : MonoBehaviour
{
    private static readonly int[] StartTimes = { 40, 40, 50 };
    private static readonly int[] FlyTimes = { 60, 60, 60, 60, 60, 60, 60, 60 };
    private static readonly int[] FadeTimes = { 50, 60, 60, 70, 80 };
    private static readonly int[] HitTimes = { 40, 50, 50, 60, 60, 70, 80 };

    private enum Phase { Flight, Fade, Hit }
    private Phase phase;
    private Sprite[] startFrames, flyFrames, fadeFrames, hitFrames;
    private SpriteRenderer spriteRenderer;
    private BoxCollider2D hitbox;
    private Transform owner;
    private int damage;
    private float direction, speed, range, travelled, clock;
    private readonly List<RaycastHit2D> castHits = new();
    private readonly List<Collider2D> overlaps = new();

    public static void Spawn(Sprite[] start, Sprite[] fly, Sprite[] fade, Sprite[] hit, SpriteRenderer owner,
        float ppu, int damage, Vector2 hitboxSizePixels, Vector2 hitboxOffsetPixels)
    {
        if (start == null || start.Length != StartTimes.Length || fly == null || fly.Length != FlyTimes.Length
            || fade == null || fade.Length != FadeTimes.Length || hit == null || hit.Length != HitTimes.Length
            || owner == null || ppu <= 0f) return;

        var obj = new GameObject("Charge Phoenix");
        var phoenix = obj.AddComponent<LunaChargePhoenix>();
        phoenix.startFrames = start;
        phoenix.flyFrames = fly;
        phoenix.fadeFrames = fade;
        phoenix.hitFrames = hit;
        phoenix.owner = owner.transform;
        phoenix.damage = damage;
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

        var rb = obj.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;
        phoenix.hitbox = obj.AddComponent<BoxCollider2D>();
        phoenix.hitbox.isTrigger = true;
        phoenix.hitbox.size = new Vector2(Mathf.Max(1f, hitboxSizePixels.x), Mathf.Max(1f, hitboxSizePixels.y)) / ppu;
        phoenix.hitbox.offset = new Vector2(hitboxOffsetPixels.x * phoenix.direction, hitboxOffsetPixels.y) / ppu;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (phase != Phase.Flight)
        {
            clock += dt;
            bool hit = phase == Phase.Hit;
            spriteRenderer.sprite = PlayerWeaponAttack.ChargeSpriteAt(hit ? hitFrames : fadeFrames,
                hit ? HitTimes : FadeTimes, clock);
            if (spriteRenderer.sprite == null) Destroy(gameObject);
            return;
        }

        float step = Mathf.Min(speed * dt, Mathf.Max(0f, range - travelled));
        if (TryFindImpact(step, out Collider2D target, out Vector2 point))
        {
            Impact(target, point);
            return;
        }

        transform.position += Vector3.right * (direction * step);
        travelled += step;
        if (travelled >= range)
        {
            phase = Phase.Fade;
            clock = 0f;
            hitbox.enabled = false;
            spriteRenderer.sprite = fadeFrames[0];
            return;
        }

        clock += dt;
        float startDuration = PlayerWeaponAttack.ChargeDuration(StartTimes);
        spriteRenderer.sprite = clock < startDuration
            ? PlayerWeaponAttack.ChargeSpriteAt(startFrames, StartTimes, clock)
            : PlayerWeaponAttack.ChargeSpriteAt(flyFrames, FlyTimes, clock - startDuration, true);
    }

    private bool TryFindImpact(float step, out Collider2D target, out Vector2 point)
    {
        target = null;
        point = default;
        Vector2 center = transform.TransformPoint(hitbox.offset);
        Vector2 size = hitbox.size;
        var filter = new ContactFilter2D { useTriggers = true };
        Physics2D.SyncTransforms();

        // Handle enemies already overlapping the hitbox at spawn or at the start of this frame.
        Physics2D.OverlapBox(center, size, 0f, filter, overlaps);
        float nearest = float.PositiveInfinity;
        foreach (Collider2D other in overlaps)
        {
            if (!CanImpact(other)) continue;
            Vector2 nearestPoint = other.ClosestPoint(center);
            float distance = (nearestPoint - center).sqrMagnitude;
            if (distance >= nearest) continue;
            nearest = distance;
            target = other;
            point = nearestPoint;
        }
        if (target != null) return true;
        if (step <= 0f) return false;

        // Sweep across this frame's movement rather than teleporting past a thin enemy.
        Physics2D.BoxCast(center, size, 0f, Vector2.right * direction, filter, castHits, step);
        nearest = float.PositiveInfinity;
        foreach (RaycastHit2D hit in castHits)
        {
            if (!CanImpact(hit.collider) || hit.distance >= nearest) continue;
            nearest = hit.distance;
            target = hit.collider;
            point = hit.point;
        }
        return target != null;
    }

    private bool CanImpact(Collider2D other)
    {
        if (other == null || other == hitbox || other.transform.IsChildOf(transform)) return false;
        if (owner != null && (other.transform == owner || other.transform.IsChildOf(owner))) return false;

        EnemyHealth enemy = other.GetComponentInParent<EnemyHealth>();
        if (enemy != null) return !enemy.IsDead;

        // Ignore checkpoints, other projectiles and other non-solid objects.
        if (other.isTrigger || other.GetComponentInParent<PlayerHealth>() != null) return false;
        Rigidbody2D body = other.attachedRigidbody;
        return body == null || body.bodyType == RigidbodyType2D.Static;
    }

    private void Impact(Collider2D target, Vector2 point)
    {
        phase = Phase.Hit;
        clock = 0f;
        hitbox.enabled = false;
        EnemyHealth enemy = target.GetComponentInParent<EnemyHealth>();
        if (enemy != null && !enemy.IsDead)
            enemy.TakeDamage(damage, (Vector2)transform.position);

        // Hit art uses a center pivot and is drawn right at the contact point.
        transform.position = new Vector3(point.x, point.y, transform.position.z);
        spriteRenderer.sprite = hitFrames[0];
    }
}
