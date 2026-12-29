using System; using System.Collections.Generic; using LongWay.Core; using UnityEngine; using UnityEngine.UIElements;
namespace LongWay {
/// The felt-lined drawer under the table edge. Five trays, every part in its own cut-out with a paper label in Winifred's hand. Nothing here is a menu: it is where the parts lie.
public sealed class Drawer {
  public static Action<string, Rect> OnBought;                           // part id, where it lay on the screen in pixels: Fx flies it to the machine
  readonly Ui ui; public readonly VisualElement Panel; readonly VisualElement tabs, detail, frame, baize; readonly ScrollView cells; readonly Label trayTitle, trayNote; readonly Btn[] tab = new Btn[6]; readonly VisualElement[] spark = new VisualElement[6];
  public bool Open { get; private set; } public int Shown { get; private set; } = 1; public int Affordable { get; private set; } string sel; bool compact; float slow; readonly List<Cell> list = new List<Cell>();
  static readonly string[] TrayNote = { "", "Start here. I did.", "Small, quick, and hot.", "Mind your fingers.", "I only meant to build one.", "Turn the lamp down. You will hear better." };
  readonly VisualElement dPic; readonly Label dName, dLine, dNote, dPrice, dWord; readonly Btn dBuy; readonly VisualElement dHold;

  sealed class Cell { public Part p; public VisualElement root, pic, stamp, edge; public Btn btn; public Label name, price; public VisualElement priceRow; public PartState st = (PartState)(-1); public float near = -1; public bool can, use; public Slot slot; }
  sealed class Slot { public Part a, b; public Btn knob; public int side = -1; }

