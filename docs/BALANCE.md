# Balance

Written by `tools/bot/run.sh play`: three kinds of player, three seeds each, playing the real rules without a screen. `tools/bot/run.sh tune` sets the prices: six careful players play, every wait is held against a rhythm (minutes between new things), prices move towards it, and again. When nothing new has happened for four minutes the next part is marked down until somebody takes it, so an unlucky or careless player is never left waiting.

| Player | Seed | First homecoming | First purchase | Act II | Act III | Act IV | Act V | Last throw | Longest wait | Most wires | Most comets | Bought marked down |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| careful | 1 | 5.5 s | 21 s | 0:12:45 | 0:57:06 | 1:45:24 | 2:21:19 | 2:38:08 | 5.3 min (The Second Arm (57.3M, marked down from 420M)) | 80 | 255 | 12 |
| careful | 2 | 5.5 s | 22 s | 0:12:22 | 0:59:13 | 1:43:04 | 2:27:19 | 3:01:03 | 5.3 min (Away (136B, marked down from 1.00T)) | 80 | 249 | 16 |
| careful | 3 | 5.5 s | 22 s | 0:13:02 | 0:59:30 | 1:58:01 | 2:52:23 | 3:24:59 | 5.5 min (The Second Arm (28.1M, marked down from 420M)) | 80 | 248 | 27 |
| sloppy | 1 | 5.3 s | 15 s | 0:12:39 | 0:47:21 | 1:55:14 | 2:53:54 | 3:34:09 | 10.8 min (found Nine Years Old) | 86 | 270 | 28 |
| sloppy | 2 | 7.8 s | 16 s | 0:12:20 | 0:58:47 | 2:09:42 | 3:06:25 | 3:25:34 | 6.3 min (wind 5 (morning, 7 turns, 360 pins, pay x3)) | 83 | 261 | 26 |
| sloppy | 3 | 3.0 s | 12 s | 0:13:10 | 0:56:07 | 2:08:28 | 3:12:46 | 3:32:38 | 6.5 min (wind 5 (road, 8 turns, 360 pins, pay x3)) | 92 | 281 | 25 |
| idle | 1 | 5.5 s | 21 s | 0:10:35 | 0:31:35 | 1:17:36 | 1:53:35 | 2:29:53 | 3.5 days | 92 | 290 | 15 |
| idle | 2 | 8.0 s | 24 s | 0:10:35 | 0:31:35 | 1:22:35 | 1:53:35 | 2:15:00 | 3.3 days | 96 | 295 | 17 |
| idle | 3 | 3.0 s | 36 s | 0:10:35 | 0:26:55 | 1:12:11 | 1:43:35 | 2:05:18 | 3.0 days | 91 | 276 | 16 |

Times for the idle player are minutes at the table, not days.

## Targets

- ok: careful 1 reaches the ending
- ok: careful 1: first homecoming by 6 s
- ok: careful 1: first purchase by 30 s
- ok: careful 1: first winding at 11 to 14 min
- ok: careful 1: credits at 2:38:08
- ok: careful 1: something new at least every 5 min or so (5.3)
- ok: careful 1: every run starts faster than the last
- ok: careful 2 reaches the ending
- ok: careful 2: first homecoming by 6 s
- ok: careful 2: first purchase by 30 s
- ok: careful 2: first winding at 11 to 14 min
- ok: careful 2: credits at 3:01:03
- ok: careful 2: something new at least every 5 min or so (5.3)
- ok: careful 2: every run starts faster than the last
- ok: careful 3 reaches the ending
- ok: careful 3: first homecoming by 6 s
- ok: careful 3: first purchase by 30 s
- ok: careful 3: first winding at 11 to 14 min
- ok: careful 3: credits at 3:24:59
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
- ok: idle 2: gets there in 3 days
- ok: idle 3 reaches the ending
- ok: idle 3: gets there in 3 days
- ok: the middle careful player needs 3:01:03, the luckiest 2:38:08. He throws every five seconds, buys the moment he can, and never reads, looks or stops for tea, so a person should take rather longer

## The careful player, seed 1

