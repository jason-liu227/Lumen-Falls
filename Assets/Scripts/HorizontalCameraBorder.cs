using Unity.Cinemachine;
using UnityEngine;

/// <summary>Confines the full orthographic viewport to the level's horizontal edges.</summary>
[ExecuteAlways]
[DisallowMultipleComponent]
[AddComponentMenu("Cinemachine/Extensions/Horizontal Camera Border")]
public sealed class HorizontalCameraBorder : CinemachineExtension
{
    [Tooltip("Left edge of the level, in world-space X coordinates.")]
    [SerializeField] private float leftBorder = -23.26f;

    [Tooltip("Right edge of the level, in world-space X coordinates.")]
    [SerializeField] private float rightBorder = 112.74f;

    protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam,
        CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
    {
        if (stage != CinemachineCore.Stage.Finalize || !state.Lens.Orthographic)
            return;

        float left = Mathf.Min(leftBorder, rightBorder);
        float right = Mathf.Max(leftBorder, rightBorder);
        float halfWidth = state.Lens.OrthographicSize * state.Lens.Aspect;
        float minimumCenter = left + halfWidth;
        float maximumCenter = right - halfWidth;
        float currentX = state.GetCorrectedPosition().x;

        // Keep the viewport entirely inside the level, not just its center.
        // If a future level is narrower than the viewport, center it instead.
        float clampedX = minimumCenter <= maximumCenter
            ? Mathf.Clamp(currentX, minimumCenter, maximumCenter)
            : (left + right) * 0.5f;

        // Correct X only, leaving Cinemachine's vertical tracking untouched.
        state.PositionCorrection += Vector3.right * (clampedX - currentX);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.8f, 0.25f, 1f);
        Gizmos.DrawLine(new Vector3(leftBorder, -25f, 0f), new Vector3(leftBorder, 25f, 0f));
        Gizmos.DrawLine(new Vector3(rightBorder, -25f, 0f), new Vector3(rightBorder, 25f, 0f));
    }
}
