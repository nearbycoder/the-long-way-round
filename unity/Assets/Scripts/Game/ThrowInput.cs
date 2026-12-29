using LongWay.Core; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
namespace LongWay {
/// Pull back from anywhere and let go. Mouse, finger, keys and pad all end in the same two numbers: an angle and a strength.
[DefaultExecutionOrder(-60)]
public sealed class ThrowInput : MonoBehaviour {
  public static ThrowInput I; public double Angle = Mathf.PI * .5, Power; public bool KeysUsed, PadUsed; public int Throws; public System.Action<int> OnWireTap; public float LastInput;
  enum By { None, Pointer, Keys, Pad } By by; public bool ByPointer => by == By.Pointer; Vector2 from, last; float still, again, kAng = 60, kPow = .55f, kShow, pinch; bool repeated, two; int finger = -1; double clickAt;
  void Awake() { I = this; } void OnEnable() { if (!EnhancedTouchSupport.enabled) EnhancedTouchSupport.Enable(); }
  bool Can => Game.I.Phase == Phase.Play || Game.I.Phase == Phase.Title;
  public static float FullPull => Mathf.Min(Screen.width, Screen.height) * .28f;
  void Update() {
    if (Game.I?.Sim == null) return; if (!Can || Game.I.Paused) { Stop(); return; } float dt = Game.Dt;
    Zoom(); Pointer(dt); if (by != By.Pointer) { Keys(dt); Pad(dt); }
    var g = Game.I; g.Aiming = by != By.None && Power > .03;
    if (g.Aiming) { double p = g.Sim.Snap(Angle, Power); g.AimNow = g.Sim.Aim(Angle, p); bool click = g.AimNow.teeth != (int)clickAt; clickAt = g.AimNow.teeth; Audio((float)p, click); } else if (was) Audio(0, false); was = g.Aiming;
    g.Hand = new Vector2(-Mathf.Cos((float)Angle), -Mathf.Sin((float)Angle)) * (float)(g.Aiming ? Power : 0);
  }
  bool was; public static System.Action<float, bool> OnPull; void Audio(float p, bool click) => OnPull?.Invoke(p, click);
  void Stop() { by = By.None; finger = -1; Power = 0; if (Game.I) { Game.I.Aiming = false; Game.I.Hand = default; } }
  void Go(bool keep = false) {
    var g = Game.I; if (Power < .07) { if (!keep) Stop(); return; } if (g.Phase == Phase.Title) g.SetPhase(Phase.Play);
    double p = g.Sim.Snap(Angle, Power); if (g.Sim.ThrowReady >= .999) { g.Sim.Throw(Angle, p); Throws++; } if (!keep) Stop();
  }
  void Pointer(float dt) {
    bool down = false, held = false, up = false; Vector2 pos = last; var ts = Touch.activeTouches;
    if (ts.Count > 0) {
      if (ts.Count > 1) { two = true; if (by == By.Pointer) Stop(); return; } var t = ts[0]; if (two) { return; } pos = t.screenPosition; down = t.phase == UnityEngine.InputSystem.TouchPhase.Began; up = t.phase == UnityEngine.InputSystem.TouchPhase.Ended; if (t.phase == UnityEngine.InputSystem.TouchPhase.Canceled) { Stop(); return; } held = !up;
    } else {
      two = false; var m = Mouse.current; if (m == null) { if (by == By.Pointer) Stop(); return; } pos = m.position.ReadValue(); down = m.leftButton.wasPressedThisFrame; held = m.leftButton.isPressed; up = m.leftButton.wasReleasedThisFrame;
      if (by == By.Pointer && (m.rightButton.wasPressedThisFrame || (Keyboard.current?.escapeKey.wasPressedThisFrame ?? false))) { Stop(); eat = true; return; }
      if (by == By.Pointer && !held && !up) { Stop(); return; }
    }
    if (down) { eat = false; if (UiHook.Blocks != null && UiHook.Blocks(pos)) { eat = true; return; } by = By.Pointer; from = pos; last = pos; still = 0; repeated = false; downAt = Time.unscaledTime; LastInput = Time.unscaledTime; }
    if (eat || by != By.Pointer) return;
    Vector2 d = pos - from; float len = d.magnitude; if ((pos - last).magnitude > Mathf.Max(2, FullPull * .012f)) { still = 0; last = pos; } else still += dt;
    if (len > 3) Angle = System.Math.Atan2(-d.y, -d.x); Power = Mathf.Clamp01((len - FullPull * .05f) / (FullPull * .95f));
    if (held && Power > .1f && Game.I.Sim.S.keys.Contains("hands") && still > 1.1f) { if ((again -= dt) <= 0) { again = 1.1f; repeated = true; Go(true); } } else again = 0;
    if (up) { if (repeated) { Stop(); return; } if (len < FullPull * .05f && Time.unscaledTime - downAt < .4f) { TapAt(pos); Stop(); return; } Go(); }
  }
  bool eat; float downAt;
  void TapAt(Vector2 px) {                                            // tap a wire or a comet to choose it
    if (Game.I.Phase != Phase.Play) return; Vector2 w = CameraRig.I.ScreenToPlane(px); float best = CameraRig.I.HalfHeight * .045f; int id = -1; if ((w - new Vector2(0, -10)).magnitude < 1.6f) { OnWireTap?.Invoke(-1); return; }
    foreach (var c in Game.I.Sim.S.comets) { if (c.path == null) continue; for (int i = 0; i < c.path.Length; i += 2) { float dx = c.path[i] - w.x, dy = c.path[i + 1] - w.y, q = Mathf.Sqrt(dx * dx + dy * dy); if (q < best) { best = q; id = c.id; } } }
    OnWireTap?.Invoke(id);
  }
  void Keys(float dt) {
    var k = Keyboard.current; if (k == null) return; if (UiHook.WantsKeys != null && UiHook.WantsKeys()) { if (by == By.Keys) Stop(); return; }
    float x = (k.rightArrowKey.isPressed || k.dKey.isPressed ? 1 : 0) - (k.leftArrowKey.isPressed || k.aKey.isPressed ? 1 : 0), y = (k.upArrowKey.isPressed || k.wKey.isPressed ? 1 : 0) - (k.downArrowKey.isPressed || k.sKey.isPressed ? 1 : 0);
    float slow = k.leftShiftKey.isPressed ? .25f : 1; if (x != 0 || y != 0 || k.spaceKey.wasPressedThisFrame) { by = By.Keys; KeysUsed = true; kShow = 6; LastInput = Time.unscaledTime; kHold += dt; } else kHold = 0;
    if (by != By.Keys) return; float acc = Mathf.Lerp(.35f, 1, Mathf.Clamp01(kHold * 2)); kAng -= x * dt * 95 * slow * acc; kPow = Mathf.Clamp(kPow + y * dt * .55f * slow * acc, .08f, 1); Angle = kAng * Mathf.Deg2Rad; Power = kPow;
    if ((kShow -= dt) < 0) { Stop(); return; } if (k.spaceKey.wasPressedThisFrame) { Go(true); kShow = Mathf.Min(kShow, 1.6f); } else if (k.spaceKey.isPressed && Game.I.Sim.S.keys.Contains("hands")) { if ((again -= dt) <= 0) { again = 1.1f; Go(true); } } else again = 1.1f;
  }
  float kHold;
  void Pad(float dt) {
    var g = Gamepad.current; if (g == null) return; if (UiHook.WantsKeys != null && UiHook.WantsKeys()) { if (by == By.Pad) Stop(); return; }
    Vector2 s = g.leftStick.ReadValue(); if (s.magnitude < .2f) s = g.rightStick.ReadValue(); bool fire = g.buttonSouth.wasPressedThisFrame || g.rightTrigger.wasPressedThisFrame;
    if (s.magnitude > .2f) { by = By.Pad; PadUsed = true; LastInput = Time.unscaledTime; Angle = System.Math.Atan2(-s.y, -s.x); float want = Mathf.Clamp01((s.magnitude - .2f) / .78f); Power = Mathf.Lerp((float)Power, want, 1 - Mathf.Exp(-dt * 14)); if (fire) Go(true); else if (g.buttonSouth.isPressed && Game.I.Sim.S.keys.Contains("hands")) { if ((again -= dt) <= 0) { again = 1.1f; Go(true); } } else again = 1.1f; }
    else if (by == By.Pad) Stop();
  }
  void Zoom() {
    var m = Mouse.current; if (m != null && !(UiHook.Blocks != null && UiHook.Blocks(m.position.ReadValue()))) { float w = m.scroll.ReadValue().y; if (Mathf.Abs(w) > .01f) CameraRig.I.UserZoom = Mathf.Clamp(CameraRig.I.UserZoom * Mathf.Exp(-Mathf.Sign(w) * .08f), .45f, 1.6f); }
    var t = Touch.activeTouches; if (t.Count == 2) { float d = (t[0].screenPosition - t[1].screenPosition).magnitude; if (pinch > 0 && d > 10) CameraRig.I.UserZoom = Mathf.Clamp(CameraRig.I.UserZoom * pinch / d, .45f, 1.6f); pinch = d; } else pinch = 0;
  }
}
/// The two questions input asks the UI.
public static class UiHook { public static System.Func<Vector2, bool> Blocks; public static System.Func<bool> WantsKeys; }
}