  public Drawer(Ui u) {
    ui = u; Panel = E.Div("drawer"); u.DrawerLayer.Add(Panel); frame = E.Div("frame wood fill"); Panel.Add(frame); baize = E.Div("baize felt"); tabs = E.Div("tabs"); frame.Add(tabs);
    for (int i = 1; i <= 5; i++) { int n = i; var b = new Btn(() => Tray(n)) { Quiet = true }.Cls("tab"); b.Add(E.Text(Hud.Roman[i], "s4 num engraved")); b.Add(spark[i] = E.Icon("i_glint", "spark")); spark[i].Show(false); tabs.Add(tab[i] = b); } var shut = E.Round("i_close", () => Toggle(false), "cream"); shut.style.marginLeft = 4; tabs.Add(shut);
    frame.Add(baize); var tt = E.Div("traytitle row spread").Through(); tt.Add(trayTitle = E.Text("", "s4 fell cream lit nowrap")); tt.Add(trayNote = E.Text("", "s3 hand cream lit")); trayNote.style.flexShrink = 1; trayNote.style.marginLeft = 8; trayNote.style.opacity = .85f; baize.Add(tt);
    cells = E.Scroll("cells"); baize.Add(cells); baize.Add(detail = E.Div("detail")); var pp = E.Div("paper"); detail.Add(pp); pp.Add(dPic = E.Div("big").Through()); var col = E.Div("grow"); pp.Add(col); col.Add(dName = E.Text("", "s5 hand ink")); col.Add(dLine = E.Text("", "s3 bold ink")); col.Add(dNote = E.Text("", "s3 hand ink2 note"));
    dBuy = new Btn(BuySel) { Quiet = true }.Cls("btn green first"); dBuy.Add(dHold = E.Div("fillbar").Through()); dBuy.Add(dWord = E.Text("Take it", "s3")); var pr = E.Div("row").Through(); pr.style.marginLeft = 10; pr.name = "price"; pr.Add(E.Icon("i_glint", "small")); pr.Add(dPrice = E.Text("", "s3 num")); dPrice.style.marginLeft = 4; dBuy.Add(pr); col.Add(dBuy); Panel.Add(E.Div("rail").Through()); Fit();
  }
  public void Fit() {
    if (Panel == null) return; bool p = ui.Portrait; compact = ui.Small; float w = p ? ui.W : Mathf.Min(ui.W * .42f, 500), h = p ? Mathf.Clamp(ui.H * .42f, 318, compact ? 380 : 520) : ui.H; if (p && !compact) compact = h < 560; Panel.style.width = p ? StyleKeyword.Null : new StyleLength(w); Panel.style.height = p ? new StyleLength(h) : StyleKeyword.Null; Panel.EnableInClassList("compact", compact);
    cells.mode = compact ? ScrollViewMode.Horizontal : ScrollViewMode.Vertical; cells.contentContainer.style.flexDirection = compact ? FlexDirection.Row : FlexDirection.Column; built = false; Cover(); if (Open) Fill();
  }
  void Cover() { if (!CameraRig.I) return; var c = CameraRig.I.Cover; float bottom = ui.Portrait ? 66f / ui.H : 0; if (ui.Portrait) CameraRig.I.Cover = new Vector4(0, .10f, 0, Open ? Panel.style.height.value.value / ui.H : bottom); else CameraRig.I.Cover = new Vector4(0, 0, Open ? Panel.style.width.value.value / ui.W : 0, 0); }
  bool built; public void Reset() { built = false; sel = null; Shown = 1; Toggle(false); slow = 0; }
  public void Toggle() => Toggle(!Open);
  public void Toggle(bool on) { if (on && (Game.I == null || Game.I.Phase != Phase.Play || ui.AnyScene)) return; if (on == Open) return; Open = on; Panel.EnableInClassList("open", on); Ui.Sound(on ? "drawer_open" : "drawer_close"); if (on) { if (!built) { Shown = Mathf.Clamp(BestTray(), 1, 5); } Fill(); ui.Cursor(null); if (Ui.KeysLast) Panel.schedule.Execute(() => ui.Move(Vector2.zero)).StartingIn(80); } else ui.Cursor(null); Cover(); }
  int BestTray() { var s = Game.I.Sim; int t = 0; double c = double.MaxValue; foreach (var p in Catalog.Parts) if (s.State(p.id) == PartState.Priced && s.Cost(p.id) < c) { c = s.Cost(p.id); t = p.tray; } return t == 0 ? Mathf.Clamp(s.S.act, 1, 5) : t; }
  public void Tray(int n) { n = Mathf.Clamp(n, 1, 5); if (n > Game.I.Sim.S.act) { Ui.Sound("no"); ui.Toast("That tray is stuck. It will come loose."); return; } if (n == Shown && built) return; Shown = n; sel = null; Ui.Sound("page"); Fill(); if (Ui.KeysLast) Panel.schedule.Execute(() => ui.Move(Vector2.zero)).StartingIn(40); }
  public void Edge(Vector2 d) { if (Mathf.Abs(d.x) > .5f) { int n = Shown + (d.x > 0 ? 1 : -1); if (n >= 1 && n <= Game.I.Sim.S.act) Tray(n); } }

