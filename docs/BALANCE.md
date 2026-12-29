# Balance

Written by `tools/bot/run.sh play`: three kinds of player, three seeds each, playing the real rules without a screen. `tools/bot/run.sh tune` sets the prices: it plays the careful player against a rhythm (minutes between new things) and prices each part at what he has when it is due.

| Player | Seed | First homecoming | First purchase | Act II | Act III | Act IV | Act V | Last throw | Longest wait | Most wires | Most comets |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| careful | 1 | 7.5 s | 23 s | 0:13:44 | 0:54:45 | 1:24:59 | 1:33:41 | 1:49:18 | 4.4 min (wind 2 (winter, 4 turns, 179 pins, pay x2.95)) | 82 | 255 |
| careful | 2 | 6.8 s | 25 s | 0:12:25 | 0:56:31 | 1:24:41 | 2:23:25 | 2:38:10 | 11.8 min (wind 7 (morning, 10 turns, 360 pins, pay x3)) | 82 | 255 |
| careful | 3 | 6.5 s | 24 s | 0:13:29 | 0:53:35 | 2:04:58 | 2:46:53 | 3:03:59 | 12.2 min (Heavy Ice (1.30B)) | 82 | 254 |
| sloppy | 1 | 5.3 s | 15 s | 0:13:06 | 1:04:16 | 3:59:44 | 4:44:49 | 5:05:44 | 34.2 min (Hush (140M)) | 83 | 262 |
| sloppy | 2 | 7.8 s | 16 s | 0:12:42 | 1:26:40 | 2:43:22 | 3:11:01 | 3:32:12 | 13.2 min (The Rings (47.0M)) | 91 | 289 |
| sloppy | 3 | 3.0 s | 12 s | 0:12:42 | 0:59:59 | 2:45:17 | 3:21:16 | 3:38:09 | 14.5 min (The Rings (47.0M)) | 93 | 290 |
| idle | 1 | 5.3 s | 20 s | 0:10:20 | 0:30:50 | 1:21:20 | 1:44:42 | 2:01:32 | 2.8 days | 86 | 271 |
| idle | 2 | 7.8 s | 24 s | 0:10:20 | 0:30:50 | 1:21:20 | 1:51:50 | 2:12:43 | 3.3 days | 90 | 276 |
| idle | 3 | 3.0 s | 35 s | 0:10:20 | 0:30:50 | 1:11:20 | 1:33:28 | 1:51:05 | 2.5 days | 88 | 272 |

Times for the idle player are minutes at the table, not days.

## Targets

- ok: careful 1 reaches the ending
- **FAIL**: careful 1: first homecoming by 6 s
- ok: careful 1: first purchase by 30 s
- ok: careful 1: first winding at 11 to 14 min
- **FAIL**: careful 1: credits at 3 to 4 h
- **FAIL**: careful 1: something new at least every 4 min
- ok: careful 1: every run starts faster than the last
- ok: careful 2 reaches the ending
- **FAIL**: careful 2: first homecoming by 6 s
- ok: careful 2: first purchase by 30 s
- ok: careful 2: first winding at 11 to 14 min
- **FAIL**: careful 2: credits at 3 to 4 h
- **FAIL**: careful 2: something new at least every 4 min
- ok: careful 2: every run starts faster than the last
- ok: careful 3 reaches the ending
- ok: careful 3: first homecoming by 6 s
- ok: careful 3: first purchase by 30 s
- ok: careful 3: first winding at 11 to 14 min
- ok: careful 3: credits at 3 to 4 h
- **FAIL**: careful 3: something new at least every 4 min
- ok: careful 3: every run starts faster than the last
- ok: sloppy 1 reaches the ending
- ok: sloppy 1: credits within 6 h
- ok: sloppy 2 reaches the ending
- ok: sloppy 2: credits within 6 h
- ok: sloppy 3 reaches the ending
- ok: sloppy 3: credits within 6 h
- ok: idle 1 reaches the ending
- ok: idle 1: gets there in 3 days
- ok: idle 2 reaches the ending
- ok: idle 2: gets there in 3 days
- ok: idle 3 reaches the ending
- ok: idle 3: gets there in 3 days

## The careful player, seed 1

