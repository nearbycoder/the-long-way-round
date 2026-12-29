using System; using LongWay.Core; using UnityEngine; using UnityEngine.UIElements;
namespace LongWay {
/// What is always on the bench: a brass counter with turning drums, the hooks your wires hang on, the winding key, the pull of the drawer. Makes no garbage while nothing changes.
public sealed class Hud {
  readonly Ui ui; readonly VisualElement root, hooks, glow, grip, wireFill, winder, keyPic, keyArc, wires, counter, corner, pull; readonly Label perSec, wireCount, wirePrice, act, keyWord, hint, wireWord; readonly Btn wireBtn, pullBtn, keyBtn, book; readonly VisualElement hintBox, banner; readonly Label bannerTop, bannerName;
  readonly Drums drums = new Drums(); readonly VisualElement card, pickLine; float[] pickPath; public VisualElement Card => card; public float Under => float.IsNaN(counter.layout.yMax) ? 0 : counter.layout.yMax; public bool CardKeys => cardId >= 0 && byKeys; bool byKeys; readonly Label cardA, cardB; int cardId = -1, lastGoal = -1, lastFound = -1; Part lastNext; double lastPs = -1, lastCost = -1; int lastWires = -1, lastUsed = -1, lastAct = -1, lastPct = -1; float slow, turn, spin, bump, glowNow; bool ready, afford, told; public static readonly string[] Acts = { "", "One Planet", "The Inner Worlds", "The Giants", "Two Suns", "The Dark" }, Roman = { "", "I", "II", "III", "IV", "V" };
  static readonly string[] Degree = { "C", "C sharp", "D", "E flat", "E", "F", "F sharp", "G", "A flat", "A", "B flat", "B" };
  public bool Focused => ui.HasCursor && !ui.AnyScene && !ui.Drawer.Open;
  public Hud(Ui u) {
    ui = u; root = E.Div("fill").Through(); u.HudLayer.Add(root); u.Root.Insert(0, pickLine = E.Div("fill").Through()); pickLine.generateVisualContent += DrawPick;
    root.Add(counter = E.Div("counter").Through()); var st = E.Div("strip").Through(); counter.Add(st); var win = E.Div("window row").Through(); st.Add(win); win.Add(E.Icon("i_glint")); win.Q(className: "icon").style.marginRight = 5; win.Add(drums.Root);
    counter.Insert(0, E.Div("shade").Through()); counter.Add(perSec = E.Text("", "bold lit persec")); counter.Add(act = E.Text("", "ital lit persec brass"));
    root.Add(wires = E.Div("wires").Through()); wires.Add(E.Div("shade low").Through()); wires.Add(hooks = E.Div("hooks").Through()); for (int i = 0; i < 12; i++) hooks.Add(E.Div("hook").Through()); wires.Add(wireCount = E.Text("", "bold lit wirecount"));
    wires.Add(wireBtn = E.Button(null, () => BuyWire(), "wirebtn")); wireBtn.Add(wireFill = E.Div("fillbar").Through()); wireBtn.Add(wireWord = E.Text("Another wire", "s3")); var pr = E.Div("row").Through(); pr.style.marginLeft = 9; pr.Add(E.Icon("i_glint", "small dk")); pr.Add(wirePrice = E.Text("", "s3 num")); wirePrice.style.marginLeft = 3; wireBtn.Add(pr); wireBtn.Quiet = true;
    root.Add(corner = E.Div("corner").Through()); corner.Add(book = E.Round("i_book", () => ui.Menus.OpenBook("letters"))); corner.Add(E.Round("i_cog", () => ui.Menus.OpenBook("settings")));
    keyBtn = new Btn(KeyPressed).Cls("bare winder"); winder = keyBtn; root.Add(keyBtn); var face = E.Div("fill").Through(); face.style.backgroundImage = new StyleBackground(E.Skin("round_black")); winder.Add(face); winder.Add(keyArc = E.Div("fill").Through()); keyArc.generateVisualContent += DrawArc; winder.Add(keyPic = E.Div("key").Through()); winder.Add(keyWord = E.Text("", "s2 bold lit cream word"));
    pullBtn = new Btn(() => ui.Drawer.Toggle()).Cls("pull"); pull = pullBtn; pullBtn.Quiet = true; pullBtn.Add(glow = E.Div("glowing").Through()); pullBtn.Add(grip = E.Div("grip").Through()); root.Add(pullBtn);
    root.Add(hintBox = E.Div("hint").Through()); hintBox.Add(hint = E.Text("", "ital"));
    root.Add(card = E.Div("wirecard paper")); card.Add(cardA = E.Text("", "s4 hand ink")); card.Add(cardB = E.Text("", "s2 ink")); var r = E.Div("row"); r.style.marginTop = 6; r.Add(E.Button("Let it go", () => { if (cardId >= 0) { Game.I.Sim.LetGo(cardId); Ui.Sound("letgo"); } WireTap(-1); }, "green")); r.Add(E.Button("Keep", () => WireTap(-1), "last first")); card.Add(r); card.Show(false);
    root.Add(banner = E.Div("title").Through()); banner.style.top = Length.Percent(24); banner.Add(bannerTop = E.Text("", "s4 ital cream lit")); banner.Add(bannerName = E.Text("", "fell name")); banner.Add(E.Div("rule")); banner.AddToClassList("gone"); Reset();
  }
  public void Fit() { if (wires == null) return; bool p = ui.Portrait; wires.style.bottom = p ? 72 : 12; winder.style.bottom = p ? 72 : 16; card.style.bottom = p ? 190 : 130; winder.style.right = p ? 10 : 14; }
  public void Reset() { lastPs = lastCost = -1; lastWires = lastUsed = lastAct = lastPct = lastGoal = -1; slow = 0; told = false; cardId = -1; card.Show(false); drums.Snap = true; didWire = didPart = false; hintAt = 0; }
  public void PhaseIs(Phase p) { bool on = p == Phase.Play; counter.Show(on); wires.Show(on); winder.Show(on); pull.Show(on); corner.Show(on || p == Phase.Title); card.Show(false); hintBox.Show(p == Phase.Play); if (on) { drums.Snap = true; slow = 0; } }

