# Balance

Written by `tools/bot/run.sh play`: three kinds of player, three seeds each, playing the real rules without a screen. `tools/bot/run.sh tune` sets the prices: six careful players play, every wait is held against a rhythm (minutes between new things), prices move towards it, and again. When nothing new has happened for four minutes the next part is marked down until somebody takes it, so an unlucky or careless player is never left waiting.

| Player | Seed | First homecoming | First purchase | Act II | Act III | Act IV | Act V | Last throw | Longest wait | Most wires | Most comets | Bought marked down |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| careful | 1 | 5.5 s | 21 s | 0:13:11 | 0:57:36 | 1:35:53 | 2:13:35 | 2:37:31 | 4.5 min (Split Ice (30.2T, marked down from 49.0T)) | 88 | 284 | 5 |
| careful | 2 | 5.5 s | 22 s | 0:13:20 | 0:57:31 | 1:49:38 | 2:26:33 | 2:56:36 | 5.3 min (The Second Arm (136M, marked down from 1.00B)) | 88 | 285 | 15 |
| careful | 3 | 5.5 s | 22 s | 0:13:28 | 0:57:47 | 1:53:16 | 2:31:26 | 2:53:16 | 5.5 min (The Second Arm (67.0M, marked down from 1.00B)) | 88 | 280 | 11 |
| sloppy | 1 | 5.3 s | 15 s | 0:13:24 | 0:54:10 | 2:08:51 | 3:12:27 | 3:47:19 | 6.5 min (Heavy Ice (4.70M, marked down from 3.40B)) | 93 | 307 | 30 |
| sloppy | 2 | 7.8 s | 16 s | 0:12:42 | 1:04:00 | 2:07:44 | 3:13:53 | 3:49:45 | 6.7 min (The Good Polish (71.8B, marked down from 52.0T)) | 93 | 312 | 33 |
| sloppy | 3 | 3.0 s | 12 s | 0:13:27 | 1:02:53 | 2:16:50 | 3:19:59 | 3:57:52 | 6.5 min (Better Polish (8.15M, marked down from 5.90B)) | 88 | 285 | 32 |
| idle | 1 | 5.5 s | 21 s | 0:10:35 | 0:31:35 | 1:22:35 | 2:03:35 | 2:28:53 | 3.5 days | 90 | 292 | 17 |
| idle | 2 | 8.0 s | 24 s | 0:10:35 | 0:27:22 | 1:27:20 | 2:12:25 | 2:34:41 | 3.8 days | 87 | 274 | 16 |
| idle | 3 | 3.0 s | 36 s | 0:10:35 | 0:26:55 | 1:12:06 | 1:43:35 | 2:04:30 | 3.0 days | 87 | 270 | 16 |

Times for the idle player are minutes at the table, not days.

## Targets

- ok: careful 1 reaches the ending
- ok: careful 1: first homecoming by 6 s
- ok: careful 1: first purchase by 30 s
- ok: careful 1: first winding at 11 to 14 min
- ok: careful 1: credits at 2:37:31
- ok: careful 1: something new at least every 5 min or so (4.5)
- ok: careful 1: every run starts faster than the last
- ok: careful 2 reaches the ending
- ok: careful 2: first homecoming by 6 s
- ok: careful 2: first purchase by 30 s
- ok: careful 2: first winding at 11 to 14 min
- ok: careful 2: credits at 2:56:36
- ok: careful 2: something new at least every 5 min or so (5.3)
- ok: careful 2: every run starts faster than the last
- ok: careful 3 reaches the ending
- ok: careful 3: first homecoming by 6 s
- ok: careful 3: first purchase by 30 s
- ok: careful 3: first winding at 11 to 14 min
- ok: careful 3: credits at 2:53:16
- ok: careful 3: something new at least every 5 min or so (5.5)
- ok: careful 3: every run starts faster than the last
- ok: sloppy 1 reaches the ending
- ok: sloppy 1: credits within 6 h
- ok: sloppy 1: something new at least every 15 min
- ok: sloppy 2 reaches the ending
- ok: sloppy 2: credits within 6 h
- ok: sloppy 2: something new at least every 15 min
- ok: sloppy 3 reaches the ending
- ok: sloppy 3: credits within 6 h
- ok: sloppy 3: something new at least every 15 min
- ok: idle 1 reaches the ending
- ok: idle 1: gets there in 4 days
- ok: idle 2 reaches the ending
- ok: idle 2: gets there in 4 days
- ok: idle 3 reaches the ending
- ok: idle 3: gets there in 3 days
- ok: the middle careful player needs 2:53:16, the luckiest 2:37:31. He throws every five seconds, buys the moment he can, and never reads, looks or stops for tea, so a person should take rather longer

## The careful player, seed 1

