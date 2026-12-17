using UnityEngine;
using DungeonSlayers.Combat;

namespace DungeonSlayers.CameraSystem
{
    /// <summary>
    /// Smooth third-person action-RPG camera for Dungeon Slayers with
    /// wall, ceiling, floor, and gate collision avoidance.
    /// Hold Right Mouse Button to orbit, scroll wheel to zoom.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class ThirdPersonCamera : MonoBehaviour
    {
        public Transform target;
        public Vector3 targetOffset = new Vector3(0f, 1.55f, 0f);

        [Header("Distance & Orbit")]
        public float distance = 5.4f;
        public float minDistance = 2.2f;
        public float maxDistance = 8.5f;
        public float pitch = 20f;
        public float minPitch = -5f;
        public float maxPitch = 45f; // Stays cleanly below the 6m dungeon ceiling
        public float yaw = 0f;
        public float orbitSensitivity = 3.5f;

        [Header("Wall Collision")]
        public LayerMask collisionLayers = Physics.DefaultRaycastLayers;
        public float collisionRadius = 0.35f;
        public float wallBuffer = 0.12f;
        public float minCollisionDistance = 0.45f;
        public float returnSpeed = 8f;

        private float currentDistance;
        private Camera cam;

        private void Start()
        {
            cam = GetComponent<Camera>();
            if (cam != null) cam.nearClipPlane = 0.05f;
            currentDistance = distance;
            if (target != null) yaw = target.eulerAngles.y;
        }

        private void LateUpdate()
        {
            if (target == null) return;

            if (Input.GetMouseButton(1))
            {
                yaw += Input.GetAxis("Mouse X") * orbitSensitivity;
                pitch -= Input.GetAxis("Mouse Y") * orbitSensitivity;
                pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
            }

            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.001f)
                distance = Mathf.Clamp(distance - scroll * 3.5f, minDistance, maxDistance);

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pivot = target.position + targetOffset;
            Vector3 backward = rot * Vector3.back;

            float allowedDistance = ComputeAllowedDistance(pivot, backward, distance);

            // Snap inward immediately on wall contact so the camera never clips outside;
            // ease smoothly back out when space opens up.
            if (allowedDistance < currentDistance)
                currentDistance = allowedDistance;
            else
                currentDistance = Mathf.MoveTowards(currentDistance, allowedDistance, returnSpeed * Time.deltaTime);

            transform.position = pivot + backward * currentDistance;
            transform.rotation = rot;
        }

        private float ComputeAllowedDistance(Vector3 pivot, Vector3 direction, float desiredDist)
        {
            float nearest = desiredDist;

            // Primary sphere cast (keeps camera frustum edges clear of walls/ceilings/gates)
            RaycastHit[] sphereHits = Physics.SphereCastAll(
                pivot, collisionRadius, direction, desiredDist,
                collisionLayers, QueryTriggerInteraction.Ignore
            );

            foreach (var hit in sphereHits)
            {
                if (ShouldIgnoreHit(hit.transform)) continue;
                if (hit.distance <= 0f) continue;

                float candidate = Mathf.Max(minCollisionDistance, hit.distance - wallBuffer);
                if (candidate < nearest) nearest = candidate;
            }

            // Center raycast fallback catches walls even if the sphere started grazing a corner
            RaycastHit[] rayHits = Physics.RaycastAll(
                pivot, direction, desiredDist,
                collisionLayers, QueryTriggerInteraction.Ignore
            );

            foreach (var hit in rayHits)
            {
                if (ShouldIgnoreHit(hit.transform)) continue;
                if (hit.distance <= 0f) continue;

                float candidate = Mathf.Max(minCollisionDistance, hit.distance - (collisionRadius + wallBuffer));
                if (candidate < nearest) nearest = candidate;
            }

            return nearest;
        }

        private bool ShouldIgnoreHit(Transform t)
        {
            if (t == null) return true;
            if (target != null && (t == target || t.IsChildOf(target))) return true;
            if (t.GetComponentInParent<RoomEnemy>() != null) return true;
            if (t.GetComponentInParent<IDamageable>() != null) return true;
            return false;
        }
    }
}
