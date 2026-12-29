using System; using System.Collections.Generic; using LongWay.Core; using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.UIElements;
namespace LongWay {
/// The front of the workshop: one panel over the live scene. Builds the hud, the drawer, the scenes and the papers, scales them, and moves a brass focus frame for keys and gamepads.
[DefaultExecutionOrder(-80)]
public sealed partial class Ui : MonoBehaviour {
  public static Ui I; public PanelSettings Panel; public UIDocument Doc; public VisualElement Root, Safe, HudLayer, DrawerLayer, PaperLayer, SceneLayer, ToastLayer;
  public Hud Hud; public Drawer Drawer; public WindingUi Winding; public Menus Menus; public Letters Letters; public bool Portrait, Compact, Small; public float W, H, Scale = 1, SafeB, SafeR; public static bool KeysLast;
  public static Func<Vector2Int> FakeSize;                              // the UI lab pretends to be other screens
  readonly List<Scene> scenes = new List<Scene>(); VisualElement cursor; int sw, sh; float textWas; bool motionWas, handsOff; Rect safeWas; readonly List<VisualElement> picked = new List<VisualElement>();

  void Awake() { I = this; Build(); }
  void Start() { if (ThrowInput.I) ThrowInput.I.OnWireTap += WireTap; }
  void OnEnable() { Game.OnEvent += Heard; Game.OnPhase += PhaseIs; Game.OnNewSim += NewSim; UiHook.Blocks = Blocks; UiHook.WantsKeys = WantsKeys; Tester.OnUi += Say; }
  void OnDisable() { Game.OnEvent -= Heard; Game.OnPhase -= PhaseIs; Game.OnNewSim -= NewSim; Tester.OnUi -= Say; }
  public void Build() {
    Panel = ScriptableObject.CreateInstance<PanelSettings>(); Panel.name = "Workshop"; Panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("ui/theme"); Panel.scaleMode = PanelScaleMode.ConstantPixelSize; Panel.sortingOrder = 10; Panel.clearColor = false;
    var g = new GameObject("Panel"); g.transform.SetParent(transform, false); g.SetActive(false); Doc = g.AddComponent<UIDocument>(); Doc.panelSettings = Panel; g.SetActive(true);
    var r = Doc.rootVisualElement; r.style.flexGrow = 1; r.pickingMode = PickingMode.Ignore; Root = E.Div("root fill").Through(); r.Add(Root); Safe = E.Div("fill").Through(); Root.Add(Safe);
    Safe.Add(HudLayer = E.Div("fill").Through()); Safe.Add(PaperLayer = E.Div("fill").Through()); Root.Add(DrawerLayer = E.Div("fill").Through()); Root.Add(SceneLayer = E.Div("fill").Through()); Safe.Add(ToastLayer = E.Div("toasts").Through()); ToastLayer.RemoveFromHierarchy(); Root.Add(ToastLayer);
    r.RegisterCallback<NavigationMoveEvent>(Eat, TrickleDown.TrickleDown); r.RegisterCallback<NavigationSubmitEvent>(Eat, TrickleDown.TrickleDown); r.RegisterCallback<NavigationCancelEvent>(Eat, TrickleDown.TrickleDown);
    r.RegisterCallback<PointerDownEvent>(e => { KeysLast = false; Cursor(null); }, TrickleDown.TrickleDown);
    Size(true); Hud = new Hud(this); Letters = new Letters(this); Drawer = new Drawer(this); Winding = new WindingUi(this); Menus = new Menus(this); Size(true); if (Game.I != null) PhaseIs(Game.I.Phase);
  }
  static void Eat(EventBase e) { if (e.target is TextElement t && t.focusable) return; e.StopPropagation(); }