```
    0:00:21  +0.4 min  A Longer Arm (25)
    0:00:49  +0.5 min  Reading Glass (60)
    0:01:40  +0.9 min  The Moon (110)
    0:02:34  +0.9 min  Bigger Porch (260)
    0:04:04  +1.5 min  Brass Polish (480)
    0:05:07  +1.1 min  Click Wheel (900)
    0:06:35  +1.5 min  Two in the Hand (1,700)
    0:08:10  +1.6 min  Long Tails (1,800)
    0:09:39  +1.5 min  The Doorbell (2,600)
    0:12:25  +2.8 min  wind 1 (fair, 3 turns, 88 pins, pay x2.54)
    0:12:25  +0.0 min  key Play It Again
    0:12:25  +0.0 min  key Spare Wire
    0:13:11  +0.8 min  ACT 2
    0:15:13  +2.0 min  Cinder (12.0K)
    0:19:17  +4.1 min  Verdigris (47.0K)
    0:21:53  +2.6 min  Tuning Fork (66.0K)
    0:24:47  +2.9 min  Marl (92.0K)
    0:28:06  +3.3 min  The Brass Arm (150K)
    0:32:21  +4.3 min  Loose Ice (157K, marked down from 190K)
    0:34:53  +2.5 min  wind 2 (winter, 4 turns, 173 pins, pay x2.93)
    0:34:53  +0.0 min  key The Whole Reel
    0:39:03  +4.2 min  Guest Book (720K)
    0:41:16  +2.2 min  Tomorrow Glass (1.20M)
    0:45:28  +4.2 min  A Much Longer Arm (1.90M)
    0:49:43  +4.3 min  Skipping Stone (1.65M, marked down from 2.00M)
    0:53:21  +3.6 min  Felt Hammer (2.10M)
    0:56:51  +3.5 min  wind 3 (winter, 5 turns, 174 pins, pay x2.94)
    0:56:51  +0.0 min  key Good Memory
    0:57:36  +0.8 min  ACT 3
    0:59:33  +2.0 min  Old Bellows (9.80M)
    1:02:51  +3.3 min  The Rings (81.0M)
    1:05:55  +3.1 min  Round in Three (100M)
    1:08:59  +3.1 min  Scenic Route (110M)
    1:11:34  +2.6 min  Doormat (180M)
    1:13:11  +1.6 min  Hush (190M)
    1:17:02  +3.9 min  wind 4 (lantern, 6 turns, 294 pins, pay x3)
    1:17:02  +0.0 min  key Faster Escapement
    1:20:53  +3.8 min  The Second Arm (1.00B)
    1:22:46  +1.9 min  Bellows' Children (2.10B)
    1:25:52  +3.1 min  Heavy Ice (3.40B)
    1:29:25  +3.6 min  Better Polish (5.90B)
    1:32:10  +2.7 min  The Long Way (29.0B)
    1:35:08  +3.0 min  wind 5 (morning, 7 turns, 360 pins, pay x3)
    1:35:08  +0.0 min  key Play It Again, Louder
    1:35:08  +0.0 min  key Fair Swap
    1:35:53  +0.8 min  ACT 4
    1:37:21  +1.5 min  Ember (110B)
    1:40:11  +2.8 min  All the Arm There Is (1.00T)
    1:44:26  +4.3 min  The Burning Lens (1.57T, marked down from 1.90T)
    1:46:51  +2.4 min  Figure of Eight (2.00T)
    1:47:51  +1.0 min  wind 6 (lantern, 8 turns, 360 pins, pay x3)
    1:47:51  +0.0 min  key Warm Hands
    1:47:51  +0.0 min  key Open House
    1:47:51  +0.0 min  key Good Stories
    1:52:42  +4.9 min  The Whole Way Round (22.0T)
    1:56:27  +3.8 min  Away (32.0T)
    2:00:57  +4.5 min  Split Ice (30.2T, marked down from 49.0T)
    2:04:13  +3.3 min  The Good Polish (52.0T)
    2:08:30  +4.3 min  Chorus (355T, marked down from 430T)
    2:12:50  +4.3 min  wind 7 (morning, 10 turns, 360 pins, pay x3)
    2:12:50  +0.0 min  key Play It Again, All of It
    2:12:50  +0.0 min  key Night Shift
    2:13:35  +0.8 min  ACT 5
    2:14:22  +0.8 min  found Tuesday
    2:14:43  +0.4 min  found Little Brother
    2:16:34  +1.9 min  Ear Trumpet (2.40Qa)
    2:17:16  +0.7 min  found The Garden
    2:20:39  +3.4 min  Echo (9.00Qa)
    2:21:49  +1.2 min  found Dover
    2:22:06  +0.3 min  found Mostly Rain
    2:24:24  +2.3 min  Lamp Comet (30.0Qa)
    2:24:44  +0.3 min  found The Good Chair
    2:28:37  +3.9 min  Patience (54.0Qa)
    2:29:05  +0.5 min  found Nine Years Old
    2:32:47  +3.7 min  Everyone at Once (94.0Qa)
    2:36:36  +3.8 min  Old Ice (340Qa)
    2:37:31  +0.9 min  THE LAST THROW
```

- wind 1: 50 a second after 30 s, the last run had 1.6
- wind 2: 551 a second after 30 s, the last run had 50
- wind 3: 12.3K a second after 30 s, the last run had 551
- wind 4: 801K a second after 30 s, the last run had 12.3K
- wind 5: 89.6M a second after 30 s, the last run had 801K
- wind 6: 713M a second after 30 s, the last run had 89.6M
- wind 7: 144B a second after 30 s, the last run had 713M
