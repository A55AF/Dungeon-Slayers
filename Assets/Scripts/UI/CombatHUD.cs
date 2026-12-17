using System.Collections.Generic;
using UnityEngine;
using DungeonSlayers.Player;

namespace DungeonSlayers.UI
{
    /// <summary>
    /// Clean runtime HUD showing Knight HP, State, 4 One-Use Skills, Cooldowns,
    /// Inventory items, Combat Log, and Controls.
    /// </summary>
    public class CombatHUD : MonoBehaviour
    {
        public RengokuController player;
        private KnightStats stats;
        private SkillSystem skills;
        private readonly Queue<string> logLines = new Queue<string>();

        private void Start()
        {
            if (player == null) player = FindObjectOfType<RengokuController>();
            if (player != null)
            {
                stats = player.GetComponent<KnightStats>();
                skills = player.GetComponent<SkillSystem>();
                player.OnCombatLog += PushLog;
            }
        }

        private void OnDestroy()
        {
            if (player != null) player.OnCombatLog -= PushLog;
        }

        private void PushLog(string line)
        {
            logLines.Enqueue(line);
            while (logLines.Count > 5) logLines.Dequeue();
        }

        private void OnGUI()
        {
            if (player == null || stats == null || skills == null) return;

            // Top-Left: Knight Stats & HP Bar
            GUI.Box(new Rect(16, 16, 310, 128), "DUNGEON SLAYERS — RENGOKU");
            float hpPct = stats.MaxHP > 0 ? stats.CurrentHP / stats.MaxHP : 0f;

            // HP Bar background & fill
            GUI.color = new Color(0.18f, 0.18f, 0.2f);
            GUI.DrawTexture(new Rect(28, 44, 286, 22), Texture2D.whiteTexture);
            GUI.color = hpPct > 0.35f ? new Color(0.88f, 0.22f, 0.14f) : new Color(1f, 0.1f, 0.1f);
            GUI.DrawTexture(new Rect(28, 44, 286 * hpPct, 22), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(36, 45, 270, 20), $"HP: {stats.CurrentHP:0} / {stats.MaxHP:0}   [{stats.CurrentState}]");

            GUI.Label(new Rect(28, 72, 290, 20), $"ATK: {stats.AttackPower:0.#}  |  CRIT: {stats.CritRate:0}% (+{stats.CritHitDamage:0}%)");
            GUI.Label(new Rect(28, 94, 290, 20), $"[H] Heal Potions: {stats.healingItems}   [B] Str Boosts: {stats.strengthBoosts}");
            string dodgeTxt = player.DodgeCooldownRemaining > 0f ? $"CD {player.DodgeCooldownRemaining:0.0}s" : "READY";
            string shieldTxt = skills.ShieldTimeRemaining > 0f ? $"  |  SHIELD {skills.ShieldTimeRemaining:0.0}s" : "";
            GUI.Label(new Rect(28, 116, 290, 20), $"Dodge [Space]: {dodgeTxt}{shieldTxt}");

            // Bottom-Center: 4 One-Use-Per-Room Skill Slots
            float slotW = 148f;
            float slotH = 74f;
            float gap = 10f;
            float totalW = slotW * 4 + gap * 3;
            float startX = (Screen.width - totalW) * 0.5f;
            float startY = Screen.height - slotH - 18f;

            string[] hotkeys = { "[1 / Q]", "[2 / E]", "[3 / R]", "[4 / F]" };
            for (int i = 0; i < skills.skills.Length && i < 4; i++)
            {
                var s = skills.skills[i];
                bool avail = s.CanUse;
                GUI.color = avail ? new Color(1f, 0.86f, 0.55f) : new Color(0.45f, 0.45f, 0.48f);
                Rect r = new Rect(startX + i * (slotW + gap), startY, slotW, slotH);
                string status = avail ? "AVAILABLE (1/Room)" : "USED";
                GUI.Box(r, $"{hotkeys[i]} {s.displayName}\n{s.description}\n{status}");
            }
            GUI.color = Color.white;

            // Top-Right: Controls Legend
            GUI.Box(new Rect(Screen.width - 276, 16, 260, 152),
                "CONTROLS\n" +
                "WASD: Move (Ctrl = Walk)\n" +
                "LMB / J: Sword Attack (0.5s)\n" +
                "Space / Shift: Dodge (0.5s i-frame)\n" +
                "1-4 / Q,E,R,F: 1-Use Skills\n" +
                "H / B: Heal (+25) / Boost (+25%)\n" +
                "RMB Drag: Orbit Camera\n" +
                "T: Restart Room | K: Test Hit");

            // Bottom-Left: Combat Log
            if (logLines.Count > 0)
            {
                string joined = string.Join("\n", logLines.ToArray());
                GUI.Box(new Rect(16, Screen.height - 122, 300, 104), joined);
            }

            // Left-Middle: Dungeon Rooms Progress (when DungeonManager is in scene)
            DungeonManager dungeon = DungeonManager.Instance;
            if (dungeon != null && dungeon.rooms != null && dungeon.rooms.Length > 0)
            {
                float boxH = 32f + dungeon.rooms.Length * 22f + (dungeon.Victory ? 24f : 0f);
                GUILayout.BeginArea(new Rect(16, 152, 310, boxH), GUI.skin.box);
                GUILayout.Label("DUNGEON PROGRESS");
                foreach (RoomController room in dungeon.rooms)
                {
                    if (room == null) continue;
                    string line = $"Room {room.roomNumber}: {room.State}";
                    if (room.State == RoomState.Active)
                    {
                        bool bossFight = room.hasBoss && room.CurrentWave >= room.waves.Length;
                        line += bossFight ? " - BOSS!" : $" - {room.LiveEnemies.Count} enemies left";
                    }
                    GUILayout.Label(line);
                }
                if (dungeon.Victory)
                {
                    GUI.color = new Color(1f, 0.85f, 0.25f);
                    GUILayout.Label("VICTORY! FINAL BOSS DEFEATED!");
                    GUI.color = Color.white;
                }
                GUILayout.EndArea();
            }
        }
    }
}
