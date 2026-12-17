using UnityEngine;

/// <summary>
/// An invisible box just inside a room's entrance.
/// When the knight (tagged "Player") walks into it, the room starts.
/// </summary>
[RequireComponent(typeof(Collider))]
public class RoomEntryTrigger : MonoBehaviour
{
    public RoomController room;

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player")) room.StartRoom();
    }
}
