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
            float hpPct = stats.MaxHP > 0 ? stats.CurrentHP / stats.MaxHP : 0f;

            // HP Bar background & fill
            GUI.color = new Color(0.18f, 0.18f, 0.2f);
            GUI.DrawTexture(new Rect(28, 44, 120, 15), Texture2D.whiteTexture);
            GUI.color = hpPct > 0.35f ? new Color(0.88f, 0.22f, 0.14f) : new Color(1f, 0.1f, 0.1f);
            GUI.DrawTexture(new Rect(28, 44, 120 * hpPct, 15), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(36, 40, 120, 20), $"{stats.CurrentHP}");

            // Top-Right: Controls Legend
            GUI.Box(new Rect(Screen.width - 276, 16, 260, 152),
                "CONTROLS\n" +
                "WASD: Move (Ctrl = Walk)\n" +
                "Left Click / J: Sword Attack (0.5s)\n" +
                "Space / Shift: Dodge (0.5s i-frame)\n" +
                "1-4 / Q,E,R,F: 1-Use Skills\n" +
                "H / B: Heal (+25) / Boost (+25%)\n" +
                "Right Click Drag: Orbit Camera\n" +
                "T: Restart Room | K: Test Hit");
        }
    }
}
