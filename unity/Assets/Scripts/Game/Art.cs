using System.Collections.Generic; using UnityEngine;
namespace LongWay {
/// Every picture comes from Resources/art. A missing one gives null once and says so, so half-finished art never stops the game.
public static class Art {
  static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
  public static Texture2D Tex(string name) {
    if (cache.TryGetValue(name, out var t)) return t;
    t = Resources.Load<Texture2D>("art/" + name); if (t == null) Debug.LogWarning("ART missing " + name); cache[name] = t; return t;
  }
  public static bool Has(string name) => Tex(name) != null;
}
}