```
    0:00:21  +0.4 min  A Longer Arm (25)
    0:00:49  +0.5 min  Reading Glass (60)
    0:01:40  +0.9 min  The Moon (110)
    0:02:34  +0.9 min  Bigger Porch (260)
    0:04:04  +1.5 min  Brass Polish (480)
    0:05:09  +1.1 min  Click Wheel (990)
    0:06:29  +1.3 min  Two in the Hand (1,400)
    0:08:18  +1.8 min  Long Tails (2,000)
    0:09:37  +1.3 min  The Doorbell (2,200)
    0:12:00  +2.4 min  wind 1 (fair, 3 turns, 88 pins, pay x2.54)
    0:12:00  +0.0 min  key Play It Again
    0:12:00  +0.0 min  key Spare Wire
    0:12:45  +0.8 min  ACT 2
    0:14:37  +1.9 min  Cinder (13.0K)
    0:18:36  +4.0 min  Verdigris (48.0K)
    0:22:51  +4.3 min  Tuning Fork (62.0K, marked down from 75.0K)
    0:25:02  +2.2 min  Marl (84.0K)
    0:29:17  +4.2 min  The Brass Arm (150K)
    0:33:31  +4.2 min  Loose Ice (200K)
    0:35:43  +2.2 min  wind 2 (winter, 4 turns, 156 pins, pay x2.89)
    0:35:43  +0.0 min  key The Whole Reel
    0:38:48  +3.1 min  Guest Book (340K)
    0:41:50  +3.0 min  Tomorrow Glass (1.10M)
    0:46:05  +4.3 min  A Much Longer Arm (1.57M, marked down from 1.90M)
    0:49:37  +3.5 min  Skipping Stone (2.00M)
    0:53:26  +3.8 min  Felt Hammer (2.20M)
    0:56:21  +2.9 min  wind 3 (winter, 5 turns, 218 pins, pay x3)
    0:56:21  +0.0 min  key Good Memory
    0:57:06  +0.8 min  ACT 3
    0:59:01  +1.9 min  Old Bellows (9.20M)
    1:03:16  +4.3 min  The Rings (51.2M, marked down from 62.0M)
    1:07:31  +4.3 min  Round in Three (79.3M, marked down from 96.0M)
    1:11:46  +4.3 min  Scenic Route (82.6M, marked down from 100M)
    1:16:16  +4.5 min  Doormat (105M, marked down from 170M)
    1:20:31  +4.3 min  Hush (149M, marked down from 180M)
    1:25:46  +5.3 min  The Second Arm (57.3M, marked down from 420M)
    1:28:26  +2.7 min  wind 4 (lantern, 6 turns, 360 pins, pay x3)
    1:28:26  +0.0 min  key Faster Escapement
    1:32:29  +4.0 min  Bellows' Children (700M)
    1:36:44  +4.3 min  Heavy Ice (1.32B, marked down from 1.60B)
    1:40:08  +3.4 min  Better Polish (2.50B)
    1:42:19  +2.2 min  The Long Way (9.00B)
    1:44:38  +2.3 min  wind 5 (morning, 7 turns, 360 pins, pay x3)
    1:44:38  +0.0 min  key Play It Again, Louder
    1:44:38  +0.0 min  key Fair Swap
    1:45:24  +0.8 min  ACT 4
    1:46:41  +1.3 min  Ember (22.0B)
    1:50:41  +4.0 min  All the Arm There Is (120B)
    1:52:55  +2.2 min  The Burning Lens (120B)
    1:57:25  +4.5 min  Figure of Eight (197B, marked down from 320B)
    1:58:57  +1.5 min  The Whole Way Round (350B)
    2:03:27  +4.5 min  Away (616B, marked down from 1.00T)
    2:07:42  +4.3 min  Split Ice (826B, marked down from 1.00T)
    2:10:31  +2.8 min  wind 6 (lantern, 8 turns, 360 pins, pay x3)
    2:10:31  +0.0 min  key Warm Hands
    2:10:31  +0.0 min  key Open House
    2:10:31  +0.0 min  key Good Stories
    2:13:04  +2.6 min  The Good Polish (1.00T)
    2:16:49  +3.8 min  Chorus (13.0T)
    2:20:34  +3.7 min  wind 7 (morning, 10 turns, 360 pins, pay x3)
    2:20:34  +0.0 min  key Play It Again, All of It
    2:20:34  +0.0 min  key Night Shift
    2:21:19  +0.8 min  ACT 5
    2:22:55  +1.6 min  Ear Trumpet (220T)
    2:23:07  +0.2 min  found Tuesday
    2:23:28  +0.3 min  found Little Brother
    2:24:43  +1.3 min  Echo (680T)
    2:25:53  +1.2 min  found The Garden
    2:27:14  +1.3 min  found Mostly Rain
    2:27:38  +0.4 min  found Dover
    2:28:17  +0.7 min  Lamp Comet (1.50Qa)
    2:29:20  +1.1 min  found The Good Chair
    2:32:50  +3.5 min  Patience (3.90Qa)
    2:33:57  +1.1 min  found Nine Years Old
    2:35:51  +1.9 min  Everyone at Once (5.50Qa)
    2:37:19  +1.5 min  Old Ice (12.0Qa)
    2:38:08  +0.8 min  THE LAST THROW
```

- wind 1: 62 a second after 30 s, the last run had 1.6
- wind 2: 767 a second after 30 s, the last run had 62
- wind 3: 15.7K a second after 30 s, the last run had 767
- wind 4: 702K a second after 30 s, the last run had 15.7K
- wind 5: 192M a second after 30 s, the last run had 702K
- wind 6: 1.01B a second after 30 s, the last run had 192M
- wind 7: 127B a second after 30 s, the last run had 1.01B
