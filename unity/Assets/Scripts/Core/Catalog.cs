using System;
using System.Collections.Generic;

// Every word and every number of the machine. Costs and key targets come from tools/bot (see docs/BALANCE.md): change them there.
namespace LongWay.Core {
public static class Catalog {
  public static double WireBase = 12, WireGrowth = 1.6;
  /// Glint the key needs in each winding, 1 to 7.
  public static double[] KeyTargets = { 18000, 8.5e5, 1.5e7, 1.2e9, 2.4e11, 7.7e12, 1.9e15 };
  /// Every mode shares this root (D), so the beds of root and fifth fit them all.
  public const int Root = 50;
  /// PinNote.voice is an index into this.
  public static readonly string[] Voices = { "celesta", "glass", "kalimba", "bell", "harp", "bowl", "choir", "musicbox" };
  public static readonly string[] Lost = { "lost_1", "lost_2", "lost_3", "lost_4", "lost_5", "lost_6", "lost_7" };
  public static readonly string[] TrayNames = { "One Planet", "The Inner Worlds", "The Giants", "Two Suns", "The Dark" };

  static Part P(int tray, string id, string name, double cost, string line, string note, bool verb = false, string world = null, string pair = null, params string[] needs) => new Part { tray = tray, id = id, name = name, cost = cost, line = line, note = note, verb = verb, world = world, pair = pair, needs = needs };
  public static readonly List<Part> Parts = new List<Part> {
    P(1, "sling1", "A Longer Arm", 25, "Throw harder. Loops up to twice as long.", "Off the kitchen scales. Nobody has weighed anything since.", true),
    P(1, "glass1", "Reading Glass", 60, "See much more of where it will go.", "Mother's. She had read everything by then.", true),
    P(1, "moon", "The Moon", 110, "Goes round Home. Comets that brush it bring double.", "I looked it up. It really is just there all the time.", false, "moon"),
    P(1, "porch1", "Bigger Porch", 260, "Home catches comets from further off.", "Leave the light on. That is most of it.", true),
    P(1, "polish1", "Brass Polish", 480, "Every homecoming pays double.", "Do the bits you can't see as well."),
    P(1, "detent", "Click Wheel", 900, "The pull clicks at every whole tooth, so you can throw the same note twice.", "From the safe at the bank. They have another.", true),
    P(1, "pair", "Two in the Hand", 1700, "Throw two at once, one to each side.", "It always seemed unkind to send one.", true),
    P(1, "tail", "Long Tails", 1800, "Tails stay lit. A comet that crosses a fresh one picks up glint.", "They're mostly dust. So is the good carpet.", true),
    P(1, "bell", "The Doorbell", 2600, "Every eighth homecoming rings it and pays eight times.", "Eight times out of eight it is the post."),

    P(2, "cinder", "Cinder", 12000, "A small hot world, close in. 6 teeth. Passing it puts a gift in the basket.", "Do not touch. I have touched it.", false, "cinder"),
    P(2, "verdigris", "Verdigris", 47000, "A copper world gone green. 8 teeth.", "Left out in the rain on purpose. Took nine years.", false, "verdigris"),
    P(2, "tune", "Tuning Fork", 66000, "Loops in step with a world glow, and pay double or more.", "Hit it on your knee. Not the bad knee.", false, null, null, "cinder"),
    P(2, "marl", "Marl", 92000, "A wet blue world, just past Home. 18 teeth.", "There is weather on it. I put in the weather last.", false, "marl"),
    P(2, "arm", "The Brass Arm", 1.5e5, "Repeats your last throw while your hands are busy.", "It does what I did last. I should be more careful what I do last."),
    P(2, "gems", "Loose Ice", 1.9e5, "Close passes shake gems out of a comet.", "Sweep up afterwards. Keep the big ones.", true),
    P(2, "guest", "Guest Book", 7.2e5, "Rare visitors cross the table. Any comet that is there can catch them.", "Nobody signs it. They just eat the biscuits.", false),
    P(2, "glass2", "Tomorrow Glass", 1.2e6, "The aim shows where the worlds will be, not where they are.", "Only does planets. I did ask about Thursday.", true, null, null, "glass1"),
    P(2, "sling2", "A Much Longer Arm", 1.9e6, "Loops up to 72 teeth.", "The clothes prop. Washing can wait.", true, null, null, "sling1"),
    P(2, "skip", "Skipping Stone", 2.0e6, "A comet that hits the sun skips off it, once.", "Flat side down. It's all in the wrist, and the wrist is brass.", true),
    P(2, "felt", "Felt Hammer", 2.1e6, "Passes pay on the spot, softly.", "For after nine o'clock.", false, null, "steel"),
    P(2, "steel", "Steel Hammer", 2.1e6, "Homecomings pay three times, brightly.", "For the deaf uncle.", false, null, "felt"),

    P(3, "bellows", "Old Bellows", 9.8e6, "A heavy giant. It bends everything. 36 teeth.", "Took four of us to lift. Two of them have forgiven me.", false, "bellows"),
    P(3, "rings", "The Rings", 8.1e7, "A comet through Bellows' rings strums them. Every string pays.", "Piano wire. The piano was past helping.", false, null, null, "bellows"),
    P(3, "train", "Round in Three", 1.0e8, "Every throw puts three comets on the same wire, one after another.", "Row, row, row your boat. You see.", true),
    P(3, "trip", "Scenic Route", 1.1e8, "A comet that goes right round a giant brings home three times as much.", "Father drove like this. We saw a lot of reservoirs.", true, null, null, "bellows"),
    P(3, "porch2", "Doormat", 1.8e8, "Home pulls gently at strays.", "It says WIPE. It used to say more.", true, null, null, "porch1"),
    P(3, "hush", "Hush", 1.9e8, "A pale ice giant. Doubles the basket of anyone who visits. 60 teeth.", "Nothing to report. Lovely.", false, "hush"),
    P(3, "arm2", "The Second Arm", 1.0e9, "Makes its own throws and fills empty wires with good loops.", "Better at it than me. I have told it so.", false, null, null, "arm"),
    P(3, "moons", "Bellows' Children", 2.1e9, "Four small moons that never stop talking.", "Four. I counted twice and they moved.", false, null, null, "bellows"),
    P(3, "heavy", "Heavy Ice", 3.4e9, "Bigger comets with a wider reach. They pay half as much again.", "Two buckets instead of one. Mind the stairs.", true),
    P(3, "polish2", "Better Polish", 5.9e9, "Every homecoming pays five times.", "The tin says do not inhale. The tin is no fun.", false, null, null, "polish1"),
    P(3, "long", "The Long Way", 2.9e10, "Loops over 32 teeth pay five times.", "Via the coast.", false, null, "short"),
    P(3, "short", "The Short Cut", 2.9e10, "Loops under 16 teeth pay six times.", "Through the allotments. Keep your head down.", false, null, "long"),

    P(4, "ember", "Ember", 1.1e11, "A second sun, on its own slow round. 48 teeth.", "In case of the first one.", false, "ember"),
    P(4, "sling3", "All the Arm There Is", 1.0e12, "Nearly nothing is too far.", "I have run out of arm. This is the arm.", true, null, null, "sling2"),
    P(4, "lens", "The Burning Lens", 1.9e12, "A great glass lens. Comets that fly through its light have their basket doubled.", "Off a lighthouse. They were changing to electric.", false),
    P(4, "eight", "Figure of Eight", 2.0e12, "Go round Ember as well and bring home eight times as much.", "You have to lean.", true, null, null, "ember"),
    P(4, "glass3", "The Whole Way Round", 2.2e13, "The aim shows the entire loop.", "Rather takes the fun out. Rather useful, though.", true, null, null, "glass2"),
    P(4, "away", "Away", 3.2e13, "A second porch on the far side. Comets pay there too.", "Everyone should have somewhere else to go.", true),
    P(4, "split", "Split Ice", 4.9e13, "A comet that passes close to the sun cracks into two.", "Not broken. More.", true),
    P(4, "polish3", "The Good Polish", 5.2e13, "Every homecoming pays ten times.", "For best. I have decided this is best.", false, null, null, "polish2"),
    P(4, "chorus", "Chorus", 4.3e14, "Chords pay far more.", "All together, please. That means you, tenors.", false, null, "solo"),
    P(4, "solo", "Soloist", 4.3e14, "A comet that comes home alone pays far more.", "She never liked the others.", false, null, "chorus"),

    P(5, "trumpet", "Ear Trumpet", 2.4e15, "Hear the lost worlds from further away as you aim.", "Say it again, dear. Slower.", true),
    P(5, "echo", "Echo", 9.0e15, "Every pass out there sends back a ring that shows how near it was. A wider reach in the dark.", "Shout, then count.", true),
    P(5, "lamp", "Lamp Comet", 3.0e16, "Comets light what they pass. Each pass out there counts twice.", "A candle in a jam jar. The oldest idea there is.", true),
    P(5, "patience", "Patience", 5.4e16, "A throw has twice as long to find its way home.", "It isn't a part. I left a space for it anyway.", true),
    P(5, "everyone", "Everyone at Once", 9.4e16, "Every 64 teeth all your comets come home together.", "Lay every plate."),
    P(5, "oldice", "Old Ice", 3.4e17, "The last comet. It needs all seven lost worlds.", "Keep it cold. Don't look at it for too long."),
  };

