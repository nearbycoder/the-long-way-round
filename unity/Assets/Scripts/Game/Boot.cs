using UnityEngine;
namespace LongWay {
/// The scene is empty on purpose: everything is made here, in this order.
public static class Boot {
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Go() {
    if (Game.I != null) return; foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include)) Object.Destroy(c.gameObject);
    foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include)) Object.Destroy(l.gameObject);
    var g = new GameObject("Game"); Object.DontDestroyOnLoad(g); g.AddComponent<Game>(); Web.Watch();
    var cam = new GameObject("Camera") { tag = "MainCamera" }; Object.DontDestroyOnLoad(cam); cam.AddComponent<Camera>(); cam.AddComponent<AudioListener>(); cam.AddComponent<CameraRig>();
    foreach (var n in new[] { "ThrowInput", "Look", "TableView", "WorldsView", "CometsView", "AimView", "Fx", "Conductor", "Ui", "Glue", "Tester" }) {
      var t = typeof(Boot).Assembly.GetType("LongWay." + n); if (t == null) { Debug.LogWarning("BOOT no " + n); continue; }
      if (Object.FindAnyObjectByType(t) != null) continue; var o = new GameObject(n); Object.DontDestroyOnLoad(o); try { o.AddComponent(t); } catch (System.Exception e) { Debug.LogException(e); }
    }
    if (CameraRig.I) CameraRig.I.Snap();
  }
}
/// The few things a browser has to be asked for.
public static class Web {
#if UNITY_WEBGL && !UNITY_EDITOR
  [System.Runtime.InteropServices.DllImport("__Internal")] static extern void TlwrWatch(); [System.Runtime.InteropServices.DllImport("__Internal")] static extern string TlwrQuery(); [System.Runtime.InteropServices.DllImport("__Internal")] static extern void TlwrCopy(string t);
  [System.Runtime.InteropServices.DllImport("__Internal")] static extern int TlwrCalm(); [System.Runtime.InteropServices.DllImport("__Internal")] static extern void TlwrFull(); [System.Runtime.InteropServices.DllImport("__Internal")] static extern string TlwrSafe(); [System.Runtime.InteropServices.DllImport("__Internal")] static extern void TlwrBuzz(int ms);
  public static void Watch() => TlwrWatch(); public static string Query() => TlwrQuery(); public static void Copy(string t) { TlwrCopy(t); GUIUtility.systemCopyBuffer = t; } public static bool Calm() => TlwrCalm() == 1; public static void Fullscreen() => TlwrFull(); public static string Safe() => TlwrSafe(); public static void Buzz(int ms) => TlwrBuzz(ms);
#else
  public static void Watch() { } public static string Query() => ""; public static void Copy(string t) => GUIUtility.systemCopyBuffer = t; public static bool Calm() => false; public static void Fullscreen() => Screen.fullScreen = !Screen.fullScreen; public static string Safe() => "";
  public static void Buzz(int ms) {
#if UNITY_ANDROID && !UNITY_EDITOR
    if (ms > 25) Handheld.Vibrate();
#endif
  }
#endif
}
}
