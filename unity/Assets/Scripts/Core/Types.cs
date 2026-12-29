using System;
using System.Collections.Generic;

// The rules of The Long Way Round. Plain C#, no Unity types, deterministic. This file is the CONTRACT between the
// rules and everything that draws, sings or shows them. Add to it if you must; never rename or remove.
namespace LongWay.Core {

public struct V2 {
  public double x, y; public V2(double x, double y) { this.x = x; this.y = y; }
  public static V2 operator +(V2 a, V2 b) => new V2(a.x + b.x, a.y + b.y);
  public static V2 operator -(V2 a, V2 b) => new V2(a.x - b.x, a.y - b.y);
  public static V2 operator *(V2 a, double k) => new V2(a.x * k, a.y * k);
  public double Len => Math.Sqrt(x * x + y * y); public double Len2 => x * x + y * y;
  public static double Dot(V2 a, V2 b) => a.x * b.x + a.y * b.y; public static double Cross(V2 a, V2 b) => a.x * b.y - a.y * b.x;
  public static V2 Polar(double ang, double r) => new V2(Math.Cos(ang) * r, Math.Sin(ang) * r);
}

public static class K {
  public const double Tooth = 0.5;            // seconds in one tooth of the machine: one beat. All settled loops and worlds last a whole number of teeth
  public const double Grid = Tooth / 4;       // every sounded event lands on this grid
  public const double HomeR = 10;             // Home is fixed at (0,-10), the sun at (0,0). The machine is geared so Home stays still
  public static readonly V2 Home = new V2(0, -HomeR);
  public const double HomeTeeth = 12;         // a circular orbit at Home's distance takes 12 teeth
  public const double GM = 4 * Math.PI * Math.PI * HomeR * HomeR * HomeR / (HomeTeeth * Tooth * HomeTeeth * Tooth);
  public const double SunR = 1.35, HomeBody = 0.8, Dt = 1.0 / 120, FarAway = 170;
  public const int PathPoints = 256;          // a settled loop is this many points, equally spaced in time, closed (point 0 is Home)
  public const int Loop = 64;                 // teeth in a recorded cylinder (32 seconds)
  public static double Radius(double teeth) => HomeR * Math.Pow(teeth / HomeTeeth, 2.0 / 3.0);
}

public enum EvKind {
  Throw,        // id comet, pos, n = how many were thrown with it
  Pass,         // comet id came closest to world: note, amount (gift, or pay with the felt hammer), n = 1 if in tune
  Home,         // comet id came home: amount, note, n = comets in this chord, m = 1 if in tune
  Visit,        // came home but no wire was free: pays once, comet leaves
  Settle,       // comet id is on a wire for ever: n = teeth, m = in tune with world (or -1)
  Swap,         // comet id took the wire of comet n (Fair Swap)
  Lost,         // a throw became a story: key = story id, pos, amount, n = 1 if the story is new
  Skip,         // skipped off the sun
  Gems,         // ice shaken loose at world: amount, pos
  Ring,         // strummed the rings of world (several events in a row on the grid)
  RoundTrip,    // went right round a giant
  Eight,        // went round both suns
  Split,        // cracked in two near a sun
  Tail,         // crossed a fresh tail: amount
  Bell,         // the doorbell: amount
  Buy,          // key = part id
  NewPart,      // key = part id became visible in the drawer
  Wire,         // bought a wire: n = wires now
  GuestIn, GuestCaught, GuestGone,   // visitor: key = guest id, pos, amount
  KeyReady,     // the winding key is full
  Wound,        // the orrery was wound: n = windings so far, m = act
  Act,          // act m began
  Ping,         // a comet passed a lost world that is still dark: world, note, n = pings so far, m = pings needed, vel = closeness
  Found,        // lost world found: world, n = how many found
  Everyone,     // Everyone At Once: all comets come home together
  LastReady,    // the last comet is ready to throw
  LastThrow,    // it has left. The ending starts here
  Milestone     // key = short id, shown as a line of text
}

public struct Ev {
  public EvKind kind; public double t;      // sim time at which it is seen and heard, on the grid; may be up to K.Grid ahead of Now
  public int id, world, n, m; public int midi; public float vel;   // vel 0..1 loudness
  public double amount; public V2 pos; public string key;
}

public enum CometState { Flying, Wired, Leaving, Gone }

[Serializable] public class Comet {
  public int id; public CometState state; public int size;       // size 0 normal, 1 heavy
  public bool byArm; public double born;
  // flying
  public V2 p, v; public double flown; public bool left; public List<V2> trail = new List<V2>();
  // wired: position at time t is Path at phase ((t - phase0) / (teeth*Tooth)) mod 1
  public int teeth; public double phase0; public float[] path;   // x,y pairs, K.PathPoints of them
  public int note; public int tuneWorld = -1; public int tuneP, tuneQ;    // in tune with that world at p:q
  public double basket; public long homes; public double lastPay; public int train; // train: offset index in Round in Three
  public double lit;                                                // time of the last homecoming, for glow
  // The whole flight is worked out at the moment of the throw and played back, so the aim line never lies: path holds it, dur is its length
  public double dur; public string fate = ""; public int fateWorld = -1; public int lead;   // lead: id of the comet that owns the wire (its own id unless it is a follower in a train)
  public double angle, power;
  [NonSerialized] public uint inside, fired; [NonSerialized] public long due; [NonSerialized] public bool brushed, lensed, tripped, eighted, wrap;
  [NonSerialized] public double[] sweep; [NonSerialized] public double warpA, warpB, coolTail, coolAway, splitAt; [NonSerialized] public V2 splitP, splitV; [NonSerialized] public int cell;
}

public enum WorldKind { Sun, Home, Moon, Inner, Giant, Child, Lost }

public sealed class World {
  public string id, name; public WorldKind kind; public double teeth, orbit, radius, mass, phase; public int parent = -1; // parent: index of the world it goes round (the Moon round Home), else the sun
  public int degree; public string voice;                           // scale degree and instrument
  public double gift; public bool dark;                             // dark: a lost world not yet found
}

public enum PartState { Hidden, Shape /* an empty recess in the felt */, Priced, Owned }

public sealed class Part {
  public string id, name, line /* what it does, plain */, note /* Winifred's label, dry */; public int tray /*1..5*/; public double cost;
  public bool verb; public string pair /* the other half of an either/or, both owned together, one active */; public string world /* adds this world */; public string[] needs;
}
public sealed class KeyPart { public string id, name, line, note; public int cost; public string[] needs; }     // bought with Turns, kept for ever
public sealed class Mode { public string id, name, line; public int[] scale; public int root; public int fromWind; }
public sealed class Story { public string id, title, text; }        // a throw that went wrong, as a postcard
public sealed class Guest { public string id, name, text; }
public sealed class LetterText { public string id, text; public int act; }     // Winifred's notes

public struct AimInfo {
  public V2 v0; public double power, angle; public int teeth; public bool comesHome; public bool inTune; public int tuneWorld; public int note;
  public string fate;                                                // "home", "sun", "away", "world", "unknown"
  public int shown;                                                  // how many points of path the player may see
  public V2[] path; public int count;                                // points every 1/30 s from the hand; the array is reused
  public float[] hum;                                                // per lost world 0..1: how close this throw will pass (Act V: aim by ear)
  public float[] pan;                                                // per lost world -1..1
}

[Serializable] public class PinNote { public float t; public int midi; public float vel; public int voice; }      // t in teeth, 0..Loop
[Serializable] public class Cylinder { public int wind, act, comets; public string mode; public double pay; public List<PinNote> pins = new List<PinNote>(); public List<Comet> best = new List<Comet>(); }

public sealed class AwayReport { public double seconds, credited, glint; public long homes; public string[] choices; public string line; }

/// What the game holds. Everything here is saved.
[Serializable] public class GameState {
  public int version = 1; public ulong seed; public double time, played, totalPlayed;
  public double glint, runGlint, allGlint; public int turns, allTurns; public int winds, act = 1; public string mode = "fair";
  public int wires = 3, wiresBought; public List<Comet> comets = new List<Comet>(); public int nextId = 1;
  public List<string> parts = new List<string>(), off = new List<string>(), keys = new List<string>(), seen = new List<string>();
  public List<string> stories = new List<string>(), guests = new List<string>(), letters = new List<string>(), marks = new List<string>();
  public Dictionary<string, double> stats = new Dictionary<string, double>();
  public Dictionary<string, int> pings = new Dictionary<string, int>(); public List<string> found = new List<string>();
  public List<Cylinder> shelf = new List<Cylinder>(); public bool lastReady, lastThrown, finished; public double lastThrownAt; public long savedAtUnix;
}
}