  void DrawArc(MeshGenerationContext c) {
    var r = keyArc.contentRect; if (r.width < 8) return; var p = c.painter2D; float R = r.width * .5f - 9; var m = r.center; float f = (float)(Game.I?.Sim?.KeyFill ?? 0); p.lineCap = LineCap.Butt; p.lineWidth = 5; p.strokeColor = new Color(.05f, .03f, .02f, .9f); p.BeginPath(); p.Arc(m, R, 0, 360); p.Stroke();
    p.lineWidth = 1.5f; p.strokeColor = new Color(.72f, .55f, .26f, .8f); for (int i = 0; i < 24; i++) { float a = i * 15 * Mathf.Deg2Rad; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); p.BeginPath(); p.MoveTo(m + d * (R - 5.5f)); p.LineTo(m + d * (R - 2.5f)); p.Stroke(); }
    if (f > .004f) { p.lineWidth = 5; p.strokeColor = ready ? new Color(1, .93f, .66f) : new Color(.92f, .7f, .32f); p.BeginPath(); p.Arc(m, R, -90, -90 + 360 * Mathf.Min(.9999f, f)); p.Stroke(); }
  }
  void KeyPressed() { var s = Game.I.Sim; if (s.CanWind) ui.Winding.Begin(); else ui.Toast(s.S.act >= 5 && !s.S.finished ? "The key is done. Listen." : "The key fills as comets come home."); }
  public void BuyWire() { var s = Game.I.Sim; if (Game.I.Phase != Phase.Play) return; if (s.BuyWire()) { didWire = true; bump = 1; slow = 0; } else { Ui.Sound("no"); wireBtn.style.translate = new Translate(5, 0); wireBtn.schedule.Execute(() => wireBtn.style.translate = StyleKeyword.Null).StartingIn(70); } }
  /// Keys and pads step through the wires; the chosen one is drawn over the table.
  public void NextWire(int d) { var l = Game.I.Sim.S.comets; if (Game.I.Phase != Phase.Play || l.Count == 0) { Ui.Sound("no"); return; } int at = l.FindIndex(x => x.id == cardId); for (int i = 1; i <= l.Count; i++) { int j = ((at < 0 && d < 0 ? 0 : at) + d * i + l.Count * 4) % l.Count; if (l[j].state == CometState.Wired && l[j].id != cardId) { WireTap(l[j].id); byKeys = true; ui.Cursor(card.Q(className: "last")); return; } } }
  void DrawPick(MeshGenerationContext m) {
    if (cardId < 0 || pickPath == null || !CameraRig.I) return; var p = m.painter2D; for (int pass = 0; pass < 2; pass++) { p.lineJoin = LineJoin.Round; p.lineWidth = pass == 0 ? 9 : 3; p.strokeColor = pass == 0 ? new Color(1, .8f, .4f, .28f) : new Color(1, .95f, .75f, .95f); p.BeginPath(); for (int i = 0; i + 1 < pickPath.Length; i += 4) { var q = ui.ToPanel(CameraRig.I.WorldToScreen(new Vector2(pickPath[i], pickPath[i + 1]))); if (i == 0) p.MoveTo(q); else p.LineTo(q); } p.ClosePath(); p.Stroke(); }
  }
  public void WireTap(int id) {
    byKeys = false; if (id == cardId) id = -1; cardId = id; Comet c = null; if (id >= 0) foreach (var x in Game.I.Sim.S.comets) if (x.id == id && x.state == CometState.Wired) c = x; card.Show(c != null); hooks.Show(c == null || !ui.Small); pickPath = c?.path; pickLine.MarkDirtyRepaint(); if (c == null) { cardId = -1; ui.Cursor(null); return; } Ui.Sound("tick");
    cardA.text = c.teeth + " teeth" + (c.size > 0 ? ", heavy" : ""); string n = Game.Opt.notation ? " Its note is " + Degree[((c.note % 12) + 12) % 12] + "." : ""; var w = c.tuneWorld >= 0 && c.tuneWorld < Game.I.Sim.Worlds.Count ? " In tune with " + Game.I.Sim.Worlds[c.tuneWorld].name + ", " + c.tuneP + " to " + c.tuneQ + "." : "";
    cardB.text = "Pays " + Fmt.Num(c.lastPay) + " every " + (c.teeth * K.Tooth).ToString("0.#") + " seconds. Home " + Fmt.Num(c.homes) + (c.homes == 1 ? " time." : " times.") + w + n;
  }
  public void Heard(Ev e) { switch (e.kind) { case EvKind.Home: case EvKind.Visit: case EvKind.Bell: bump = Mathf.Max(bump, .5f); break; case EvKind.Throw: hintAt = 0; break; case EvKind.Buy: didPart = true; hintAt = 0; break; case EvKind.Act: Banner(e.m); break; case EvKind.KeyReady: ui.Toast("The key is full."); break; case EvKind.Found: { var w = Game.I.Sim.Worlds; if (e.world >= 0 && e.world < w.Count) Banner(e.n + " of seven", w[e.world].name); } break; case EvKind.LastReady: hintAt = 0; break; } }
  public void Banner(int a) { if (a > 0 && a < Acts.Length) Banner("Part " + Roman[a], Acts[a]); }
  int bannerId; public void Banner(string top, string name) { bannerTop.text = top; bannerName.text = name; int id = ++bannerId; banner.schedule.Execute(() => { if (id == bannerId) banner.RemoveFromClassList("gone"); }).StartingIn(700); banner.schedule.Execute(() => { if (id == bannerId) banner.AddToClassList("gone"); }).StartingIn(5600); }

