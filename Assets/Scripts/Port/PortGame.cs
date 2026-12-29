// kit/combat_test.gd + kit/plasma/trial.gd karşılığı: deneme sahnesi denetleyicisi.
// Mesajlar (show_message / show_alert), F2 yavaş çekim, F4 çatışma, F5 pompa sesi.
// Godot denemesindeki gibi düşmanlar başta bekler; F4 (ya da ilk atış) çatışmayı başlatır.
using System.Collections.Generic;
using UnityEngine;

namespace Hegemony.Port
{
    public class PortGame : MonoBehaviour
    {
        public static PortGame Instance;
        public static bool FirstKillShown;
        // Deneme koridorunun sınırları (Codex'in Unity koridoru: 4,4 m genişlik, z 0..32)
        public static float CorridorHalfWidth = 2.2f, CorridorCenterX = 0f, CorridorMinZ = 0.32f, CorridorMaxZ = 31.68f;
        public bool combat;
        public static bool Combat { get { return Instance == null || Instance.combat; } }
        bool slow;

        string message = "";
        float messageUntil;
        Color messageColor = Color.white;

        void Awake() { Instance = this; FirstKillShown = false; }
        void OnDestroy() { if (Instance == this) Instance = null; }

        void Start()
        {
            ShowMessage("F2  Yavaş çekim     F4  Çatışma     F5  Pompa sesi", 3f);
        }

        public void ShowMessage(string text, float duration = 3f)
        {
            message = text;
            messageColor = Color.white;
            messageUntil = Time.time + duration;
        }

        public void ShowAlert(string text, float duration = 3f)
        {
            ShowMessage(text, duration);
            messageColor = new Color(1f, 0.2f, 0.15f);
        }

        public bool holdCombat;   // otomatik prova: çatışmayı başlatma
        public void OnPlayerFired() { if (!holdCombat) StartCombat(); }

        public void StartCombat()
        {
            if (combat || holdCombat) return;
            combat = true;
        }

        void Update()
        {
            var p = PortPlayer.Instance;
            if (Input.GetKeyDown(KeyCode.F2) && Time.timeScale > 0f)
            {
                slow = !slow;
                Time.timeScale = slow ? 0.33f : 1f;
                if (p != null) p.SetSlowMotion(Time.timeScale);
                ShowMessage(slow ? "Yavaş çekim" : "Normal hız", 0.55f);
            }
            if (Input.GetKeyDown(KeyCode.F4)) StartCombat();
            if (Input.GetKeyDown(KeyCode.F5) && p != null && !p.isFiring) p.pumpSound.Play();
        }

        GUIStyle style;
        public void DrawMessages(float s)
        {
            if (string.IsNullOrEmpty(message) || Time.time > messageUntil) return;
            if (style == null) style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperCenter, wordWrap = false };
            style.fontSize = Mathf.Max(12, (int)(36 * s));
            var r = new Rect(0, 120 * s, Screen.width, 400 * s);
            // 8 piksellik siyah dış çizgi
            style.normal.textColor = Color.black;
            float o = 3f * s;
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    if (dx != 0 || dy != 0) GUI.Label(new Rect(r.x + dx * o, r.y + dy * o, r.width, r.height), message, style);
            style.normal.textColor = messageColor;
            GUI.Label(r, message, style);
        }

        void OnDisable() { Time.timeScale = 1f; }
    }
}