  static KeyPart Ke(string id, string name, int cost, string line, string note, params string[] needs) => new KeyPart { id = id, name = name, cost = cost, line = line, note = note, needs = needs };
  public static readonly List<KeyPart> Keys = new List<KeyPart> {
    Ke("again", "Play It Again", 2, "Two comets of your last piece are already going round when you start.", "Hum the first bit. The rest comes back."),
    Ke("wire1", "Spare Wire", 1, "Start with 2 more wires.", "There is always some behind the radiator."),
    Ke("hands", "Warm Hands", 2, "Keep holding to keep throwing the same throw.", "Mittens, with the ends cut off."),
    Ke("swap", "Fair Swap", 3, "With no wire free, a better loop takes the worst one's wire.", "No hard feelings. It was never very good."),
    Ke("stories", "Good Stories", 2, "Lost comets pay ten times.", "It's all material."),
    Ke("again2", "Play It Again, Louder", 4, "Five comets of your last piece are already going round.", "Second verse.", "again"),
    Ke("wire2", "The Whole Reel", 4, "Start with 4 more wires.", "Forty yards. I said forty inches. Kept it.", "wire1"),
    Ke("memory", "Good Memory", 5, "Every cylinder on the shelf pays half as much again.", "I remember all of it. That's the trouble."),
    Ke("open", "Open House", 3, "Visitors come twice as often.", "The door sticks. Push."),
    Ke("night", "Night Shift", 3, "Time away counts up to 48 hours, not 12.", "It runs perfectly well without you. Don't take it personally."),
    Ke("again3", "Play It Again, All of It", 7, "Ten comets of your last piece are already going round.", "They know it by heart.", "again2"),
    Ke("tempo", "Faster Escapement", 6, "The whole machine runs a quarter faster.", "I took out a tooth. It hasn't noticed."),
  };

