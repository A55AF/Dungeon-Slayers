using UnityEngine;

/// <summary>
/// A wall that sinks into the floor when opened and rises when closed.
/// Put it in a doorway. It starts closed.
/// </summary>
public class Gate : MonoBehaviour
{
    [Tooltip("How far the gate sinks when it opens (use the gate's height).")]
    public float openDepth = 6.5f;

    [Tooltip("How fast the gate moves, in meters per second.")]
    public float speed = 6f;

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
        return IsOpen ? closedPosition + Vector3.down * openDepth : closedPosition;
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
