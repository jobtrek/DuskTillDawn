# Dawn to Dusk: game v1

The first playable version. It takes the ideas from [ideas/](ideas/) and cuts them down to what we can build and playtest first. Everything not listed here is in [section 11: parked](#11-parked-ideas-not-in-v1).

All numbers are **starting values**. Put them in data files and tune them in Friday playtests.

---

## 1. Pitch

You are the only sysadmin on the night shift. Servers run on solar power. Things break, some by accident, some because someone is attacking you. Keep the company alive until 08:00.

**v1 = single player, 3 floors, 5 nights, 8 incidents, one upgrade shop, a server room that grows.**

## 2. Pillars

Every v1 feature must support at least one. If it doesn't, it waits.

1. **Pressure, not panic.** Always slightly too much to handle, never unfair.
2. **Real incidents, simplified.** Each incident maps to something that really happened.
3. **Everything is connected.** Fixing the root cause beats fixing symptoms.

## 3. The three loops

| Loop | Scale | What happens |
|---|---|---|
| **Core** | ~1 minute | Alert → diagnose on the computer → walk to the right floor → fix |
| **Night** | ~10 min | Survive from 20:00 to 08:00 (in-game) with the SLA above zero |
| **Meta** | across nights | Points → shop upgrades → harder next night |

## 4. The building

| Floor | What is there | What the player does here |
|---|---|---|
| **Roof** | Solar panels, radio antenna | Clean or repair panels, realign antenna |
| **Control room** | Main computer (dashboard, mail) | Diagnose, change settings, read warnings |
| **Basement** | Servers, cooling, cables | Fight fires, swap drives, replug cables |

- The player is one character walking in isometric voxel view. The whole building is always on screen, in a cut-away view.
- Moving between floors takes **8 seconds** (stairs). While you are away, the dashboard keeps running and incidents keep coming. This is the main pressure.
- The **Dock** stands in the yard north of the building. The player leaves through the Basement door and walks there: about **6 seconds** one way (3 when running). Incidents keep coming meanwhile.
- The player can only **fix** an incident when standing in its room. They can **see** the state of every floor on screen, but need the computer to **diagnose** the cause.

## 5. The simulation (5 values)

Everything the player sees on the dashboard comes from these.

| Value | Range | Rule |
|---|---|---|
| **Power** | 0–100 % | Panels charge the battery. Servers drain it. At 0 %, servers go offline. |
| **Heat** | 18–55 °C | Rises with server load, falls with cooling. 27 °C warning, 32 °C throttling, 45 °C Auto-shutdown (no fire). |
| **Traffic** | 0–100 % of capacity | Normal ~40 %. Above 100 %, requests are dropped. |
| **Disk** | 0–100 % | Fills slowly from logs. At 100 %, the app crashes. |
| **SLA** | 0–100 % | The score. See section 6. |

### Cascade rules (v1 has exactly three)

| If... | Then... |
|---|---|
| Panels are dirty or damaged | Battery charges slower, so Power drops, so servers slow down |
| Cooling fails | Heat rises, so servers throttle, then Auto-shutdown at 45 °C |
| Traffic spike (DDoS) | Load rises, so Heat and Power draw rise, so an Electrical fault is more likely. Ignored, it starts a Fire |

These three are enough to teach "everything is connected". More cascades come later.

## 6. Win and lose

- **SLA** starts at 100 % each night.
- Servers up and healthy: SLA stays flat.
- Each active incident drains SLA every in-game minute (rate is in the incident's data file, see section 8).
- Servers fully down: **extra −1 % per in-game minute**.
- **Lose the game:** SLA reaches 0 %. The company goes bankrupt.
- **Win a night:** reach 08:00 with SLA above 0 %.

### Time

- The game starts at 20:00. A night runs 20:00 → 08:00. One in-game hour = **50 real seconds** (night = 10 min).
- After 08:00 the day runs 08:00 → 20:00 (10 min). A full 24 h = **20 real minutes**.
- At 08:00 the screen shows "You survived the night" for a few seconds. The SLA is frozen during the day. At 20:00 the next night starts: the night number goes up by 1, the SLA goes back to 100 %, the inbox empties (except the Order mails of unchecked Orders) and the failure count goes back to 0. Points and upgrades are kept. An incident still open at 08:00 is dropped, with no failure and no points.
- The player can speed up ×2 while nothing is wrong.
- Night report shows: SLA left, incidents solved, incidents failed, points earned.
- During the Day the Busy timer and server reboots keep running; storms can strike but damage nothing.

## 7. Incident life cycle

Every incident follows the same states:

```
Dormant → Warning → Active → Escalated → Resolved
```

| State | Meaning | Player sees |
|---|---|---|
| **Warning** | Early sign, no damage yet. Solving now costs the least. | Email or dashboard hint |
| **Active** | Damage is happening, SLA drains. | Alarm, red on dashboard |
| **Escalated** | Not fixed in time. Drain doubles and it may spawn a cascade. | Louder alarm, extra effects |
| **Resolved** | Fixed. Stops draining. | Green, points |

- Warning → Active after **60 s** if ignored.
- Active → Escalated after **3 min** if ignored.
- Fixing at Warning gives **+50 % points**. This rewards reading the dashboard.

## 8. The 8 incidents for v1

One per row. Each gets a spec file in `docs/design/incidents/` and a data file in `data/incidents/`.

| # | Incident | Floor | Real event it teaches | Fix (player actions) | Counter-upgrade |
|---|---|---|---|---|---|
| 1 | **Expired TLS certificate** | Control room | Forgotten renewals | Open cert manager → renew → reload web server | Auto-renewal |
| 2 | **DDoS** | Control room | Cloudflare attacks | Enable traffic filtering | CDN shield |
| 3 | **Vulnerable dependency** | Control room | Log4Shell | Read mail → update package → restart app | Vulnerability scanner |
| 4 | **Bad update** | Control room | CrowdStrike | Roll back the update → reboot servers | Staged rollouts |
| 5 | **Dirty or damaged solar panels** | Roof | Snow / dust / lightning | Walk up → sweep  or repair panels | Panel protection |
| 6 | **Cooling failure** | Basement | OVHcloud outage | Read the AC's error code → fix its cause → restart the AC → wait below 32 °C → reboot servers | Second AC |
| 7 | **Failing hard drive** | Basement | Drive failures | Find red drive → swap with spare | RAID |
| 8 | **Phishing email** | Control room | Social engineering | Read mail → spot the fake → report it | 2FA |

Notes:
- 5 of 8 are on the computer, so the core loop works even before the voxel world is ready.
- #6 is the showcase: it is a cascade (cooling → heat → Auto-shutdown) that needs two floors. Fire now only comes from an ignored Electrical fault.
- The supply-chain backdoor (xz-utils) is parked, because it needs the delivery dock.

### Incident spec (what each data file holds)

| Field | Example (TLS cert) |
|---|---|
| Floor | Control room |
| Difficulty | 1 / 3 |
| Warning text (mail) | "Customers report a security warning" |
| Dashboard effect | HTTPS errors spike, traffic drops |
| SLA drain per minute | Active 0.4 %, Escalated 0.8 % |
| Fix steps | 3 |
| Points | 100 |
| What the player learns | "Certificates expire. Automate renewal." |

## 9. Nights, difficulty and the shop

### Night progression (simple mode)

| Night | Incidents available | Spawn rate | Note |
|---|---|---|---|
| 1 | 1, 5 | 1 every ~3 min | Tutorial. |
| 2 | 1, 2, 5, 7 | 1 every ~2.5 min | First DDoS |
| 3 | 1–5, 7 | 1 every ~2 min | First bad update |
| 4 | 1–8 | 1 every ~90 s | Cascades unlocked |
| 5 | 1–8 | 1 every ~75 s, two can overlap | Final night |

Survive night 5 and you win the run.
At 08:00 after night 5 a "You won the run" panel shows the nights survived and the total Points; the game pauses and a Main menu button ends the run. A lost night shows its report with a Main menu button.

### Points and shop

- Points per solved incident (see data file) plus **+100 per won** and **−100 per lost Blackjack hand** (section 10) plus **+200** for surviving the night plus **+1 per SLA %** left.
- Shop opens after every night. Items are the counter-upgrades from the table in section 8. The shop is an app on the computer: counter-upgrades are sold only during the day (08:00–20:00), Server parts day and night. No limit per day.
- Server parts (CPU, RAM stick, fan, drive) cost 100 points each, one part per Order. An Order arrives 2 in-game hours (100 real s) later and is confirmed by an Order mail with its order ID, part and arrival time.
- The Truck is away between deliveries. When an Order is due it backs into the Dock, leaves the Parcel and drives off. Unchecked Parcels wait at the Dock with no penalty, and several can queue.
- E at a Parcel opens the Parcel view: the player turns the box, reads its label, can open it to see the part, then accepts it or sends it back. Accept puts the part straight into stock. Send back is free: the same Order arrives again 2 in-game hours later, confirmed by a new Order mail. The view does not say what was ordered: the player checks the Order mail.
- Rule: each counter-upgrade has two levels. Level 1 makes its incident easier; level 2 (needs level 1) stops it from starting again in the run. The shop explains the lesson either way.
  Example: after buying RAID level 2, a broken disk can no longer happen, and the shop explains why.

| Counter-upgrade | Level 1 | Level 2 | Price L1 / L2 |
|---|---|---|---|
| 2FA | Phishing never drains the SLA | Phishing never starts | 300 / 800 |
| RAID | Server stays up, 120 s to swap | Broken disk never starts | 400 / 900 |
| Panel protection | Dust settles half as fast | Lightning never damages a panel | 400 / 900 |
| CDN shield | Attack traffic halved | DDoS never starts | 500 / 1200 |
| Second AC | Heat rises half as fast | Overheating never starts | 600 / 1500 |

- Price range: 300 to 1500 points. Expect about 700 points per night, so the player can afford 1–2 upgrades per night.
- Upgrades persist for the rest of the run. Losing resets everything.

### Server stages

- The basement server room grows through the 5 stages of [server-progression.md](server-progression.md), from one laptop to several racks.
- The shop sells the next stage, paid in points like the counter-upgrades. At most one stage per shop visit, so night 5 can reach stage 5.
- Each stage handles more Traffic but adds Heat and Power draw (section 5).
- The coins, contracts and 4–5 h pacing in server-progression.md are not in v1. Points are the only currency.

### Infinite mode (after simple mode works)

Same rules, but the spawn rate keeps rising every hour of play and nights never end. The score is "how many in-game hours survived". Not in the first playable.

## 10. The computer

Four apps. All must be readable in under 2 seconds. Specs: [specs/](specs/).

| App | v1 content |
|---|---|
| **Dashboard** | 5 graphs (Power, Heat, Traffic, Disk, SLA) with warning colors |
| **Mail** | Warnings for each incident, tech news (flavor + hints), phishing mails. "Report phishing" on every mail. |
| **Admin console** | Fix actions for incidents #1–#4 (certificates, firewall, packages, updates) |
| **Blackjack** | Extra game while waiting for Incidents: blackjack against the dealer (Deal, Hit, Stand; face cards 10, Ace 11 or 1; over 21 loses; the dealer draws below 17; no split, no double). No limit on hands per night. Incidents keep running while the player plays. A fresh 52-card deck each hand, shuffled with Fisher–Yates from a CSPRNG. A won hand gives **100 points**, a lost hand costs **100 points** (the total never goes below 0), a push gives nothing. |

## 11. Parked ideas (not in v1)

Kept in [ideas/](ideas/), in rough order of when to bring them back.

| Idea | Why parked | Comes back in |
|---|---|---|
| **Infinite mode** | Easy once nights work, not needed to test fun | M2 |
| **Battery shed + generator yard** | Great depth, but needs outdoor area, new mini-games and new art | M2 |
| **Outdoor areas** (fiber trench, substation, gate) | Same as above | M2 |
| **Weather** (snow, floods,  animals) | Needs outdoor world | M2 |
| **Supply-chain attacks** | Very good idea, but needs its own mini-game at the Dock | M2/M3 |
| **Daytime maintenance rounds** | Doubles the content. v1 uses only the shop during days. | M3 |
| **Two-player co-op** | Needs network sync. Design incidents as 1-player first. | M3 |
| **Character customization** | Cosmetic, no effect on testing the core loop | M3 |
| **Bigger companies / more levels** | Needs the base game balanced first | M4 |
| **Tablet, drone, golf cart, flashlight** | Only matter once outdoors exists | with outdoors |
| **Sleep / day cycle with night interrupts** | Replaced by the shop app during the day | M3 |

**Open question from the original idea notes:** the last line, "2 player mechanic, one attacks and one attacks", looks like a typo. If one player is meant to *play the attacker* (a versus mode), that is a totally different game and needs its own design. Not in v1.

## 12. Definition of done for v1

Someone who has never seen the game can:

1. Play night 1 without help and understand what to do.
2. Lose by bankruptcy and win by surviving night 5.
3. Name at least 2 real-world incidents they learned about.
4. Say which upgrade they want to buy next.

## 13. Cut order if we run out of time

Cut from the bottom first:

1. Nights 4–5 cascade overlap
2. Incidents #4 and #8
3. Voxel art (use grey-box)

Never cut: SLA, the three-floor walk, the dashboard, and the shop.

## 14. Tutorial 

When a player starts the game, they see the main menu with Start, then the Night 1 popup, then
the arrow to the computer, then the guided OverheatingServer, then the points and shop popup.

Rules:

1. Time is frozen during the tutorial: the clock stays at 20:00 and the SLA does not drain until the points popup closes
2. The tutorial plays on every game start for now