  public static readonly List<Mode> Modes = new List<Mode> {
    new Mode { id = "fair", name = "Fair Weather", line = "Major, five notes. Passes give half as much again.", scale = new[] { 0, 2, 4, 7, 9 }, root = Root, fromWind = 0 },
    new Mode { id = "harbour", name = "Harbour", line = "Dorian. Chords are stronger.", scale = new[] { 0, 2, 3, 5, 7, 9, 10 }, root = Root, fromWind = 1 },
    new Mode { id = "winter", name = "Winter", line = "Minor, five notes. Long loops pay more.", scale = new[] { 0, 3, 5, 7, 10 }, root = Root, fromWind = 1 },
    new Mode { id = "lantern", name = "Lantern", line = "Lydian. Loops in tune pay more.", scale = new[] { 0, 2, 4, 6, 7, 9, 11 }, root = Root, fromWind = 2 },
    new Mode { id = "road", name = "Old Road", line = "Hirajoshi. Visitors come more often and bring more.", scale = new[] { 0, 2, 3, 7, 8 }, root = Root, fromWind = 3 },
    new Mode { id = "morning", name = "Clear Morning", line = "Major. Homecomings pay half as much again.", scale = new[] { 0, 2, 4, 5, 7, 9, 11 }, root = Root, fromWind = 4 },
  };