  // --- one line, only when it is needed
  bool didWire, didPart; float hintAt; string hintNow;
  void Teach(float dt, Sim s) {
    string want = null; float after = 5; bool any = s.S.nextId > 1; if (Game.I.Phase != Phase.Play || ui.AnyScene || ui.Drawer.Open || Game.I.Aiming) { hintAt = 0; }
    else if (s.S.lastReady) { want = "This one is hers. Pull back, and let go."; after = 2.5f; } else if (!any) { want = !ThrowInput.I ? "Pull back. Let go." : ThrowInput.I.PadUsed ? "Pull the stick. Press A." : ThrowInput.I.KeysUsed ? "Arrows to aim. Space to throw." : "Pull back. Let go."; after = 2.5f; }
    else if (s.CanWind && s.S.winds == 0) { want = "The key is full. Turn it."; after = 9; } else if (!didWire && s.S.wiresBought == 0 && s.S.winds == 0 && afford) { want = "You can hang another wire."; after = 5; } else if (!didPart && s.S.parts.Count == 0 && ui.Drawer.Affordable > 0) { want = "Something in the drawer is ready."; after = 4; }
    else if (s.S.winds == 0 && s.FreeWires < 1 && !afford && s.S.parts.Count == 0 && s.S.comets.Count > 2) { want = "Wires full. Throw anyway, it still pays."; after = 14; }
    if (want == null) hintAt = 0; else hintAt += dt; bool on = want != null && hintAt > after && hintAt < after + 14; if (hintAt > after + 40) hintAt = 0; if (on && want != hintNow) hint.text = hintNow = want; hintBox.EnableInClassList("on", on);
  }