  // --- sizes: one point is about one css pixel on a phone, and a little more on big screens
  void Size(bool force = false) {
    int w = Screen.width, h = Screen.height; if (FakeSize != null) { var f = FakeSize(); w = f.x; h = f.y; } if (w < 8 || h < 8) return; var sa = FakeSize != null ? new Rect(0, 0, w, h) : Screen.safeArea; float ts = Game.Opt.textSize;
    if (!force && w == sw && h == sh && sa == safeWas && ts == textWas && motionWas == Game.Opt.reducedMotion) return; bool turned = (w > h) != (sw > sh); sw = w; sh = h; safeWas = sa; textWas = ts; motionWas = Game.Opt.reducedMotion;
    float dpi = Screen.dpi, dens = FakeSize != null ? 1 : dpi > 40 ? dpi / (Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer ? 160f : 96f) : 1; dens = Mathf.Clamp(dens, .75f, 5); int shorter = Mathf.Min(w, h); if (!Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer) dens = Mathf.Min(dens, Mathf.Max(1, shorter / 900f)); /* some screens report a wild density: a desktop never gets the phone layout for it */ float css = shorter / dens;
    float pts = css <= 500 ? Mathf.Clamp(css, 340, 430) : css >= 1000 ? 800 : Mathf.Lerp(430, 800, (css - 500) / 500f); if (css <= 430 && css >= 340) pts = css; Scale = shorter / pts; Panel.scale = Scale; W = w / Scale; H = h / Scale; Portrait = h > w * 1.02f; Small = Mathf.Min(W, H) < 520;
    Safe.style.left = sa.xMin / Scale; Safe.style.right = (w - sa.xMax) / Scale; Safe.style.bottom = sa.yMin / Scale; Safe.style.top = (h - sa.yMax) / Scale;
    foreach (var (n, v) in new[] { ("t85", .85f), ("t115", 1.15f), ("t130", 1.3f), ("t150", 1.5f) }) Root.EnableInClassList(n, Mathf.Abs(ts - v) < .07f);
    Root.EnableInClassList("portrait", Portrait); Root.EnableInClassList("landscape", !Portrait); Root.EnableInClassList("small", Small); Root.EnableInClassList("calm", Game.Opt.reducedMotion); SafeB = sa.yMin / Scale; SafeR = (w - sa.xMax) / Scale; Drawer?.Fit(); Hud?.Fit(); Menus?.Fit(); foreach (var s in scenes) s.OnFit?.Invoke();
  }
  public Vector2 ToPanel(Vector2 px) => new Vector2(px.x / Scale, (sh - px.y) / Scale);
  public Rect ToScreen(VisualElement v) { var b = v.worldBound; return new Rect(b.x * Scale, sh - (b.y + b.height) * Scale, b.width * Scale, b.height * Scale); }

  // --- what input asks
  public bool Blocks(Vector2 px) {
    if (Game.Opt.hideUi && !AnyScene) return true; if (AnyScene) return true; var p = Root.panel; if (p == null) return false; var v = p.Pick(ToPanel(px)); return v != null && v != Root && v != Doc.rootVisualElement;
  }
  int scoped = -9; bool WantsKeys() { bool on = AnyScene || Drawer.Open || Hud.Focused || Hud.CardKeys; if (on) scoped = Time.frameCount; return on || Time.frameCount - scoped < 3; }   // the key that closed something must not also throw
  public bool AnyScene => scenes.Count > 0;

  // --- scenes: things that take over the table for a while
  public Scene Push(Scene s) { if (scenes.Contains(s)) return s; scenes.Add(s); SceneLayer.Add(s.Root); s.Root.RemoveFromClassList("on"); s.Root.schedule.Execute(() => s.Root.AddToClassList("on")).StartingIn(20); s.OnFit?.Invoke(); if (s.Pause && Game.I != null) Game.I.Paused = true; Cursor(null); if (KeysLast) Root.schedule.Execute(() => Move(Vector2.zero)).StartingIn(60); return s; }
  public void Pop(Scene s) { if (!scenes.Remove(s)) return; s.Root.RemoveFromClassList("on"); s.Root.schedule.Execute(() => { if (!scenes.Contains(s)) s.Root.RemoveFromHierarchy(); }).StartingIn(360); if (Game.I != null) { bool p = false; foreach (var x in scenes) p |= x.Pause; Game.I.Paused = p; } Cursor(null); s.OnGone?.Invoke(); }
  public Scene Top => scenes.Count > 0 ? scenes[scenes.Count - 1] : null;