```
    0:00:23  +0.4 min  A Longer Arm (29)
    0:00:42  +0.3 min  Reading Glass (39)
    0:01:35  +0.9 min  The Moon (140)
    0:02:44  +1.2 min  Bigger Porch (270)
    0:04:08  +1.4 min  Brass Polish (520)
    0:05:16  +1.1 min  Click Wheel (1,000)
    0:06:58  +1.7 min  Two in the Hand (1,600)
    0:08:46  +1.8 min  Long Tails (1,900)
    0:11:05  +2.3 min  The Doorbell (3,500)
    0:13:24  +2.3 min  wind 1 (fair, 3 turns, 96 pins, pay x2.56)
    0:13:24  +0.0 min  key Play It Again
    0:13:24  +0.0 min  key Spare Wire
    0:13:44  +0.3 min  ACT 2
    0:14:31  +0.8 min  Cinder (3,400)
    0:17:21  +2.8 min  Verdigris (32.0K)
    0:20:55  +3.6 min  Tuning Fork (67.0K)
    0:23:58  +3.1 min  Marl (75.0K)
    0:27:05  +3.1 min  The Brass Arm (120K)
    0:31:20  +4.3 min  Loose Ice (240K)
    0:35:42  +4.4 min  wind 2 (winter, 4 turns, 179 pins, pay x2.95)
    0:35:42  +0.0 min  key The Whole Reel
    0:38:14  +2.5 min  Guest Book (430K)
    0:41:02  +2.8 min  Tomorrow Glass (1.10M)
    0:44:11  +3.2 min  A Much Longer Arm (1.30M)
    0:47:38  +3.4 min  Skipping Stone (1.70M)
    0:51:02  +3.4 min  Felt Hammer (1.90M)
    0:54:25  +3.4 min  wind 3 (winter, 5 turns, 257 pins, pay x3)
    0:54:25  +0.0 min  key Good Memory
    0:54:45  +0.3 min  ACT 3
    0:55:31  +0.8 min  Old Bellows (2.20M)
    0:58:18  +2.8 min  The Rings (47.0M)
    1:01:00  +2.7 min  Round in Three (75.0M)
    1:04:12  +3.2 min  Scenic Route (84.0M)
    1:06:38  +2.4 min  Doormat (100M)
    1:10:18  +3.7 min  Hush (140M)
    1:12:47  +2.5 min  wind 4 (lantern, 6 turns, 279 pins, pay x3)
    1:12:47  +0.0 min  key Faster Escapement
    1:14:15  +1.5 min  The Second Arm (230M)
    1:16:53  +2.6 min  Bellows' Children (1.00B)
    1:19:08  +2.2 min  Heavy Ice (1.30B)
    1:21:06  +2.0 min  Better Polish (1.50B)
    1:23:22  +2.3 min  The Long Way (7.60B)
    1:24:39  +1.3 min  wind 5 (morning, 7 turns, 360 pins, pay x3)
    1:24:39  +0.0 min  key Play It Again, Louder
    1:24:39  +0.0 min  key Fair Swap
    1:24:59  +0.3 min  ACT 4
    1:25:38  +0.6 min  Ember (5.20B)
    1:27:19  +1.7 min  All the Arm There Is (89.0B)
    1:28:16  +1.0 min  The Burning Lens (99.0B)
    1:29:33  +1.3 min  Figure of Eight (140B)
    1:30:21  +0.8 min  The Whole Way Round (200B)
    1:31:00  +0.6 min  wind 6 (lantern, 8 turns, 360 pins, pay x3)
    1:31:00  +0.0 min  key Warm Hands
    1:31:00  +0.0 min  key Open House
    1:31:00  +0.0 min  key Good Stories
    1:31:59  +1.0 min  Away (350B)
    1:31:59  +0.0 min  Split Ice (1.20T)
    1:31:59  +0.0 min  The Good Polish (1.50T)
    1:32:37  +0.6 min  Chorus (14.0T)
    1:33:21  +0.7 min  wind 7 (morning, 10 turns, 360 pins, pay x3)
    1:33:21  +0.0 min  key Play It Again, All of It
    1:33:21  +0.0 min  key Night Shift
    1:33:41  +0.3 min  ACT 5
    1:35:10  +1.5 min  Ear Trumpet (130T)
    1:35:36  +0.4 min  found Tuesday
    1:37:08  +1.5 min  Echo (190T)
    1:38:14  +1.1 min  found Little Brother
    1:39:11  +1.0 min  found Dover
    1:39:39  +0.5 min  found The Garden
    1:39:47  +0.1 min  found Mostly Rain
    1:40:23  +0.6 min  Lamp Comet (900T)
    1:42:44  +2.4 min  found The Good Chair
    1:43:17  +0.6 min  Patience (2.00Qa)
    1:45:53  +2.6 min  found Nine Years Old
    1:46:25  +0.5 min  Everyone at Once (4.50Qa)
    1:48:25  +2.0 min  Old Ice (20.0Qa)
    1:49:18  +0.9 min  THE LAST THROW
```

- wind 1: 54 a second after 30 s, the last run had 1.6
- wind 2: 988 a second after 30 s, the last run had 54
- wind 3: 13.6K a second after 30 s, the last run had 988
- wind 4: 957K a second after 30 s, the last run had 13.6K
- wind 5: 120M a second after 30 s, the last run had 957K
- wind 6: 1.75B a second after 30 s, the last run had 120M
- wind 7: 133B a second after 30 s, the last run had 1.75B