  public void Tick(float dt) {
    var g = Game.I; var s = g.Sim; if (g.Phase != Phase.Play && g.Phase != Phase.Winding) return; drums.Set(s.Glint); drums.Tick(dt); Teach(dt, s);
    float f = (float)s.KeyFill; ready = s.CanWind; float want = f * 720; turn = Mathf.Lerp(turn, want, 1 - Mathf.Exp(-dt * 3)); spin += dt; float pulse = ready ? 1 + .07f * Mathf.Sin(spin * 5.2f) : 1; if (Game.Opt.reducedMotion) pulse = 1;
    if (Mathf.Abs(turn - want) > .05f || ready) { keyPic.style.rotate = new Rotate(turn + (ready && !Game.Opt.reducedMotion ? Mathf.Sin(spin * 2.6f) * 9 : 0)); keyPic.style.scale = new Scale(new Vector2(pulse, pulse)); }
    if (cardId >= 0) pickLine.MarkDirtyRepaint();
    if (bump > 0) { bump = Mathf.Max(0, bump - dt * 4); float b = 1 + bump * .035f; drums.Root.style.scale = new Scale(new Vector2(b, b)); }
    float gw = ui.Drawer.Affordable > 0 ? .5f + .3f * Mathf.Sin(spin * 3) : 0; glowNow = Mathf.Lerp(glowNow, gw, 1 - Mathf.Exp(-dt * 5)); if (glowNow > .004f || gw > 0) glow.style.opacity = glowNow;
    if ((slow -= dt) > 0) return; slow = .2f; double ps = s.PerSecond; if (Math.Abs(ps - lastPs) > lastPs * .002 + .001 || lastPs < 0) { lastPs = ps; perSec.text = ps <= 0 ? "" : Fmt.Num(ps) + " glint a second"; }
    double cost = s.WireCost; if (cost != lastCost) { lastCost = cost; wirePrice.text = Fmt.Num(cost); } bool can = s.Glint >= cost; if (can != afford || !told) { if (can && told) { bump = 1; Ui.Sound("caught"); } told = true; afford = can; wireBtn.EnableInClassList("dull", !can); wireWord.style.color = wirePrice.style.color = can ? new StyleColor(StyleKeyword.Null) : new StyleColor(new Color(.9f, .86f, .74f)); } wireFill.style.scale = new Scale(new Vector3(Mathf.Clamp01((float)(s.Glint / Math.Max(1, cost))), 1, 1)); wireFill.style.opacity = can ? 0 : 1;
    int used = s.UsedWires, all = s.S.wires; if (used != lastUsed || all != lastWires) { lastUsed = used; lastWires = all; int n = Mathf.Min(12, all), show = all <= 12 ? used : Mathf.RoundToInt(12f * used / all); for (int i = 0; i < 12; i++) { var h = hooks[i]; h.Show(i < n); h.EnableInClassList("used", i < show); } wireCount.text = all - used <= 0 ? (all == 1 ? "Your wire is in use. New loops pay once" : "All " + all + " wires in use. New loops pay once") : (all - used) + (all - used == 1 ? " free wire of " : " free wires of ") + all; }
    // one line under the counter always says what to work towards
    int found = s.S.found.Count, goal = s.S.lastReady ? 1 : ready ? 2 : ui.Drawer.Next != null ? ui.Drawer.NextCan ? 4 : 5 : s.S.act >= 5 && !s.S.finished ? 6 : 7; if (goal != lastGoal || ui.Drawer.Next != lastNext || s.S.act != lastAct || found != lastFound) { lastGoal = goal; lastNext = ui.Drawer.Next; lastAct = s.S.act; lastFound = found; bool go = goal <= 4; act.EnableInClassList("brass", !go); act.EnableInClassList("cream", go);
      act.text = goal == 1 ? "Old Ice is in the sling" : goal == 2 ? "The key is full. Wind it" : goal == 4 ? "In the drawer now: " + lastNext.name : goal == 5 ? "Next: " + lastNext.name + ", " + Fmt.Num(s.Cost(lastNext.id)) : goal == 6 ? "Lost worlds: " + found + " of seven" : Roman[Mathf.Clamp(lastAct, 1, 5)] + ". " + Acts[Mathf.Clamp(lastAct, 1, 5)]; }
    int pct = (int)(f * 200); if (pct != lastPct || ready != wasReady) { lastPct = pct; wasReady = ready; keyWord.text = ready ? "Wind it" : f <= 0 ? "" : "Key " + (pct / 2) + "%"; keyArc.MarkDirtyRepaint(); } winder.Show(g.Phase == Phase.Play && (s.S.act < 5 || s.S.finished));
    if (cardId >= 0) { bool there = false; foreach (var c in s.S.comets) if (c.id == cardId) there = true; if (!there) WireTap(-1); }
  }
  bool wasReady;
}

