using LongWay.Core; using UnityEngine;
namespace LongWay {
/// One camera over the table. It leans back a little, makes room for whatever you have built, and follows the last comet out.
[DefaultExecutionOrder(-50)]
public sealed class CameraRig : MonoBehaviour {
  public static CameraRig I; public Camera Cam; public float Lean = 20, Fov = 28; public float UserZoom = 1; public Vector2 Focus => cur; public float HalfHeight => half;
  public Vector4 Cover;                                               // share of the screen the UI covers: left, top, right, bottom. The drawer sets it and the machine moves aside
  public bool Manual; public Vector3 ManualPos, ManualLook; public float ManualFov = 28;
  float trauma, half = 13; Vector2 cur = new Vector2(0, -2.5f); Vector4 cover; float seed, sway, box0 = -13.5f, box1 = 8, boxw = 10; int scanAt;
  public void Trauma(float t) { trauma = Mathf.Clamp01(trauma + t); }
  void Awake() { I = this; Cam = GetComponent<Camera>(); if (!Cam) Cam = gameObject.AddComponent<Camera>(); Cam.fieldOfView = Fov; Cam.nearClipPlane = 1; Cam.farClipPlane = 900; Cam.backgroundColor = Color.black; Cam.clearFlags = CameraClearFlags.SolidColor; Cam.allowHDR = true; }
  static readonly float[] Least = { 0, 12.5f, 15, 19, 24, 24 }, Most = { 0, 26, 34, 46, 62, 66 };
  void Scan() {                                                       // the box that holds Home, the worlds you own and nearly all of your wires
    var s = Game.I.Sim; float x = 10.5f, y0 = -13.2f, y1 = 8; int act = Mathf.Clamp(s.S.act, 1, 5); float far = 0;
    foreach (var w in s.Worlds) if (w.parent < 0 && w.kind != WorldKind.Home && !w.dark) far = Mathf.Max(far, (float)w.orbit + (float)w.radius);
    foreach (var c in s.S.comets) { if (c.path != null) for (int i = 0; i < c.path.Length; i += 16) { x = Mathf.Max(x, Mathf.Abs(c.path[i])); y0 = Mathf.Min(y0, c.path[i + 1]); y1 = Mathf.Max(y1, c.path[i + 1]); } else if (c.state == CometState.Flying && c.p.Len < Most[act]) { x = Mathf.Max(x, Mathf.Abs((float)c.p.x)); y1 = Mathf.Max(y1, (float)c.p.y); y0 = Mathf.Min(y0, (float)c.p.y); } }
    x = Mathf.Max(x, far) + 1.2f; y1 = Mathf.Max(y1, far) + 1.2f; y0 = Mathf.Min(y0, -far * .96f) - 1; float m = Most[act]; boxw = Mathf.Clamp(x, Least[act], m); box1 = Mathf.Clamp(y1, 8, m); box0 = Mathf.Clamp(y0, -m, -13.2f);
  }
  void LateUpdate() {
    if (Game.I == null || Game.I.Sim == null) return; float dt = Mathf.Min(Game.Dt, .1f);
    if (Manual) { Cam.fieldOfView = ManualFov; transform.position = ManualPos; transform.rotation = Quaternion.LookRotation(ManualLook - ManualPos, Vector3.up); return; }
    if (--scanAt <= 0) { scanAt = 12; Scan(); }
    cover = Vector4.Lerp(cover, Cover, 1 - Mathf.Exp(-dt * 6)); float asp = Cam.aspect, freeW = Mathf.Max(.3f, 1 - cover.x - cover.z), freeH = Mathf.Max(.3f, 1 - cover.y - cover.w - .06f);
    float h = Mathf.Max((box1 - box0) * .5f / freeH, boxw / (asp * freeW)) * 1.04f * UserZoom; Vector2 to = new Vector2(0, (box0 + box1) * .5f);
    ForTitle(asp, ref h, ref to);
    if (Game.I.Phase == Phase.Ending || Game.I.Phase == Phase.Credits) { h = Mathf.Lerp(h, 150, Mathf.SmoothStep(0, 1, end)); end = Mathf.Min(1, end + dt / 70); to = Vector2.Lerp(to, new Vector2(0, 40), end);
      // her comet stays in the picture, a little above the middle, and the machine sinks out below it
      if (CometsView.I && CometsView.I.LastFlying) { Vector2 L = CometsView.I.LastPos; if (L.magnitude < 190) { h = Mathf.Max(Mathf.Min(h, 40 + L.magnitude * .3f), L.magnitude * .62f + 7); to = L * .62f; } } } else end = 0;
    float k = 1 - Mathf.Exp(-dt * (h > half ? 1.6f : .9f)); half = Mathf.Lerp(half, h, k); cur = Vector2.Lerp(cur, to, 1 - Mathf.Exp(-dt * 1.6f));
    Vector2 c = cur + new Vector2((cover.z - cover.x) * half * asp, (cover.y - cover.w) * half);
    float d = half / Mathf.Tan(Fov * .5f * Mathf.Deg2Rad), lean = Lean * Mathf.Deg2Rad; sway += dt; bool calm = Game.Opt.reducedMotion;
    var pos = new Vector3(c.x, c.y - Mathf.Sin(lean) * d, -Mathf.Cos(lean) * d); if (!calm) pos += new Vector3(Mathf.Sin(sway * .11f), Mathf.Sin(sway * .083f + 1), 0) * half * .035f;
    trauma = Mathf.Max(0, trauma - dt * 1.3f); float q = trauma * trauma * Game.Opt.shake * (calm ? .15f : 1); seed += dt * 22;
    Vector3 sh = new Vector3(Mathf.PerlinNoise(seed, 0) - .5f, Mathf.PerlinNoise(0, seed) - .5f, 0) * q * half * .05f; float roll = (Mathf.PerlinNoise(seed, 9) - .5f) * q * 2.2f;
    Cam.fieldOfView = Fov; transform.position = pos + sh; transform.rotation = Quaternion.LookRotation(new Vector3(c.x, c.y, 0) - pos, Vector3.up) * Quaternion.Euler(0, 0, roll);
  }
  float end;
  // the title stands in clear sky, the machine below it
  void ForTitle(float asp, ref float h, ref Vector2 to) { if (Game.I == null || Game.I.Phase != Phase.Title) return; if (asp > 1) { h *= 1.55f; to.y = box0 - .7f + h; } else { h *= 1.12f; to.y += h * .27f; } }
  public void Snap() { scanAt = 0; Scan(); half = Mathf.Max((box1 - box0) * .5f / .94f, boxw / Cam.aspect) * 1.04f; cur = new Vector2(0, (box0 + box1) * .5f); ForTitle(Cam.aspect, ref half, ref cur); }
  public Vector2 ScreenToPlane(Vector2 px) { var r = Cam.ScreenPointToRay(px); float t = Mathf.Abs(r.direction.z) < 1e-5f ? 0 : -r.origin.z / r.direction.z; var p = r.origin + r.direction * t; return new Vector2(p.x, p.y); }
  public Vector2 WorldToScreen(Vector3 w) { var p = Cam.WorldToScreenPoint(w); return new Vector2(p.x, p.y); }
}
}
