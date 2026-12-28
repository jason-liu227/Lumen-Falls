using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>Owns the Forest Passage checkpoint, fall recovery and completion state.</summary>
public sealed class ForestLevelProgress : MonoBehaviour
{
    [SerializeField] private PlayerHealth player;
    [SerializeField] private Transform revivePoint;
    [SerializeField] private Transform[] checkpoints;
    [SerializeField] private Transform exit;
    [SerializeField] private float fallHeight = -15f;

    private int nextCheckpoint;
    private bool complete;
    private float noticeUntil;
    private GUIStyle heading, body, small;
    private readonly Color ink = new Color(0.06f, 0.075f, 0.08f, 0.92f);
    private readonly Color gold = new Color(1f, 0.85f, 0.57f);

    private void Start() => noticeUntil = Time.unscaledTime + 7f;

    private void Update()
    {
        if (complete)
        {
            if (Keyboard.current?.rKey.wasPressedThisFrame == true)
                Restart();
            return;
        }
        if (player == null || player.IsDead) return;

        Vector3 position = player.transform.position;
        if (position.y < fallHeight)
        {
            player.TakeDamage(int.MaxValue);
            return;
        }

        // A checkpoint is reached only while close to its actual ground height.
        if (nextCheckpoint < checkpoints.Length && Near(position, checkpoints[nextCheckpoint], 1.4f))
        {
            revivePoint.position = checkpoints[nextCheckpoint].position;
            nextCheckpoint++;
            noticeUntil = Time.unscaledTime + 3f;
        }

        if (Near(position, exit, 1.25f))
        {
            complete = true;
            if (player.TryGetComponent(out PlayerMovement movement)) movement.enabled = false;
            if (player.TryGetComponent(out PlayerWeaponAttack attack)) attack.enabled = false;
            if (player.TryGetComponent(out Rigidbody2D rb)) rb.linearVelocity = Vector2.zero;
            if (player.TryGetComponent(out Animator animator)) animator.SetFloat("Speed", 0f);
        }
    }

    private static bool Near(Vector3 position, Transform point, float width) => point != null &&
        Mathf.Abs(position.x - point.position.x) <= width &&
        position.y >= point.position.y - 0.7f && position.y <= point.position.y + 2.4f;

    private void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);

    private void OnGUI()
    {
        if (player == null) return;
        float scale = Mathf.Clamp(Screen.height / 720f, 0.65f, 2f);
        Matrix4x4 previous = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        float width = Screen.width / scale;
        float height = Screen.height / scale;
        if (heading == null)
        {
            heading = new GUIStyle(GUI.skin.label) { fontSize = 23, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            heading.normal.textColor = gold;
            body = new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.MiddleCenter };
            body.normal.textColor = Color.white;
            small = new GUIStyle(body) { fontSize = 12 };
            small.normal.textColor = gold;
        }

        if (complete)
        {
            Fill(new Rect(0, 0, width, height), new Color(0.025f, 0.03f, 0.04f, 0.78f));
            GUI.Label(new Rect(0, height * 0.37f, width, 42), "Forest Passage complete", heading);
            GUI.Label(new Rect(0, height * 0.45f, width, 30), "Luna has reached the far clearing.", body);
            GUI.Label(new Rect(0, height * 0.53f, width, 30), "Press R to journey again", small);
        }
        else if (Time.unscaledTime < noticeUntil)
        {
            float boxWidth = Mathf.Min(width - 32, nextCheckpoint == 0 ? 420 : 290);
            Rect box = new Rect((width - boxWidth) * 0.5f, 18, boxWidth, 67);
            Fill(box, ink);
            GUI.Label(new Rect(box.x, box.y + 5, box.width, 28),
                nextCheckpoint == 0 ? "Forest Passage" : "Checkpoint reached", heading);
            GUI.Label(new Rect(box.x, box.y + 34, box.width, 24),
                nextCheckpoint == 0 ? "Reach the far clearing  ·  A/D move  ·  Space jump  ·  J attack" : "Your revival point has been updated.", small);
        }
        else
        {
            GUI.Label(new Rect(15, 11, 225, 28), "Reach the far clearing  →", small);
        }
        GUI.matrix = previous;
    }

    private static void Fill(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