  // --- the focus frame
  VisualElement Scope => AnyScene ? Top.Root : Drawer.Open ? Drawer.Panel : Hud.CardKeys ? Hud.Card : HudLayer;
  public void Cursor(VisualElement v) { if (cursor == v) return; cursor?.RemoveFromClassList("focus"); cursor = v; if (v == null) return; v.AddToClassList("focus"); for (var p = v.parent; p != null; p = p.parent) if (p is ScrollView sv) { sv.ScrollTo(v); break; } (v as Btn)?.OnFocus?.Invoke(); }
  public bool HasCursor => cursor != null && cursor.panel != null;
  static bool Shown(VisualElement v) { for (; v != null; v = v.parent) if (v.resolvedStyle.display == DisplayStyle.None || !v.enabledSelf || v.resolvedStyle.visibility == Visibility.Hidden) return false; return true; }
  public void Move(Vector2 d) {
    var sc = Scope; picked.Clear(); sc.Query<VisualElement>().ForEach(v => { if ((v is Btn b && b.Click != null || v is Lever || v is TextField) && Shown(v) && v.worldBound.width > 4) picked.Add(v); }); if (picked.Count == 0) { Cursor(null); return; }
    if (cursor is Lever lv && Mathf.Abs(d.x) > .5f) { lv.Nudge(Mathf.Sign(d.x)); return; }
    if (cursor == null || !picked.Contains(cursor) || d == Vector2.zero) { VisualElement first = null; float bs = 1e9f; foreach (var v in picked) { float s = v.worldBound.y * 1.5f + v.worldBound.x - (v.ClassListContains("first") ? 1e6f : 0); if (s < bs) { bs = s; first = v; } } Cursor(first); return; }
    Vector2 c = cursor.worldBound.center; VisualElement best = null; float b0 = 1e9f; foreach (var v in picked) { if (v == cursor) continue; Rect r = v.worldBound; Vector2 to = new Vector2(Mathf.Clamp(c.x, r.xMin, r.xMax), Mathf.Clamp(c.y, r.yMin, r.yMax)) - c; to = Vector2.Lerp(to, r.center - c, .5f); float a = Vector2.Dot(to, d), s = Mathf.Abs(to.x * d.y - to.y * d.x); if (a < 2) continue; float q = a + s * 2.4f; if (q < b0) { b0 = q; best = v; } }
    if (best != null) { Cursor(best); Sound("tick"); } else (Scope == Drawer.Panel ? Drawer : null)?.Edge(d);
  }
  float rep; Vector2 heldDir; float holdKey; bool padHold;
  void Nav(float dt) {
    var k = Keyboard.current; var g = Gamepad.current; var held = Root.panel?.focusController?.focusedElement as VisualElement; bool typing = held is TextElement || held is TextField; if (typing && k != null && k.tabKey.wasPressedThisFrame) { held.Blur(); KeysLast = true; Move(new Vector2(0, -1)); return; } Vector2 d = Vector2.zero; bool ok = false, okHeld = false, back = false;
    if (g != null) { if (g.startButton.wasPressedThisFrame) { KeysLast = true; if (AnyScene) Back(); else Menus.OpenBook("settings"); return; } if (g.buttonEast.wasPressedThisFrame) back = true; if (g.buttonNorth.wasPressedThisFrame && !AnyScene) { KeysLast = true; Drawer.Toggle(); return; } if (g.buttonWest.wasPressedThisFrame && !AnyScene) Hud.BuyWire(); if (g.selectButton.wasPressedThisFrame && !AnyScene) { KeysLast = true; if (Game.I.Sim.CanWind) Winding.Begin(); else Menus.OpenBook("shelf"); return; } if (!Drawer.Open && !AnyScene) { if (g.leftShoulder.wasPressedThisFrame) { KeysLast = true; Hud.NextWire(-1); return; } if (g.rightShoulder.wasPressedThisFrame) { KeysLast = true; Hud.NextWire(1); return; } } if (Drawer.Open && !AnyScene) { if (g.leftShoulder.wasPressedThisFrame) Drawer.Tray(Drawer.Shown - 1); if (g.rightShoulder.wasPressedThisFrame) Drawer.Tray(Drawer.Shown + 1); } }
    if (k != null) {
      if (k.escapeKey.wasPressedThisFrame) { if (AnyScene || Drawer.Open || Hud.CardKeys) back = true; else if (!(ThrowInput.I && ThrowInput.I.ByPointer)) { KeysLast = true; Menus.OpenBook("settings"); return; } }
      if (!typing && !AnyScene) { if (k.tabKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame) { KeysLast = true; Drawer.Toggle(); return; } if (k.fKey.wasPressedThisFrame) Hud.BuyWire(); if (k.cKey.wasPressedThisFrame && !Drawer.Open) { KeysLast = true; Hud.NextWire(k.shiftKey.isPressed ? -1 : 1); return; } if (k.nKey.wasPressedThisFrame) { KeysLast = true; Menus.OpenBook("letters"); return; } if (CameraRig.I) { float z = (k.minusKey.isPressed || k.numpadMinusKey.isPressed ? 1 : 0) - (k.equalsKey.isPressed || k.numpadPlusKey.isPressed ? 1 : 0); if (z != 0) CameraRig.I.UserZoom = Mathf.Clamp(CameraRig.I.UserZoom * Mathf.Exp(z * dt), .45f, 1.6f); } if (k.rKey.wasPressedThisFrame && Game.I.Sim.CanWind) { KeysLast = true; Winding.Begin(); return; } if (k.pKey.wasPressedThisFrame) { Menus.OpenBook("settings"); return; } if (Drawer.Open) for (int i = 0; i < 5; i++) if (k[Key.Digit1 + i].wasPressedThisFrame) Drawer.Tray(i + 1); }
    }
    if (back) { Back(); return; } bool scoped = AnyScene || Drawer.Open || Hud.CardKeys; if (g != null && !scoped) { d = g.dpad.ReadValue(); ok = Hud.Focused && g.buttonSouth.wasPressedThisFrame; if (g.leftStick.ReadValue().magnitude > .3f) { if (Hud.Focused) Cursor(null); } }
    if (scoped) {
      if (k != null && !typing) { d.x += (k.rightArrowKey.isPressed || k.dKey.isPressed ? 1 : 0) - (k.leftArrowKey.isPressed || k.aKey.isPressed ? 1 : 0); d.y += (k.upArrowKey.isPressed || k.wKey.isPressed ? 1 : 0) - (k.downArrowKey.isPressed || k.sKey.isPressed ? 1 : 0); ok |= k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame; okHeld |= k.enterKey.isPressed || k.spaceKey.isPressed; }
      if (g != null) { Vector2 s = g.dpad.ReadValue() + g.leftStick.ReadValue(); if (s.magnitude > .5f) d = s; ok |= g.buttonSouth.wasPressedThisFrame; okHeld |= g.buttonSouth.isPressed; float sy = g.rightStick.ReadValue().y; if (Mathf.Abs(sy) > .25f && cursor != null) for (var p = cursor.parent; p != null; p = p.parent) if (p is ScrollView sv) { sv.scrollOffset += new Vector2(0, -sy * dt * 700); break; } }
    }
    if (d.magnitude > .5f) { d = Mathf.Abs(d.x) > Mathf.Abs(d.y) ? new Vector2(Mathf.Sign(d.x), 0) : new Vector2(0, -Mathf.Sign(d.y)); KeysLast = true; if (d != heldDir) { heldDir = d; rep = .38f; Move(d); } else if ((rep -= dt) < 0) { rep = cursor is Lever ? .05f : .13f; Move(d); } } else heldDir = Vector2.zero;
    if (ok) { KeysLast = true; if (cursor == null || cursor.panel == null) { if (AnyScene && Top.OnTap != null) Top.OnTap(); else Move(Vector2.zero); } else if (cursor is Btn b) { if (b.HoldFor > 0) { b.Press(); padHold = true; } else b.Fire(); } else if (cursor is TextField t) t.Focus(); }
    if (padHold && !okHeld) { padHold = false; (cursor as Btn)?.Release(true); } if (AnyScene) Top.Held = okHeld || pointerHeld;
  }
  bool pointerHeld, over;
  public void Back() { Sound("page"); if (AnyScene) { if (Top.OnBack != null) Top.OnBack(); else Pop(Top); } else if (Drawer.Open) Drawer.Toggle(false); else { Hud.WireTap(-1); Cursor(null); } }

