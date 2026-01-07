using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    public Transform target;
    public float smoothTime = 0.2f;
    public float zOffset = -10f;

    Vector3 velocity = Vector3.zero;

    // world bounds (the room bounds you pass in)
    private Bounds currentBounds;
    private bool hasBounds = false;

    // allowed center positions after considering camera extents
    private Vector2 minCenter;
    private Vector2 maxCenter;

    Camera cam;
    int prevW, prevH;
    float prevOrthoSize;

    void Awake()
    {
        cam = GetComponent<Camera>();
        if (cam == null) cam = Camera.main;
        prevW = Screen.width; prevH = Screen.height;
        prevOrthoSize = cam != null ? cam.orthographicSize : 0f;
    }

    void LateUpdate()
    {
        if (target == null) return;

        // Recalc allowed centers if screen or ortho size changed
        if (cam != null && (Screen.width != prevW || Screen.height != prevH ||
            (cam.orthographic && Mathf.Abs(cam.orthographicSize - prevOrthoSize) > 0.001f)))
        {
            prevW = Screen.width; prevH = Screen.height;
            prevOrthoSize = cam.orthographicSize;
            if (hasBounds) RecalculateCenterLimits();
        }

        Vector3 desired = new Vector3(target.position.x, target.position.y, zOffset);
        Vector3 smoothPos = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);

        if (hasBounds)
        {
            float clampedX = Mathf.Clamp(smoothPos.x, minCenter.x, maxCenter.x);
            float clampedY = Mathf.Clamp(smoothPos.y, minCenter.y, maxCenter.y);
            transform.position = new Vector3(clampedX, clampedY, smoothPos.z);
        }
        else
        {
            transform.position = new Vector3(smoothPos.x, smoothPos.y, smoothPos.z);
        }
    }

    /// <summary>
    /// Set room bounds (world-space Bounds). Camera will be confined inside this bounds.
    /// </summary>
    public void SetBounds(Bounds b)
    {
        currentBounds = b;
        hasBounds = true;
        RecalculateCenterLimits();
        Debug.Log($"Camera bounds set. Room: {b.min} -> {b.max}. Allowed center: {minCenter} -> {maxCenter}");
    }

    public void SetBounds(Collider2D col) => SetBounds(col.bounds);

    void RecalculateCenterLimits()
    {
        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        if (!cam.orthographic)
        {
            Debug.LogWarning("CameraFollow: camera is not orthographic. Confiner calculations assume orthographic camera for 2D.");
        }

        // camera extents in world units
        float halfHeight = cam.orthographic ? cam.orthographicSize : 1f;
        float halfWidth = halfHeight * cam.aspect;

        // allowed center positions so viewport stays inside room
        Vector2 allowedMin = new Vector2(currentBounds.min.x + halfWidth, currentBounds.min.y + halfHeight);
        Vector2 allowedMax = new Vector2(currentBounds.max.x - halfWidth, currentBounds.max.y - halfHeight);

        // if room is smaller than camera, lock to room center on that axis
        if (allowedMin.x > allowedMax.x)
        {
            float centerX = (currentBounds.min.x + currentBounds.max.x) * 0.5f;
            allowedMin.x = allowedMax.x = centerX;
        }
        if (allowedMin.y > allowedMax.y)
        {
            float centerY = (currentBounds.min.y + currentBounds.max.y) * 0.5f;
            allowedMin.y = allowedMax.y = centerY;
        }

        minCenter = allowedMin;
        maxCenter = allowedMax;
    }

    // Optional: draw allowed center rect in editor for debugging
    void OnDrawGizmosSelected()
    {
        if (!hasBounds) return;
        Gizmos.color = Color.cyan;
        Vector3 bl = new Vector3(minCenter.x, minCenter.y, 0);
        Vector3 br = new Vector3(maxCenter.x, minCenter.y, 0);
        Vector3 tr = new Vector3(maxCenter.x, maxCenter.y, 0);
        Vector3 tl = new Vector3(minCenter.x, maxCenter.y, 0);
        Gizmos.DrawLine(bl, br); Gizmos.DrawLine(br, tr); Gizmos.DrawLine(tr, tl); Gizmos.DrawLine(tl, bl);

        // draw original room bounds too
        Gizmos.color = Color.yellow;
        Vector3 rb_bl = new Vector3(currentBounds.min.x, currentBounds.min.y, 0);
        Vector3 rb_tr = new Vector3(currentBounds.max.x, currentBounds.max.y, 0);
        Vector3 rb_br = new Vector3(rb_tr.x, rb_bl.y, 0);
        Vector3 rb_tl = new Vector3(rb_bl.x, rb_tr.y, 0);
        Gizmos.DrawLine(rb_bl, rb_br); Gizmos.DrawLine(rb_br, rb_tr); Gizmos.DrawLine(rb_tr, rb_tl); Gizmos.DrawLine(rb_tl, rb_bl);
    }
}
