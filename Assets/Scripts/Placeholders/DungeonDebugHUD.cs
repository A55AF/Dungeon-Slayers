using UnityEngine;

/// <summary>
/// TEMPORARY on-screen text showing the room flow, until the real UI exists.
/// </summary>
public class DungeonDebugHUD : MonoBehaviour
{
    public PlaceholderKnight knight;

    void OnGUI()
    {
        DungeonManager dungeon = DungeonManager.Instance;
        if (dungeon == null) return;

        GUILayout.BeginArea(new Rect(10, 10, 320, 260), GUI.skin.box);

        GUILayout.Label("Dungeon " + dungeon.Level + " of " + dungeon.dungeonsToWin);
        if (knight != null) GUILayout.Label("Knight HP: " + Mathf.CeilToInt(knight.Hp));

        foreach (RoomController room in dungeon.rooms)
        {
            string line = "Room " + room.roomNumber + ": " + room.State;
            if (room.State == RoomState.Active)
            {
                bool bossFight = room.hasBoss && room.CurrentWave >= room.waves.Length;
                line += bossFight
                    ? "  - BOSS"
                    : "  - wave " + (room.CurrentWave + 1) + "/" + room.waves.Length
                      + ", " + room.LiveEnemies.Count + " left";
            }
            GUILayout.Label(line);
        }

        if (dungeon.Victory) GUILayout.Label("VICTORY!");
        GUILayout.Label("WASD move, Space attack, K die, / kill all, RMB turn");

        GUILayout.EndArea();
    }
}
