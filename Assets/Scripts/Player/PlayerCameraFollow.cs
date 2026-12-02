using UnityEngine;

[RequireComponent(typeof(Camera))]
[DefaultExecutionOrder(-10)]
public sealed class PlayerCameraFollow : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] Transform spaceBackground;
    [SerializeField] RectTransform topHud, inventoryBar;
    [SerializeField, Min(0f)] float playerClearance = 1.4f;

    Camera roomCamera;
    Vector3 roomStart, backgroundStart;

    void Awake()
    {
        roomCamera = GetComponent<Camera>();
        roomStart = transform.position;
        if (spaceBackground != null) backgroundStart = spaceBackground.position;
    }

    void LateUpdate()
    {
        if (target == null || spaceBackground == null || topHud == null || inventoryBar == null) return;
        Rect viewport = roomCamera.pixelRect;
        if (viewport.height <= 0f) return;

        float viewHeight = 2f * roomCamera.orthographicSize;
        float bottom = ScreenY(inventoryBar, inventoryBar.rect.yMax);
        float top = ScreenY(topHud, topHud.rect.yMin);
        float minY = ((bottom - viewport.yMin) / viewport.height - .5f) * viewHeight + playerClearance;
        float maxY = ((top - viewport.yMin) / viewport.height - .5f) * viewHeight - playerClearance;
        if (minY > maxY) minY = maxY = (minY + maxY) * .5f;

        float playerY = Vector3.Dot(target.position - roomStart, transform.up);
        Vector3 offset = transform.up * (playerY - Mathf.Clamp(playerY, minY, maxY));
        transform.position = roomStart + offset;
        spaceBackground.position = backgroundStart + offset;
    }

    static float ScreenY(RectTransform rect, float localY) =>
        RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(new Vector3(rect.rect.center.x, localY))).y;
}