  void Fill() {
    var s = Game.I.Sim; built = true; list.Clear(); cells.Clear(); cells.scrollOffset = Vector2.zero; var box = E.Div("in"); cells.Add(box); trayTitle.text = Hud.Acts[Shown]; trayNote.text = TrayNote[Shown]; for (int i = 1; i <= 5; i++) { tab[i].EnableInClassList("on", i == Shown); tab[i].EnableInClassList("shut", i > s.S.act); }
    foreach (var p in Catalog.Parts) { if (p.tray != Shown) continue; if (p.pair != null && Second(p)) continue; if (p.pair != null) { Part q = Catalog.Part(p.pair); var two = E.Div("part two"); var slot = new Slot { a = p, b = q }; var row = E.Div("row"); two.Add(row); row.Add(Make(p, slot)); row.Add(Make(q, slot)); var k = new Btn(() => Swap(slot)).Cls("bare slider"); k.style.minHeight = 30; k.Add(E.Div("track").Through()); k.Add(E.Div("knob").Through()); slot.knob = k; k.Show(false); two.Add(k); box.Add(two); } else { var one = E.Div("part"); one.Add(Make(p, null)); box.Add(one); } }
    if (sel == null) { double c = double.MaxValue; foreach (var x in list) if (s.State(x.p.id) == PartState.Priced && s.Cost(x.p.id) < c) { c = s.Cost(x.p.id); sel = x.p.id; } if (sel == null && list.Count > 0) sel = list[0].p.id; } foreach (var x in list) Refresh(x, true); Detail(); if (compact) foreach (var x in list) if (x.p.id == sel) { var t = x; cells.schedule.Execute(() => { if (t.root.panel != null) cells.ScrollTo(t.root); }).StartingIn(60); }
  }
  static bool Second(Part p) { foreach (var q in Catalog.Parts) { if (q == p) return false; if (q.id == p.pair) return true; } return false; }
  VisualElement Make(Part p, Slot slot) {
    var c = new Cell { p = p, slot = slot }; list.Add(c); c.root = E.Div(slot != null ? "slot part" : ""); if (slot != null) { c.root.style.width = StyleKeyword.Auto; c.root.style.paddingTop = c.root.style.paddingBottom = 0; c.root.style.paddingLeft = c.root.style.paddingRight = 1; } var b = c.btn = new Btn(() => Select(p.id)) { Quiet = true }; b.OnFocus = () => Select(p.id, false); c.root.Add(b);
    var r = E.Div("recess").Through(); b.Add(r); r.Add(E.Div("sellight").Through()); r.Add(c.pic = E.Div("pic").Through()); r.Add(c.edge = E.Div("fill").Through()); c.edge.generateVisualContent += m => Edge(m, c); r.Add(c.stamp = E.Div("stampmark").Through()); E.Pic(c.pic, "part_" + p.id, "i_cog");
    var tag = E.Div("tag paper").Through(); b.Add(tag); tag.Add(c.name = E.Text(p.name, "s2 bold ink")); tag.Add(c.priceRow = E.Div("row").Through()); c.priceRow.Add(E.Icon("i_glint", "small dk")); c.priceRow.Add(c.price = E.Text("", "s2 num ink")); c.price.style.marginLeft = 3; return c.root;
  }
  // the edge of the recess fills with light as you come near the price
  static void Edge(MeshGenerationContext m, Cell c) {
    if (c.st != PartState.Priced || c.near <= .003f) return; var p = m.painter2D; Rect r = c.edge.contentRect; float i = 4.5f, w = r.width - i * 2, h = r.height - i * 2, left = (w + h) * 2 * Mathf.Min(1, c.near); if (w < 5) return; p.lineWidth = 3; p.lineJoin = LineJoin.Round; p.lineCap = LineCap.Round; p.strokeColor = c.can ? new Color(1, .93f, .64f) : new Color(.86f, .65f, .3f, .9f); p.BeginPath(); Vector2 a = new Vector2(i, i + h); p.MoveTo(a); 
    foreach (var (d, l) in new[] { (new Vector2(0, -1), h), (new Vector2(1, 0), w), (new Vector2(0, 1), h), (new Vector2(-1, 0), w) }) { float k = Mathf.Min(l, left); a += d * k; p.LineTo(a); left -= k; if (left <= 0) break; } p.Stroke();
  }
  void Refresh(Cell c, bool force = false) {
    var s = Game.I.Sim; var st = s.State(c.p.id); if (c.slot != null && c.slot.b == c.p && st == PartState.Shape) st = s.State(c.slot.a.id); double cost = s.Cost(c.p.id); bool can = st == PartState.Priced && s.Glint >= cost, use = st == PartState.Owned && (c.p.pair == null || s.Has(c.p.id)); float near = Mathf.Clamp01((float)(s.Glint / Math.Max(1, cost)));
    if (st != c.st || force || use != c.use) { c.st = st; c.use = use; c.pic.EnableInClassList("gone", st != PartState.Priced && c.p.pair == null || st == PartState.Shape || st == PartState.Hidden); c.pic.style.opacity = st == PartState.Shape ? .5f : st == PartState.Owned ? c.p.pair != null ? use ? 1 : .35f : .28f : 1; c.stamp.Show(st == PartState.Owned && use); c.priceRow.Show(st == PartState.Priced); c.name.text = st == PartState.Shape || st == PartState.Hidden ? "?" : c.p.name; c.price.text = Fmt.Num(cost); c.edge.MarkDirtyRepaint();
      if (c.slot != null && c.slot.a == c.p) { bool own = st == PartState.Owned; c.slot.knob.Show(own); c.slot.knob.EnableInClassList("right", own && !s.Has(c.p.id)); } }
    if (Mathf.Abs(near - c.near) > .008f || can != c.can) { c.near = near; c.can = can; c.edge.MarkDirtyRepaint(); } c.root.EnableInClassList("sel", c.p.id == sel); if (c.slot != null) c.btn.EnableInClassList("sel", c.p.id == sel);
  }
  void Swap(Slot k) { var s = Game.I.Sim; string to = s.Has(k.a.id) ? k.b.id : k.a.id; s.Use(to); Ui.Sound("swap"); Select(to, false); foreach (var c in list) Refresh(c); }
  public void Select(string id, bool say = true) { if (say) Ui.Sound("tick"); sel = id; foreach (var c in list) { c.root.EnableInClassList("sel", c.p.id == id); if (c.p.id == id && say) cells.ScrollTo(c.root); } Detail(); }
  void Detail() {
    var p = sel == null ? null : Catalog.Part(sel); detail.style.visibility = p == null ? Visibility.Hidden : Visibility.Visible; if (p == null) return; var s = Game.I.Sim; var st = s.State(p.id); bool known = st == PartState.Priced || st == PartState.Owned; if (!known && p.pair != null && s.State(p.pair) == PartState.Priced) { known = true; st = PartState.Priced; }
    E.Pic(dPic, "part_" + p.id, "i_cog"); dPic.EnableInClassList("gone", !known); dPic.EnableInClassList("pic", true); dName.text = known ? p.name : "Something goes here"; dLine.text = known ? p.line : "You can see its shape. You will know it when you get there."; dNote.text = known ? p.note : ""; bool both = p.pair != null && st == PartState.Priced; if (both) dLine.text = p.line + " Comes with " + Catalog.Part(p.pair).name + ". Swap when you like.";
    dNote.Show(known && !compact); bool swap = st == PartState.Owned && p.pair != null && !s.Has(p.id); dBuy.Show(st == PartState.Priced || swap); dBuy.Q("price").Show(st == PartState.Priced); dWord.text = swap ? "Use this one" : both ? "Take the pair" : "Take it"; dPrice.text = Fmt.Num(s.Cost(p.id)); lastCan = -1; Buyable();
  }
  int lastCan = -1; void Buyable() { if (sel == null) return; var s = Game.I.Sim; bool own = s.State(sel) == PartState.Owned, can = own || s.Glint >= s.Cost(sel); int c = can ? 1 : 0; if (c != lastCan) { lastCan = c; dBuy.EnableInClassList("green", can); dBuy.EnableInClassList("dull", !can); } dHold.style.width = can ? 0 : Length.Percent(Mathf.Clamp01((float)(s.Glint / Math.Max(1, s.Cost(sel)))) * 100); }
  void BuySel() {
    var s = Game.I.Sim; if (sel == null) return; string id = sel; if (s.State(id) == PartState.Owned) { s.Use(id); Ui.Sound("swap"); foreach (var c in list) Refresh(c); Detail(); return; } Cell cell = null; foreach (var c in list) if (c.p.id == id) cell = c; Rect at = ui.ToScreen(cell != null ? cell.pic : dPic);
    if (!s.Buy(id)) { Ui.Sound("no"); dBuy.style.translate = new Translate(5, 0); dBuy.schedule.Execute(() => dBuy.style.translate = StyleKeyword.Null).StartingIn(70); return; } try { OnBought?.Invoke(id, at); } catch (Exception e) { Debug.LogException(e); } if (OnBought == null) { if (Fx.I && CameraRig.I && Ui.FakeSize == null) Send(id, at); else Fly(cell, id); }
    foreach (var c in list) Refresh(c, true); Detail(); string next = null; double best = double.MaxValue; foreach (var c in list) if (c.st == PartState.Priced && s.Cost(c.p.id) < best) { best = s.Cost(c.p.id); next = c.p.id; } string stay = id; Panel.schedule.Execute(() => { if (sel == stay && next != null && Open) Select(next, false); }).StartingIn(1600); if (id == "oldice") Panel.schedule.Execute(() => Toggle(false)).StartingIn(900);
  }
  static void Send(string id, Rect at) {
    var p = Catalog.Part(id); var s = Game.I.Sim; Vector3 to = new Vector3(0, 0, -1); if (p.world != null) { for (int i = 0; i < s.Worlds.Count; i++) if (s.Worlds[i].id == p.world) { var w = s.WorldPos(i, s.Now + 1); to = new Vector3((float)w.x, (float)w.y, -1); } } else if (id.StartsWith("sling") || id.StartsWith("porch") || id.StartsWith("glass") || id == "detent" || id == "pair" || id == "bell" || id == "oldice" || id == "trumpet") to = new Vector3(0, -10, -1); else if (id == "lens") to = new Vector3((float)Sim.LensPos.x, (float)Sim.LensPos.y, -1); else if (id == "away") to = new Vector3((float)Sim.AwayPos.x, (float)Sim.AwayPos.y, -1);
    Vector2 from = CameraRig.I.ScreenToPlane(at.center); Fx.I.PartFlight(Art.Tex("part_" + id), new Vector3(from.x, from.y, -2), to, null);
  }
  // without the effects the part still leaves the drawer: it lifts out and goes to the middle of the table
  void Fly(Cell c, string id) { if (c == null) return; var r = c.pic.worldBound; var g = E.Div("pic").Through(); E.Pic(g, "part_" + id, "i_cog"); g.style.position = Position.Absolute; g.style.width = r.width; g.style.height = r.height; g.style.left = r.x; g.style.top = r.y; ui.Root.Add(g); float t = 0; Vector2 to = new Vector2(ui.W * (ui.Portrait ? .5f : .3f), ui.H * (ui.Portrait ? .3f : .5f)) - r.center; g.schedule.Execute(() => { t += .02f; float k = Mathf.SmoothStep(0, 1, t); g.style.translate = new Translate(to.x * k, to.y * k - 60 * Mathf.Sin(k * Mathf.PI)); g.style.scale = new Scale(Vector2.one * (1 + .5f * Mathf.Sin(k * Mathf.PI) - .7f * k)); g.style.opacity = 1 - Mathf.Clamp01((k - .8f) * 5); if (t >= 1) g.RemoveFromHierarchy(); }).Every(16).Until(() => t >= 1); }
  public void Heard(Ev e) { if (e.kind == EvKind.NewPart || e.kind == EvKind.Wound || e.kind == EvKind.Act) { slow = 0; if (e.kind != EvKind.NewPart) built = false; } }
  public void Tick(float dt) {
    if ((slow -= dt) > 0 || Game.I.Phase != Phase.Play) return; slow = Open ? .15f : .4f; var s = Game.I.Sim; int n = 0, mask = 0; var ps = Catalog.Parts; for (int i = 0; i < ps.Count; i++) { var p = ps[i]; if (s.State(p.id) == PartState.Priced && s.Glint >= s.Cost(p.id)) { n++; mask |= 1 << p.tray; } } Affordable = n;
    if (!Open) return; for (int i = 1; i <= 5; i++) spark[i].Show((mask & 1 << i) != 0); for (int i = 0; i < list.Count; i++) Refresh(list[i]); Buyable();
  }
}
}
