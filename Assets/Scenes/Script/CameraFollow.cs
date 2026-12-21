using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField, Min(0f)] private float followSpeed = 5f;

    private Vector3 offset;
    private Camera view;
    private UnityEngine.Tilemaps.Tilemap ground;
    private bool firstFrame = true;

    private void Awake()
    {
        if (target != null)
        {
            view = GetComponent<Camera>();
            ground = GameObject.Find("Ground")?.GetComponent<UnityEngine.Tilemaps.Tilemap>();
            offset = transform.position - target.position;
        }
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        Vector3 targetPosition = target.position + offset;
        float interpolation = 1f - Mathf.Exp(-followSpeed * Time.deltaTime);
        var next = firstFrame ? targetPosition : Vector3.Lerp(transform.position, targetPosition, interpolation);
        firstFrame = false;
        if (ground && view && view.orthographic)
        {
            var bounds = ground.localBounds;
            var center = ground.transform.TransformPoint(bounds.center);
            float height = view.orthographicSize;
            float dx = Mathf.Max(0, bounds.extents.x - height * view.aspect);
            float dy = Mathf.Max(0, bounds.extents.y - height);
            next.x = Mathf.Clamp(next.x, center.x - dx, center.x + dx);
            next.y = Mathf.Clamp(next.y, center.y - dy, center.y + dy);
        }
        transform.position = next;
    }
}
