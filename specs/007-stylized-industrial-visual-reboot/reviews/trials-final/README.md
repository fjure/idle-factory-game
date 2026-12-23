# Recognition trials on the finale look (T683, agent part)

Two rounds, 2026-12-22, by model agents. They are **not** a human rating; the owner's timed trial (SC-009) and the colour-vision trial (SC-008) are open.

| Round | Look | Silhouettes (SC-003, all must be right) | Materials (SC-005, need 8 of 10) |
|---|---|---|---|
| R1 (earlier) | first R1 look | see `../trials-r1.md` | 5 of 10, failed |
| 1 | commit `85615d75` (machines turned 208 degrees) | 12 of 12 | 8 of 10 |
| 2 | final turn of 152 degrees (this folder) | 12 of 12, all "sure" | 8 of 10 |

- Both misses of both rounds are the same case: steel **painted** teal is named "other: teal painted surface". That is what a player sees; the key counts it as steel, as the earlier trial did. No bare metal was mistaken for another metal.
- Weak spot: only 3 of the 10 material answers of round 2 are "sure". Dark iron and warm copper carry little texture at phone size.
- Limits: the regions of round 2 were chosen by the producer (two of each earlier surface). The agent of round 2 opened only the two task folders for the trial, but it had read code and documents of this feature before in a performance review; it reported this itself.
- SC-003 asks for 9 of 10 trials per type and SC-005 for all listed materials. These rounds had three tiles per type and one answering agent each, and concrete was never asked. They support the criteria; they do not fulfil them.
- After round 2 the bright steel was made cooler and the dark iron warmer (review D2). The materials were not asked again.
- `result.json` holds key and answers; it was added after the answers.
