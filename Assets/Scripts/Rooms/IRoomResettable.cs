/// <summary>
/// The knight implements this so a room can save and restore it
/// without knowing anything else about the knight's code.
/// </summary>
public interface IRoomResettable
{
    /// <summary>Called when the knight enters a room: remember HP, gold, inventory, gear.</summary>
    void SaveState();

    /// <summary>Called when the knight dies: go back to what SaveState() remembered.</summary>
    void RestoreState();

    /// <summary>Called when a room starts or restarts: recharge every skill.</summary>
    void OnRoomStarted();
}
