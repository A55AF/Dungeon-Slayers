using UnityEngine;

/// <summary>
/// A barred door (portcullis) that rises into the wall when opened and drops when closed.
/// Put it in a doorway. It starts closed.
/// </summary>
public class Gate : MonoBehaviour
{
    [Tooltip("How far the gate rises when it opens (a bit more than the doorway's height).")]
    public float openHeight = 4.2f;

    [Tooltip("How fast the gate moves, in meters per second.")]
    public float speed = 4f;

    public bool IsOpen { get; private set; }

    Vector3 closedPosition;
    bool remembered;

    void Awake()
    {
        RememberClosedPosition();
    }

    public void Open()
    {
        RememberClosedPosition();
        IsOpen = true;
        SnapIfNotPlaying();
    }

    public void Close()
    {
        RememberClosedPosition();
        IsOpen = false;
        SnapIfNotPlaying();
    }

    void Update()
    {
        // Slide toward the open or closed position a little every frame.
        transform.localPosition = Vector3.MoveTowards(
            transform.localPosition, TargetPosition(), speed * Time.deltaTime);
    }

    Vector3 TargetPosition()
    {
        return IsOpen ? closedPosition + Vector3.up * openHeight : closedPosition;
    }

    void RememberClosedPosition()
    {
        if (remembered) return;
        closedPosition = transform.localPosition;
        remembered = true;
    }

    // In the editor (and in tests) Update() does not run, so jump straight there.
    void SnapIfNotPlaying()
    {
        if (!Application.isPlaying) transform.localPosition = TargetPosition();
    }
}