/// Digit drums like a tram meter. Each cell rolls to its next figure; letters and points just change. No strings are made.
public sealed class Drums {
  const int N = 9; public readonly VisualElement Root = E.Div("drums").Through(); public bool Snap = true; readonly VisualElement[] cell = new VisualElement[N]; readonly Label[] a = new Label[N], b = new Label[N]; readonly char[] ch = new char[N], was = new char[N]; readonly float[] pos = new float[N], want = new float[N]; readonly int[] drawn = new int[N]; int len; double last = -1;
  static readonly string[] S = new string[128]; static string Str(char c) => c < 128 ? S[c] ?? (S[c] = c.ToString()) : ""; static readonly string[] Suf = { "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No", "Dc", "Ud", "Dd", "Td", "Qad", "Qid" };
  public Drums() { for (int i = 0; i < N; i++) { Root.Add(cell[i] = E.Div("cell").Through()); cell[i].Add(a[i] = E.Text("", "")); cell[i].Add(b[i] = E.Text("", "")); drawn[i] = -1; cell[i].Show(false); } }
  void Put(char c) { if (len < N) ch[len++] = c; }
  void Int(long v) { int st = len; if (v == 0) Put('0'); while (v > 0 && len < N) { ch[len++] = (char)('0' + v % 10); v /= 10; } Array.Reverse(ch, st, len - st); }
  void Write(double v) {
    len = 0; if (double.IsNaN(v) || v < 0) v = 0; if (v < 10000) { long n = (long)v; if (n >= 1000) { Int(n / 1000); Put(','); long r = n % 1000; Put((char)('0' + r / 100)); Put((char)('0' + r / 10 % 10)); Put((char)('0' + r % 10)); } else Int(n); return; }
    int k = 0; while (v >= 999.5 && k < Suf.Length - 1) { v /= 1000; k++; } int dec = v < 9.995 ? 2 : v < 99.95 ? 1 : 0; long m = (long)Math.Round(v * (dec == 2 ? 100 : dec == 1 ? 10 : 1)), w = dec == 2 ? m / 100 : dec == 1 ? m / 10 : m; Int(Math.Min(999999, w)); if (dec > 0) { Put('.'); if (dec == 2) Put((char)('0' + m / 10 % 10)); Put((char)('0' + m % 10)); } foreach (char c in Suf[k]) Put(c);
  }
  public void Set(double v) {
    if (v == last && !Snap) return; last = v; Array.Copy(ch, was, N); int wl = len; Write(v); bool shape = wl != len; for (int i = 0; i < len && !shape; i++) shape |= char.IsDigit(ch[i]) != char.IsDigit(was[i]);
    for (int i = 0; i < N; i++) { bool on = i < len; if (shape || Snap) { cell[i].Show(on); if (on) { cell[i].EnableInClassList("thin", ch[i] == ',' || ch[i] == '.'); cell[i].EnableInClassList("unit", char.IsLetter(ch[i])); } } if (!on) continue;
      if (char.IsDigit(ch[i])) { int d = ch[i] - '0'; if (shape || Snap || !char.IsDigit(was[i])) { pos[i] = want[i] = d; drawn[i] = -1; } else { float cur = Mathf.Repeat(want[i], 10); want[i] += Mathf.Repeat(d - cur, 10); } } else if (ch[i] != was[i] || shape || Snap) { a[i].text = Str(ch[i]); b[i].text = ""; a[i].style.translate = new Translate(0, 0); drawn[i] = -2; } }
    Snap = false;
  }
  public void Tick(float dt) {
    float k = 1 - Mathf.Exp(-dt * 11); int lastDigit = -1; for (int i = 0; i < len; i++) if (char.IsDigit(ch[i])) lastDigit = i; for (int i = 0; i < len; i++) { if (!char.IsDigit(ch[i])) continue; if (i != lastDigit) { if (drawn[i] != (int)want[i] % 10 || pos[i] != want[i]) { pos[i] = want[i] = Mathf.Repeat(want[i], 10); drawn[i] = -1; } } else if (want[i] - pos[i] > 12) pos[i] = want[i] - 12; if (pos[i] == want[i] && drawn[i] == (int)want[i] % 10) continue; pos[i] = Mathf.Lerp(pos[i], want[i], k); if (want[i] - pos[i] < .01f) { pos[i] = want[i] = Mathf.Repeat(want[i], 10); }
      int d = Mathf.FloorToInt(pos[i]) % 10; float f = pos[i] - Mathf.Floor(pos[i]); if (d != drawn[i]) { drawn[i] = d; a[i].text = Str((char)('0' + d)); b[i].text = Str((char)('0' + (d + 1) % 10)); } a[i].style.translate = new Translate(0, -f * 34); b[i].style.translate = new Translate(0, (1 - f) * 34); }
  }
}
}
