using System.Collections.Generic; using LongWay.Core; using UnityEngine; using UnityEngine.UIElements;
namespace LongWay {
/// Winifred's notes. One at a time, from the side, never in the way. Tap to put it with the others; it goes there by itself if you are busy.
public sealed class Letters {
  readonly Ui ui; readonly VisualElement box; readonly Queue<string> waiting = new Queue<string>(); VisualElement now; float left, gap = 1.2f; public string Last = ""; public bool Up => now != null;
  public Letters(Ui u) { ui = u; u.PaperLayer.Add(box = E.Div("letters").Through()); }
  public void Heard(Ev e) { if (e.kind == EvKind.Milestone && e.key != null && Catalog.Letter(e.key) != null) waiting.Enqueue(e.key); }
  public void Show(string id) { waiting.Enqueue(id); gap = 0; }
  public void Clear() { waiting.Clear(); if (now != null) { now.RemoveFromHierarchy(); now = null; } gap = 1.2f; }
  public void Tick(float dt) {
    var p = Game.I.Phase; if (p != Phase.Play && (now != null || waiting.Count > 0) && p != Phase.Winding) Clear(); bool ok = p == Phase.Play && !ui.AnyScene && !ui.Drawer.Open; box.Show(ok); if (!ok) return; box.style.top = Mathf.Max(ui.Portrait ? 186 : ui.Small ? 104 : 128, ui.Hud.Under + 8); // never over the line that says what is next
    if (now != null) { if ((left -= dt) < 0) Away(); return; } if (waiting.Count == 0 || (gap -= dt) > 0 || Game.I.Aiming || ui.Portrait && ui.Menus.CardUp) return; var l = Catalog.Letter(waiting.Dequeue()); if (l == null) return; Last = l.id;
    var b = new Btn(Away) { Quiet = true }.Cls("bare letter"); b.style.flexDirection = FlexDirection.Column; b.style.alignItems = Align.Stretch; var s = E.Div("sheet").Through(); b.Add(s); s.Add(E.Text(l.text, "hand ink")); s.Add(E.Text("Tap to keep it", "s1 ital ink2")); now = b; box.Add(b); b.schedule.Execute(() => b.AddToClassList("in")).StartingIn(30); left = 6 + l.text.Length * .06f; Ui.Sound("page");
  }
  void Away() { if (now == null) return; var n = now; now = null; gap = 1.5f; n.AddToClassList("out"); Ui.Sound("page"); n.schedule.Execute(() => n.RemoveFromHierarchy()).StartingIn(500); }
}
}