  // --- every frame
  void Update() {
    if (Game.I == null || Game.I.Sim == null) return; float dt = Mathf.Min(Game.Dt, .1f); Size(); if (over != AnyScene) ToastLayer.EnableInClassList("over", over = AnyScene); if (AnyScene || Drawer.Open || Hud.CardKeys) scoped = Time.frameCount; pointerHeld = Pointer.current != null && Pointer.current.press.isPressed;
    bool off = Game.Opt.hideUi && !AnyScene; if (off != handsOff) { handsOff = off; HudLayer.style.visibility = PaperLayer.style.visibility = DrawerLayer.style.visibility = ToastLayer.style.visibility = off ? Visibility.Hidden : Visibility.Visible; }
    if (off) { bool any = Pointer.current != null && Pointer.current.press.wasPressedThisFrame || Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame || Gamepad.current != null && (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.buttonEast.wasPressedThisFrame); if (any && !Tester.On) { Game.Opt.hideUi = false; } return; }
    Nav(dt); Hud.Tick(dt); Drawer.Tick(dt); Letters.Tick(dt); Menus.Tick(dt); Chime.Tick(); for (int i = 0; i < scenes.Count; i++) scenes[i].OnTick?.Invoke(dt);
  }
  void Heard(Ev e) { Hud.Heard(e); Drawer.Heard(e); Letters.Heard(e); Menus.Heard(e); }
  void PhaseIs(Phase p) { Hud.PhaseIs(p); Menus.PhaseIs(p); if (p != Phase.Play) Drawer.Toggle(false); }
  void NewSim() { if (Winding.On) Winding.Close(); Drawer.Reset(); Letters.Clear(); Hud.Reset(); Menus.NewSim(); }
  void WireTap(int id) => Hud.WireTap(id);
  /// From the test script: ui drawer 2 | ui book settings | ui wind | ui letter act2 | ui close | ui away | ui credits
  void Say(string s) {
    var w = s.Split(' '); string a = w.Length > 1 ? w[1] : ""; switch (w[0]) { case "drawer": Drawer.Toggle(true); if (a != "") Drawer.Tray(int.Parse(a)); if (w.Length > 2) Drawer.Select(w[2]); break; case "book": Menus.OpenBook(a == "" ? "settings" : a); break; case "wind": Winding.Begin(true); if (a != "") Winding.Jump(a); break; case "letter": Letters.Show(a); break; case "away": Menus.ShowAway(new AwayReport { seconds = 28000, credited = 28000, glint = 48200, homes = 3120, choices = new[] { "Everything in the jar", "Half the jar, and ten minutes of double homecomings", "Half the jar, and a visitor who waited" }, line = "3,120 homecomings. Nobody saw them, but they counted." }); break; case "toast": Toast(s.Substring(5)); break; case "close": while (AnyScene) Pop(Top); Drawer.Toggle(false); break;
      case "key": Fake(a, w.Length > 2 ? float.Parse(w[2], System.Globalization.CultureInfo.InvariantCulture) : .08f, false); break; case "pad": Fake(a, w.Length > 2 ? float.Parse(w[2], System.Globalization.CultureInfo.InvariantCulture) : .08f, true); break; case "scroll": SceneLayer.Query<ScrollView>().ForEach(v => v.scrollOffset += new Vector2(0, float.Parse(a))); break; case "where": Debug.Log("TEST focus " + (cursor == null ? "nothing" : (cursor.Q<Label>()?.text ?? cursor.GetClasses().ToString())) + " scene " + (AnyScene ? leafName : Drawer.Open ? "drawer" : "table")); break; }
  }

