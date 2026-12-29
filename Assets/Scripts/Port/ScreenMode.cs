// Oyun tam ekran (pencereli tam ekran, ekranın kendi çözünürlüğü) açılır.
// F11 ya da Alt+Enter: tam ekran <-> pencere. Editörde dokunmaz.
// (Player Settings'te pencere modu seçili ve DeckBuilder bunu Windowed yapıyor; bu betik çalışma anında düzeltir.)
using UnityEngine;

namespace Hegemony.Port
{
    public class ScreenMode : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (Application.isEditor) return;
            SetFull(true);
            var go = new GameObject("Ekran modu");
            DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideInHierarchy;
            go.AddComponent<ScreenMode>();
        }

        static void SetFull(bool full)
        {
            if (full)
            {
                var r = Screen.currentResolution;
                Screen.SetResolution(r.width, r.height, FullScreenMode.FullScreenWindow);
            }
            else
            {
                Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            }
        }

        void Update()
        {
            bool alt = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
            if (Input.GetKeyDown(KeyCode.F11) || (alt && Input.GetKeyDown(KeyCode.Return)))
                SetFull(Screen.fullScreenMode == FullScreenMode.Windowed);
        }
    }
}