  static World W(string id, string name, WorldKind kind, double teeth, double orbit, double radius, double mass, double phase, int degree, string voice, double gift) => new World { id = id, name = name, kind = kind, teeth = teeth, orbit = orbit > 0 ? orbit : kind == WorldKind.Sun || kind == WorldKind.Home ? 0 : K.Radius(teeth), radius = radius, mass = mass, phase = phase, degree = degree, voice = voice, gift = gift };
  /// mass is a fraction of the sun's. Moons and children: orbit is round their parent.
  public static readonly List<World> Worlds = new List<World> {
    W("sun", "The Sun", WorldKind.Sun, 1, 0, K.SunR, 1, 0, 0, "bell", 0), W("home", "Home", WorldKind.Home, 12, 0, K.HomeBody, 0, 0, 5, "celesta", 0),
    W("moon", "The Moon", WorldKind.Moon, 8, 2.9, .42, 0, .4, 12, "kalimba", 0),
    W("cinder", "Cinder", WorldKind.Inner, 6, 0, .55, .002, 1.1, 11, "kalimba", .5), W("verdigris", "Verdigris", WorldKind.Inner, 8, 0, .62, .003, 3.6, 8, "glass", .6), W("marl", "Marl", WorldKind.Inner, 18, 0, .9, .006, 5.2, 6, "glass", 1),
    W("bellows", "Old Bellows", WorldKind.Giant, 36, 0, 2.2, .045, 2.2, 0, "bell", 3),
    W("child_a", "Pip", WorldKind.Child, 6, 3.7, .36, 0, 0, 10, "kalimba", .5), W("child_b", "Dot", WorldKind.Child, 8, 4.5, .4, 0, 2, 12, "kalimba", .5), W("child_c", "Fidget", WorldKind.Child, 10, 5.3, .33, 0, 4, 13, "kalimba", .5), W("child_d", "The Quiet One", WorldKind.Child, 14, 6.1, .44, 0, 5.4, 14, "glass", .5),
    W("hush", "Hush", WorldKind.Giant, 60, 0, 1.8, .03, 4.4, 1, "bowl", 2), W("ember", "Ember", WorldKind.Giant, 48, 0, 1.7, .09, .3, 5, "choir", 5),
    W("lost_1", "Tuesday", WorldKind.Lost, 80, 0, .9, 0, 1.0, 3, "choir", 6), W("lost_2", "Little Brother", WorldKind.Lost, 90, 0, .7, 0, 3.3, 9, "choir", 6), W("lost_3", "The Garden", WorldKind.Lost, 100, 0, 1.1, 0, 5.6, 6, "choir", 7), W("lost_4", "Mostly Rain", WorldKind.Lost, 112, 0, 1.0, 0, .2, 2, "choir", 7),
    W("lost_5", "Dover", WorldKind.Lost, 128, 0, 1.2, 0, 2.5, 5, "choir", 8), W("lost_6", "The Good Chair", WorldKind.Lost, 144, 0, 1.0, 0, 4.7, 7, "choir", 8), W("lost_7", "Nine Years Old", WorldKind.Lost, 160, 0, .8, 0, 1.9, 10, "choir", 9),
  };

