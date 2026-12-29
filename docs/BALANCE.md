# Balance

Written by `tools/bot/run.sh play`: three kinds of player, three seeds each, playing the real rules without a screen. `tools/bot/run.sh tune` sets the prices: six careful players play, every wait is held against a rhythm (minutes between new things), prices move towards it, and again.

| Player | Seed | First homecoming | First purchase | Act II | Act III | Act IV | Act V | Last throw | Longest wait | Most wires | Most comets |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| careful | 1 | 5.5 s | 22 s | 0:14:12 | 0:55:41 | 1:32:36 | 2:06:12 | 2:36:08 | 7.0 min (Split Ice (152B, marked down from 700B)) | 83 | 259 |
| careful | 2 | 5.5 s | 25 s | 0:13:49 | 0:53:50 | 1:42:07 | 2:10:02 | 2:34:31 | 8.7 min (Old Ice (27.3Qa, marked down from 36.0Qa)) | 83 | 258 |
| careful | 3 | 5.5 s | 22 s | 0:14:03 | 0:54:24 | 1:28:53 | 1:44:16 | 2:06:10 | 8.3 min (Old Ice (31.3Qa, marked down from 36.0Qa)) | 83 | 258 |
| sloppy | 1 | 5.3 s | 15 s | 0:13:22 | 1:01:42 | 2:23:17 | 3:29:21 | 4:19:26 | 9.8 min (Bellows' Children (40.3M, marked down from 850M)) | 85 | 267 |
| sloppy | 2 | 7.8 s | 16 s | 0:13:43 | 0:55:32 | 2:24:46 | 3:23:52 | 3:51:25 | 9.8 min (Bellows' Children (40.3M, marked down from 850M)) | 84 | 265 |
| sloppy | 3 | 3.0 s | 12 s | 0:15:27 | 0:53:51 | 1:56:56 | 2:10:17 | 2:28:24 | 7.0 min (The Rings (10.0M, marked down from 46.0M)) | 84 | 269 |
| idle | 1 | 5.5 s | 21 s | 0:10:35 | 0:29:10 | 1:12:35 | 1:41:40 | 1:57:13 | 2.8 days | 89 | 276 |
| idle | 2 | 8.0 s | 24 s | 0:10:35 | 0:30:10 | 1:22:35 | 1:56:42 | 2:35:45 | 3.8 days | 96 | 295 |
| idle | 3 | 3.0 s | 36 s | 0:10:35 | 0:28:55 | 1:02:35 | 1:28:06 | 1:53:16 | 2.5 days | 85 | 263 |

Times for the idle player are minutes at the table, not days.

## Targets

- ok: careful 1 reaches the ending
- ok: careful 1: first homecoming by 6 s
- ok: careful 1: first purchase by 30 s
- ok: careful 1: first winding at 11 to 14 min
- **FAIL**: careful 1: credits at about 3 to 4 h
- **FAIL**: careful 1: something new at least every 5 min
- ok: careful 1: every run starts faster than the last
- ok: careful 2 reaches the ending
- ok: careful 2: first homecoming by 6 s
- ok: careful 2: first purchase by 30 s
- ok: careful 2: first winding at 11 to 14 min
- **FAIL**: careful 2: credits at about 3 to 4 h
- **FAIL**: careful 2: something new at least every 5 min
- ok: careful 2: every run starts faster than the last
- ok: careful 3 reaches the ending
- ok: careful 3: first homecoming by 6 s
- ok: careful 3: first purchase by 30 s
- ok: careful 3: first winding at 11 to 14 min
- **FAIL**: careful 3: credits at about 3 to 4 h
- **FAIL**: careful 3: something new at least every 5 min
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
- ok: idle 2: gets there in 4 days
- ok: idle 3 reaches the ending
- ok: idle 3: gets there in 3 days

## The careful player, seed 1

```
    0:00:22  +0.4 min  A Longer Arm (26)
    0:00:49  +0.5 min  Reading Glass (58)
    0:01:40  +0.9 min  The Moon (110)
    0:03:02  +1.4 min  Bigger Porch (390)
    0:04:31  +1.5 min  Brass Polish (510)
    0:06:15  +1.7 min  Click Wheel (1,700)
    0:08:11  +1.9 min  Two in the Hand (2,000)
    0:09:34  +1.4 min  Long Tails (2,100)
    0:10:59  +1.4 min  The Doorbell (2,400)
    0:13:27  +2.5 min  wind 1 (fair, 3 turns, 83 pins, pay x2.53)
    0:13:27  +0.0 min  key Play It Again
    0:13:27  +0.0 min  key Spare Wire
    0:14:12  +0.8 min  ACT 2
    0:14:37  +0.4 min  Cinder (760)
    0:17:03  +2.4 min  Verdigris (27.0K)
    0:19:31  +2.5 min  Tuning Fork (49.0K)
    0:21:45  +2.2 min  Marl (70.0K)
    0:24:59  +3.2 min  The Brass Arm (110K)
    0:29:59  +5.0 min  Loose Ice (132K, marked down from 200K)
    0:35:14  +5.3 min  wind 2 (winter, 4 turns, 155 pins, pay x2.89)
    0:35:14  +0.0 min  key The Whole Reel
    0:38:04  +2.8 min  Guest Book (420K)
    0:40:44  +2.7 min  Tomorrow Glass (1.10M)
    0:43:58  +3.2 min  A Much Longer Arm (1.60M)
    0:48:24  +4.4 min  Skipping Stone (2.10M)
    0:51:53  +3.5 min  Felt Hammer (2.20M)
    0:54:56  +3.0 min  wind 3 (winter, 5 turns, 203 pins, pay x3)
    0:54:56  +0.0 min  key Good Memory
    0:55:41  +0.8 min  ACT 3
    0:56:01  +0.3 min  Old Bellows (470K)
    1:00:01  +4.0 min  The Rings (46.0M)
    1:04:14  +4.2 min  Round in Three (82.0M)
    1:08:44  +4.5 min  Scenic Route (78.3M, marked down from 90.0M)
    1:12:13  +3.5 min  Doormat (120M)
    1:16:43  +4.5 min  Hush (113M, marked down from 130M)
    1:22:02  +5.3 min  The Second Arm (126M, marked down from 220M)
    1:22:22  +0.3 min  wind 4 (lantern, 6 turns, 320 pins, pay x3)
    1:22:22  +0.0 min  key Faster Escapement
    1:25:46  +3.4 min  Bellows' Children (850M)
    1:27:55  +2.2 min  Heavy Ice (910M)
    1:29:00  +1.1 min  Better Polish (990M)
    1:31:07  +2.1 min  The Long Way (6.90B)
    1:31:51  +0.7 min  wind 5 (morning, 7 turns, 360 pins, pay x3)
    1:31:51  +0.0 min  key Play It Again, Louder
    1:31:51  +0.0 min  key Fair Swap
    1:32:36  +0.8 min  ACT 4
    1:32:45  +0.2 min  Ember (350M)
    1:33:32  +0.8 min  All the Arm There Is (10.0B)
    1:34:25  +0.9 min  The Burning Lens (16.0B)
    1:37:21  +2.9 min  Figure of Eight (51.0B)
    1:40:07  +2.8 min  The Whole Way Round (67.0B)
    1:45:37  +5.5 min  Away (90.0B, marked down from 180B)
    1:52:37  +7.0 min  Split Ice (152B, marked down from 700B)
    1:53:52  +1.3 min  wind 6 (lantern, 8 turns, 360 pins, pay x3)
    1:53:52  +0.0 min  key Warm Hands
    1:53:52  +0.0 min  key Open House
    1:53:52  +0.0 min  key Good Stories
    1:59:17  +5.4 min  The Good Polish (731B, marked down from 840B)
    2:00:52  +1.6 min  Chorus (3.40T)
    2:05:27  +4.6 min  wind 7 (morning, 10 turns, 360 pins, pay x3)
    2:05:27  +0.0 min  key Play It Again, All of It
    2:05:27  +0.0 min  key Night Shift
    2:06:12  +0.8 min  ACT 5
    2:06:30  +0.3 min  found Tuesday
    2:07:33  +1.0 min  Ear Trumpet (36.0T)
    2:07:50  +0.3 min  found Little Brother
    2:09:38  +1.8 min  found The Garden
    2:12:47  +3.2 min  Echo (230T)
    2:14:03  +1.3 min  found Mostly Rain
    2:14:35  +0.5 min  found Dover
    2:18:07  +3.5 min  Lamp Comet (1.70Qa)
    2:19:48  +1.7 min  found The Good Chair
    2:22:40  +2.9 min  Patience (3.90Qa)
    2:23:56  +1.3 min  found Nine Years Old
    2:29:07  +5.2 min  Everyone at Once (8.70Qa)
    2:35:14  +6.1 min  Old Ice (36.0Qa)
    2:36:08  +0.9 min  THE LAST THROW
```

- wind 1: 52 a second after 30 s, the last run had 1.6
- wind 2: 1,216 a second after 30 s, the last run had 52
- wind 3: 15.0K a second after 30 s, the last run had 1,216
- wind 4: 420K a second after 30 s, the last run had 15.0K
- wind 5: 38.0M a second after 30 s, the last run had 420K
- wind 6: 419M a second after 30 s, the last run had 38.0M
- wind 7: 69.8B a second after 30 s, the last run had 419M
