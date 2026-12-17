using UnityEngine;

/// <summary>
/// TEMPORARY third-person camera: stays behind and above the target.
/// Hold the right mouse button and move the mouse to turn around.
/// </summary>
public class PlaceholderThirdPersonCamera : MonoBehaviour
{
    public Transform target;
    public float distance = 7f;
    public float height = 4f;
    public float turnSpeed = 3f;

    float yaw;

    void LateUpdate()
    {
        if (target == null) return;

        if (Input.GetMouseButton(1)) yaw += Input.GetAxis("Mouse X") * turnSpeed;

        Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
        transform.position = target.position + rotation * new Vector3(0f, height, -distance);
        transform.LookAt(target.position + Vector3.up * 1.5f);
    }
}