  static Story St(string id, string title, string text) => new Story { id = id, title = title, text = text };
  // a throw that went wrong. The id begins with what happened: sun, away, late, or the world that was hit ("child" for any of Bellows' moons)
  public static readonly List<Story> Stories = new List<Story> {
    St("sun1", "Straight In", "It did not slow down. You have to respect that."), St("sun2", "Warm", "Gone in a puff. The sun did not look up."), St("sun3", "The Short Version", "You threw it at the sun. The sun was where it always is."), St("sun4", "Kettle", "For a moment it was the brightest thing here. Then it was steam."), St("sun5", "A Good Likeness", "From the side it looked like a match being put out."), St("sun6", "No Forwarding Address", "It left its tail behind. The tail left later."),
    St("away1", "Wish You Were Here", "It is past the edge of the table and still going. It sent a card."), St("away2", "Out the Window", "The cat watched it go. The cat has told no one."), St("away3", "A Long Weekend", "It meant to turn round at the shops."), St("away4", "Neighbours", "Something on the next table has caught it. They are very pleased."), 
    St("late1", "Lost Property", "It went round and round and forgot what it came for."), St("late2", "Next Stop", "It fell asleep and missed Home. Then it missed Home again."), St("late3", "The Scenic One", "It is still out there, enjoying itself. We stopped waiting."), St("late4", "Any Minute Now", "The tea went cold. Then the pot. Then the kettle."),
    St("moon1", "Moonlighting", "It hit the Moon. The Moon has plenty of marks. This one is yours."), St("moon2", "Second Moon, Briefly", "It landed softly and stayed for a bit. Then there was a bang."),
    St("cinder1", "Overdone", "It landed on Cinder. It did not land for long."), St("cinder2", "Toast", "One side only. Then the other side."), St("verdigris1", "Good Copper", "A dent the size of a teapot. It will go green like the rest."), St("verdigris2", "Gong", "It rang for an hour. It was not a bad note."), St("marl1", "Splash", "Every boat on Marl went up and then down again."), St("marl2", "Rain Later", "Fell in the sea. Tomorrow it will be weather."),
    St("bellows1", "Swallowed", "Old Bellows took it whole and said nothing about it."), St("bellows2", "Heavy Going", "It got as far as the second layer of cloud. There are nine."), St("hush1", "Shh", "It hit Hush without a sound. That is rather the point of Hush."), St("hush2", "Snowed Under", "There is a hole in the ice. It is already closing."), St("ember1", "The Other One", "You missed the first sun. There is another."), St("ember2", "Spare Coal", "Ember needed something to be going on with."),
    St("child1", "Children, Please", "One of Bellows' children caught it in its mouth."),
  };

  static Guest G(string id, string name, string text) => new Guest { id = id, name = name, text = text };
  public static readonly List<Guest> Guests = new List<Guest> {
    G("teapot", "A Teapot", "Someone said it was out here. Nobody could prove it wasn't."), G("whale", "A Small Whale", "Going north. There is no north. It is not worried."), G("postbox", "A Postbox", "Still collecting. Next collection in eleven thousand years."),
    G("umbrella", "An Umbrella", "Left on a train. This is where they go."), G("kite", "A Kite", "The string is still attached. Nobody has pulled it yet."), G("piano", "A Piano", "It was meant to go up one flight of stairs. It still comes in on time."),
    G("train415", "The 4:15", "Running a little late. It apologises for any inconvenience."), G("bath", "A Bath", "Still warm. The duck is steering."), G("ring", "A Wedding Ring", "Down a plughole, then further. Somebody said not to worry about it."),
    G("swan", "A Clockwork Swan", "It thinks the comets are bread."), G("satellite", "A Lost Satellite", "It says beep. It has been waiting for someone to say it to."), G("balloon", "A Balloon", "No one aboard. There is a sandwich, half eaten."),
  };

