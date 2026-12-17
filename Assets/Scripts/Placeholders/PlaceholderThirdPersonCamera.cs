using UnityEngine;

/// <summary>
/// TEMPORARY third-person camera: orbits behind the target and never goes through walls.
/// Hold the right mouse button and move the mouse to look around.
///
/// How it avoids walls: every frame it casts a small sphere from the knight's head
/// toward where the camera wants to be. If a wall is in the way, the camera stops
/// just in front of that wall instead of going through it.
/// </summary>
public class PlaceholderThirdPersonCamera : MonoBehaviour
{
    public Transform target;

    [Header("Position")]
    public float distance = 6f;
    public float lookHeight = 1.6f;

    [Header("Mouse")]
    public float turnSpeed = 3f;
    public float minPitch = -10f;
    [Tooltip("Kept low enough that the camera stays below the top of the 6 m walls.")]
    public float maxPitch = 45f;

    [Header("Walls")]
    [Tooltip("Size of the sphere used to detect walls. Bigger = keeps further from walls.")]
    public float collisionRadius = 0.35f;
    [Tooltip("How quickly the camera moves back out after a wall is no longer in the way.")]
    public float returnSpeed = 6f;

    float yaw;
    float pitch = 25f;
    float currentDistance;

    void Start()
    {
        currentDistance = distance;
        if (target != null) yaw = target.eulerAngles.y;

        // Stop the near edge of the view from cutting into walls when the camera is close.
        GetComponent<Camera>().nearClipPlane = 0.05f;
    }

    void LateUpdate()
    {
        if (target == null) return;

        if (Input.GetMouseButton(1))
        {
            yaw += Input.GetAxis("Mouse X") * turnSpeed;
            pitch -= Input.GetAxis("Mouse Y") * turnSpeed;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        }

        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 head = target.position + Vector3.up * lookHeight;
        Vector3 backward = rotation * Vector3.back;

        // How far back can we go before hitting a wall?
        float allowed = DistanceToWall(head, backward);

        // Snap in at once when a wall is in the way; ease back out when it is clear.
        currentDistance = allowed < currentDistance
            ? allowed
            : Mathf.MoveTowards(currentDistance, allowed, returnSpeed * Time.deltaTime);

        transform.position = head + backward * currentDistance;
        transform.rotation = rotation;
    }

    float DistanceToWall(Vector3 from, Vector3 direction)
    {
        float nearest = distance;
        RaycastHit[] hits = Physics.SphereCastAll(from, collisionRadius, direction, distance,
                                                  Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit hit in hits)
        {
            // Only walls, floors and gates block the camera, not the knight or enemies.
            if (hit.transform == target || hit.transform.GetComponentInParent<RoomEnemy>() != null) continue;
            // A hit at distance 0 means the sphere started inside something; ignore it.
            if (hit.distance <= 0f) continue;
            if (hit.distance < nearest) nearest = hit.distance;
        }
        return nearest;
    }
}
