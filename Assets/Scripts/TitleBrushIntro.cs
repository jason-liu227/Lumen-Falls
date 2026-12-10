using System;
using UnityEngine;

public sealed class TitleBrushIntro : MonoBehaviour
{
    [Serializable]
    private struct StrokeFrame
    {
        public Sprite sprite;
        public Vector2 tip;
        public float duration;
    }

    [SerializeField] private SpriteRenderer title;
    [SerializeField] private SpriteRenderer brush;
    [SerializeField] private StrokeFrame[] frames;
    [SerializeField] private Vector2 firstTip;
    [SerializeField] private Vector2 brushTipOffset;
    [SerializeField, Min(0f)] private float startDelay = 5f;
    [SerializeField, Range(0.1f, 1f)] private float playbackSpeed = 0.65f;

    private const float ExitDuration = 0.25f;
    private const float InkReveal = 0.65f;
    private const float LiftDistance = 0.32f;
    private const float MaxPlaybackStep = 0.04f;

    private int frameIndex;
    private float timeInFrame;
    private Vector2 previousTip;
    private Color brushColor;
    private float startTime;
    private bool started;

    private void Awake()
    {
        if (frames == null || frames.Length == 0)
        {
            enabled = false;
            return;
        }

        brushColor = brush.color;
        previousTip = firstTip;
        title.sprite = null;
        brush.enabled = false;
        PlaceBrush(firstTip);
    }

    private void Start()
    {
        startTime = Time.unscaledTime + startDelay;
    }

    private void Update()
    {
        if (!started)
        {
            if (Time.unscaledTime < startTime)
                return;

            started = true;
            brush.enabled = true;
            return;
        }

        float deltaTime = Mathf.Min(Time.unscaledDeltaTime, MaxPlaybackStep);
        timeInFrame += frameIndex < frames.Length ? deltaTime * playbackSpeed : deltaTime;
        while (frameIndex < frames.Length && timeInFrame >= frames[frameIndex].duration)
        {
            StrokeFrame finished = frames[frameIndex++];
            timeInFrame -= finished.duration;
            title.sprite = finished.sprite;
            previousTip = finished.tip;
        }

        if (frameIndex == frames.Length)
        {
            float exit = Mathf.Clamp01(timeInFrame / ExitDuration);
            PlaceBrush(previousTip + new Vector2(0.16f, 0.24f) * exit);
            brush.color = new Color(brushColor.r, brushColor.g, brushColor.b, brushColor.a * (1f - exit));
            if (exit >= 1f)
            {
                brush.enabled = false;
                enabled = false;
            }
            return;
        }

        StrokeFrame frame = frames[frameIndex];
        float progress = timeInFrame / frame.duration;
        Vector2 tip = Vector2.Lerp(previousTip, frame.tip, progress);
        if ((frame.tip - previousTip).sqrMagnitude > LiftDistance * LiftDistance)
            tip.y += Mathf.Sin(progress * Mathf.PI) * 0.14f;

        if (progress >= InkReveal)
            title.sprite = frame.sprite;

        PlaceBrush(tip);
    }

    private void PlaceBrush(Vector2 tip)
    {
        brush.transform.localPosition = tip - brushTipOffset;
    }
}