  static LetterText Le(int act, string id, string text) => new LetterText { act = act, id = id, text = text };
  // Winifred's notes, each shown once when its moment comes. The id is the moment: a part's id, a lost world's id, or act2 to act5
  public static readonly List<LetterText> Letters = new List<LetterText> {
    Le(1, "welcome", "Whoever has the machine now: pull back, and let go. That's all it is. W. Pell"),
    Le(1, "firsthome", "There. It always comes back to where it was thrown from. I find that very moving, for a sum."),
    Le(1, "firstlost", "Everyone loses a few. Write down what happened and it's a story."),
    Le(1, "nowire", "No wire free, so it only came to say hello. Buy a wire and the next one can stay."),
    Le(1, "moon", "Took the Moon off the biscuit tin. The biscuits are now just out."),
    Le(1, "bell", "When I was nine there was a comet. It comes once in eleven thousand years. I was in the bath."),
    Le(1, "keyready", "The key is full. Wind it, and it will remember what you played. You start again, but the machine doesn't."),
    Le(1, "sale", "I have marked it down. It was only taking up room in the drawer."),
    Le(2, "act2", "The inner worlds are in the second tray. I heard about the comet from my brother, through the bathroom door."),
    Le(2, "tune", "Six against twelve. Two against three. Everything here gets on if you count it properly."),
    Le(2, "guest", "Something went by in the night. I have started a book for them to sign."),
    Le(2, "arm", "I made it an arm so that I could have my tea. It has very good manners."),
    Le(3, "act3", "The table is bigger than it looks. I had to take out the wall. Then the shed."),
    Le(3, "bellows", "Old Bellows is Father. Same shape, same silence. You always knew when he was in the room."),
    Le(3, "train", "One, then another, then another. My brother used to follow me about like that."),
    Le(3, "hush", "It isn't sad. It's just very quiet, and a long way out. I go there on Sundays."),
    Le(4, "act4", "I built all this to throw one back. So that somebody, some day, would have one to look at. I may not have mentioned that."),
    Le(4, "ember", "Two suns. You'd think it would be twice as easy to see."),
    Le(4, "chorus", "Seventy years, and I still run the bath and then stand at the window."),
    Le(5, "act5", "Turn the lamp down. You will hear better."),
    Le(5, "found1", "They were never lost. I put them out there, where I could hear them and not have to look at them."),
    Le(5, "lost_1", "It was a Tuesday. It would have been seen from the back step at ten past six."),
    Le(5, "lost_2", "He would have been eighty this spring. He'd have wanted a go of the lever."),
    Le(5, "lost_3", "Beans, mostly. And the one rose, which did as it liked."),
    Le(5, "lost_4", "We had a week by the sea. It is still one of the best weeks."),
    Le(5, "lost_5", "You can see France on a clear day. We never had a clear day. We went every year."),
    Le(5, "lost_6", "Nobody sat in it afterwards. Then the cat did, and that was that."),
    Le(5, "lost_7", "She is still in the bath. Somebody ought to go and tell her it's all right."),
    Le(5, "gather", "Let them all come in first. It would be rude to start without them."),
    Le(5, "last", "This one's for whoever is in the bath. Pull it right back."),
  };

  // look-ups
  static Dictionary<string, Part> pm; public static Part Part(string id) { if (pm == null) { var d = new Dictionary<string, Part>(); foreach (var p in Parts) d[p.id] = p; pm = d; } return id != null && pm.TryGetValue(id, out var r) ? r : null; }
  static Dictionary<string, KeyPart> km; public static KeyPart Key(string id) { if (km == null) { var d = new Dictionary<string, KeyPart>(); foreach (var p in Keys) d[p.id] = p; km = d; } return id != null && km.TryGetValue(id, out var r) ? r : null; }
  public static Mode Mode(string id) { foreach (var m in Modes) if (m.id == id) return m; return null; }
  public static World World(string id) { foreach (var m in Worlds) if (m.id == id) return m; return null; }
  public static Story Story(string id) { foreach (var m in Stories) if (m.id == id) return m; return null; }
  public static Guest Guest(string id) { foreach (var m in Guests) if (m.id == id) return m; return null; }
  public static LetterText Letter(string id) { foreach (var m in Letters) if (m.id == id) return m; return null; }
}
}