  string leafName => Menus.Leaf;
  /// Presses a key or a pad button as a hand would, so the script can play without a pointer.
  void Fake(string name, float sec, bool pad) {
    InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
    if (pad) { var g = Gamepad.current ?? InputSystem.AddDevice<Gamepad>(); InputSystem.QueueStateEvent(g, new UnityEngine.InputSystem.LowLevel.GamepadState((UnityEngine.InputSystem.LowLevel.GamepadButton)Enum.Parse(typeof(UnityEngine.InputSystem.LowLevel.GamepadButton), name, true))); Root.schedule.Execute(() => InputSystem.QueueStateEvent(g, new UnityEngine.InputSystem.LowLevel.GamepadState())).StartingIn((long)(sec * 1000)); }
    else { var k = Keyboard.current ?? InputSystem.AddDevice<Keyboard>(); InputSystem.QueueStateEvent(k, new UnityEngine.InputSystem.LowLevel.KeyboardState((Key)Enum.Parse(typeof(Key), name, true))); Root.schedule.Execute(() => InputSystem.QueueStateEvent(k, new UnityEngine.InputSystem.LowLevel.KeyboardState())).StartingIn((long)(sec * 1000)); }
  }

  // --- small voices
  readonly Queue<Label> toasts = new Queue<Label>();
  public void Toast(string s) {
    if (string.IsNullOrEmpty(s)) return; while (ToastLayer.childCount > 2) ToastLayer.RemoveAt(0); var t = E.Div("toast strip").Through(); t.Add(E.Text(s, "s3 bold cream lit centre")); ToastLayer.Add(t); t.schedule.Execute(() => t.AddToClassList("on")).StartingIn(20); float sec = 2.2f + s.Length * .045f; t.schedule.Execute(() => t.RemoveFromClassList("on")).StartingIn((long)(sec * 1000)); t.schedule.Execute(() => t.RemoveFromHierarchy()).StartingIn((long)(sec * 1000) + 300);
  }
  public static void Sound(string n) { if (Conductor.I) Conductor.I.Ui(n); }
}

public sealed class Scene { public VisualElement Root; public bool Pause, Held; public Action OnBack, OnTap, OnGone, OnFit; public Action<float> OnTick; public Scene(string cls = "") { Root = E.Div("scene fill mid " + cls); } }

/// Short names for making things.
public static class E {
  public static T Cls<T>(this T v, string c) where T : VisualElement { foreach (var s in c.Split(' ')) if (s != "") v.AddToClassList(s); return v; }
  public static VisualElement Div(string c = "", params VisualElement[] kids) { var v = new VisualElement().Cls(c); foreach (var k in kids) if (k != null) v.Add(k); return v; }
  public static Label Text(string s, string c = "s3") { var l = new Label(s) { enableRichText = false }.Cls(c); l.pickingMode = PickingMode.Ignore; return l; }
  public static T Through<T>(this T v) where T : VisualElement { v.pickingMode = PickingMode.Ignore; return v; }
  public static VisualElement Icon(string n, string c = "") { var v = Div("icon " + c).Through(); var t = Skin(n); if (t) v.style.backgroundImage = new StyleBackground(t); return v; }
  static readonly Dictionary<string, Texture2D> skin = new Dictionary<string, Texture2D>();
  public static Texture2D Skin(string n) { if (!skin.TryGetValue(n, out var t)) skin[n] = t = Resources.Load<Texture2D>("ui/skin/" + n); return t; }
  public static void Pic(VisualElement v, string art, string fallback) { var t = Art.Tex(art); if (!t) t = Skin("f_" + art.Substring(art.IndexOf('_') + 1)); v.style.backgroundImage = new StyleBackground(t ? t : Skin(fallback)); }
  public static Btn Button(string text, Action a, string c = "") { var b = new Btn(a).Cls(c); if (text != null) b.Add(b.Word = Text(text, "")); return b; }
  public static Btn Round(string icon, Action a, string c = "") { var b = new Btn(a).Cls("round " + c); b.Add(Icon(icon, c.Contains("cream") ? "dk" : "")); return b; }
  public static void Show(this VisualElement v, bool on) { var d = on ? DisplayStyle.Flex : DisplayStyle.None; if (v.style.display != d) v.style.display = d; }
  public static ScrollView Scroll(string c = "", bool sideways = false) { var s = new ScrollView(sideways ? ScrollViewMode.Horizontal : ScrollViewMode.Vertical).Cls(c); s.horizontalScrollerVisibility = s.verticalScrollerVisibility = ScrollerVisibility.Hidden; s.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped; s.mouseWheelScrollSize = 60; if (sideways) s.RegisterCallback<WheelEvent>(e => { s.scrollOffset += new Vector2((e.delta.y + e.delta.x) * 60, 0); e.StopPropagation(); }, TrickleDown.TrickleDown); return s; }
}

/// A button you can press with anything. With HoldFor it wants to be held, and shows how long.
public sealed class Btn : VisualElement {
  public Action Click, OnFocus; public float HoldFor; public Action<float> OnHold; public Label Word; float held = -1; Vector2 at; bool down; IVisualElementScheduledItem tick; public bool Quiet; float last;
  public Btn(Action a) { Click = a; AddToClassList("btn"); RegisterCallback<PointerDownEvent>(e => { if (e.button > 0) return; at = e.position; Press(); }); RegisterCallback<PointerUpEvent>(e => { if (!down) return; bool near = ((Vector2)e.position - at).magnitude < 22; Release(true); if (HoldFor <= 0 && near) Fire(); }); RegisterCallback<PointerMoveEvent>(e => { if (down && HoldFor <= 0 && ((Vector2)e.position - at).magnitude > 22) Release(false); }); RegisterCallback<PointerLeaveEvent>(e => Release(true)); RegisterCallback<PointerCancelEvent>(e => Release(false)); RegisterCallback<PointerCaptureOutEvent>(e => Release(false)); }
  public void Press() { down = true; AddToClassList("down"); if (HoldFor > 0 && held < 0) { held = 0; last = Time.realtimeSinceStartup; tick = tick ?? schedule.Execute(Grow).Every(16); tick.Resume(); } }
  public void Release(bool ok) { down = false; RemoveFromClassList("down"); if (HoldFor > 0 && held >= 0) { held = -1; } }
  float shown; void Grow() { float n = Time.realtimeSinceStartup, dt = Mathf.Min(.05f, n - last); last = n; if (held >= 0) { held += dt; shown = Mathf.Min(1, held / HoldFor); OnHold?.Invoke(shown); if (held >= HoldFor) { held = -1; down = false; RemoveFromClassList("down"); shown = 0; Fire(); OnHold?.Invoke(0); tick.Pause(); } } else { shown = Mathf.Max(0, shown - dt * 2.5f); OnHold?.Invoke(shown); if (shown <= 0) tick.Pause(); } }
  public void Fire() { if (!enabledInHierarchy || Click == null) return; if (!Quiet) Ui.Sound("press"); Click(); }
}

/// A brass track with an enamel knob, 0 to 1.
public sealed class Lever : VisualElement {
  public float Value; public Action<float> Changed; public float Step = .05f; readonly VisualElement done, knob, track; bool drag;
  public Lever(float v, Action<float> f, float step = .05f) { Changed = f; Step = step; this.Cls("lever"); Add(track = E.Div("track").Through()); track.Add(done = E.Div("done").Through()); track.Add(knob = E.Div("knob").Through()); knob.style.top = -12; Set(v, false);
    RegisterCallback<PointerDownEvent>(e => { drag = true; this.CapturePointer(e.pointerId); To(e.localPosition.x); e.StopPropagation(); }); RegisterCallback<PointerMoveEvent>(e => { if (drag) To(e.localPosition.x); }); RegisterCallback<PointerUpEvent>(e => { drag = false; this.ReleasePointer(e.pointerId); Ui.Sound("press"); }); RegisterCallback<PointerCaptureOutEvent>(e => drag = false); }
  void To(float x) => Set(Mathf.Round(Mathf.Clamp01((x - 14) / Mathf.Max(1, layout.width - 28)) / Step) * Step, true);
  public void Nudge(float d) => Set(Value + d * Step, true);
  public void Set(float v, bool say) { v = Mathf.Clamp01(v); if (say && Mathf.Abs(v - Value) < 1e-4f) return; Value = v; done.style.width = knob.style.left = new Length(v * 100, LengthUnit.Percent); if (say) Changed?.Invoke(v); }
}

/// Plays a note or a whole cylinder with the instruments in Resources/audio, for the cabinet, the shelf and the enamel plates.
public static class Chime {
  static AudioSource[] src; static int next; static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>(); static Cylinder playing; static double start; static int pin; static float speed; public static bool Playing => playing != null; public static Cylinder Now => playing; public static float Teeth => playing == null ? 0 : (float)((AudioSettings.dspTime - start) * speed / K.Tooth);
  static AudioClip Near(string voice, int midi, out float pitch) { for (int d = 0; d < 7; d++) for (int s = -1; s <= 1; s += 2) { int m = midi + d * s; string n = "ins_" + voice + "_" + m; if (!clips.TryGetValue(n, out var c)) clips[n] = c = Resources.Load<AudioClip>("audio/" + n); if (c) { pitch = Mathf.Pow(2, (midi - m) / 12f); return c; } } pitch = 1; return null; }
  public static void Note(int midi, float vol = .6f, double wait = 0, string voice = "musicbox") {
    if (!Application.isPlaying || Ui.I == null) return; if (src == null || src[0] == null) { src = new AudioSource[20]; var g = new GameObject("Chime"); g.transform.SetParent(Ui.I.transform); for (int i = 0; i < src.Length; i++) { src[i] = g.AddComponent<AudioSource>(); src[i].playOnAwake = false; } }
    var c = Near(voice, midi, out float p) ?? Near("celesta", midi, out p); if (c == null) return; var a = src[next++ % src.Length]; a.Stop(); a.clip = c; a.pitch = p; a.volume = vol * Game.Opt.sfx; if (wait > 0) a.PlayScheduled(AudioSettings.dspTime + wait); else a.Play();
  }
  public static void Scale(Mode m) { if (m == null || m.scale == null) return; double t = 0; int n = m.scale.Length; for (int i = 0; i <= n; i++, t += .13) Note(m.root + (i < n ? m.scale[i] : 12) + 12, .5f, t + .01); for (int i = 0; i < 3; i++) Note(m.root + (i == 2 ? 12 : m.scale[(i * 2) % n]), .4f, t + .08 + i * .015); }
  public static void Play(Cylinder c, float sp = 1) { playing = c; pin = 0; speed = sp; start = AudioSettings.dspTime + .1; }
  public static void Stop() { playing = null; if (src != null) foreach (var s in src) if (s) s.Stop(); }
  public static void Tick() { if (playing == null) return; double now = AudioSettings.dspTime; while (pin < playing.pins.Count) { var p = playing.pins[pin]; double at = start + p.t * K.Tooth / speed; if (at > now + .12) break; Note(p.midi, .25f + p.vel * .4f, Math.Max(.001, at - now)); pin++; } if (now > start + K.Loop * K.Tooth / speed + .5) playing = null; }
}
}
