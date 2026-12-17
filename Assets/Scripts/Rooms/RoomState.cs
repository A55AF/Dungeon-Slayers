/// <summary>
/// The four states a room can be in.
/// Locked   -> the knight cannot enter yet (gates closed).
/// Unlocked -> the entry gate is open; the room starts when the knight walks in.
/// Active   -> the fight is on; the gates are closed behind the knight.
/// Cleared  -> the boss is dead; the exit gate is open.
/// </summary>
public enum RoomState
{
    Locked,
    Unlocked,
    Active,
    Cleared
}
