# Incidents and player actions

Completes the [game diagram](game-states.md). The incidents come from [incidents.md](../ideas/incidents.md), simplified.

## 1. What each player can do (use cases)

```mermaid
%%{init: {"flowchart": {"curve": "linear"}}}%%
flowchart LR
    J1["Player 1"] --> U1(["Read an alert on the dashboard"])
    J1 --> U2(["Move between rooms"])
    J1 --> U3(["Fix an incident"])
    J1 --> U4(["See their points"])
    J2["Player 2 (two-player mode)"] --> U1
    J2 --> U2
    J2 --> U3
    J2 --> U4
```

## 2. List of incidents (proposal)

| #   | Problem            | Alert on the dashboard        | Where to repair              | What the player does                                       | Points |
| --- | ------------------ | ----------------------------- | ---------------------------- | ---------------------------------------------------------- | ------ |
| 1   | Security attack    | "Too many suspicious visits!" | Control room                 | Turn on the filter on the computer                         | 150    |
| 2   | Broken hard drive  | "A disk is not responding"    | Server room                  | Find the red disk and replace it                           | 100    |
| 3   | Overheating server | "Temperature too high"        | Server room                  | Fix what the AC's error code names, then restart the AC     | 100    |
| 4   | Fire               | "Fire alarm!"                 | Server room                  | Grab the extinguisher and put out the fire                 | 200    |
| 5   | Unplugged cable    | "A server is offline"         | Server room                  | Find the right cable and plug it back in                   | 100    |
| 6   | Fake e-mail        | "New urgent message"          | Control room                 | Spot that the e-mail is fake and report it                 | 100    |
| 7   | Electrical fault   | "Power fault in the basement" | Server room                  | Cut the power at the main breaker, then bring it back. Ignored: it starts a Fire | 150    |
| 8   | Expired certificate | "Visitors see a security warning" | Control room (Admin → Certificates) | Renew the certificate, then reload the web server | 100 |

In two-player mode, both players get the same incident at the same time. The first one to finish it gets the points.

### Carried items (proposal, to validate with the team)

- The player holds one item at a time, in the right hand of the first-person view. Only the extinguisher can be picked up for now.
- **E** next to the extinguisher picks it up. **E** near the fire with the extinguisher in hand puts it out.
- **Q** hangs the extinguisher back on its bracket.
- Code: `game-core/Player/PlayerProfile.cs` (`Holding`), `dusk-till-dawn/main/fire/ExtinguisherSpot.cs`.

## 3. Points rule (proposal, to validate with the team)

| Case                                      | Points                                     | Example (incident worth 100) |
| ----------------------------------------- | ------------------------------------------ | ----------------------------- |
| Repaired with at least half the time left | Base points + 50 %                         | +150                          |
| Repaired later                            | Base points                                | +100                          |
| Failed (time ran out)                     | Every player loses 50 % of the base points | −50                           |

- Points never go below 0.
- The +50 % bonus follows `docs/game-v1.md`: reading the dashboard early pays.
- Code: `game-core/Player/PointsRule.cs`.

### Wrong action

- A repair action that fixes nothing while an incident is running makes the player **busy for 5 s**: no repair works until it runs out, and the incident timer keeps running. With no incident running, an action costs nothing.
- Exception: reporting a mail in the Mail app is not blocked while busy. A wrong report already costs points, so it is not punished twice.
- Why: guessing every action until one works must cost time, so the player diagnoses first.
- On screen: "Wrong action: busy N s" on the admin console (repair buttons greyed) and on the rack, roof panel and extinguisher prompts.
- Code: `game-core/Game.cs` (`Repair`, `WrongActionBusySeconds`), `game-core/Player/PlayerProfile.cs`; text: `dusk-till-dawn/main/BusyText.cs`.

### Warning mails

- A Warning mail says **what is going wrong** and **where it shows** (Monitoring, a floor), never the action that fixes it.
- Example: "Someone is flooding the network. Check the traffic on Monitoring.", not "Turn on the traffic filter."
- The dashboard alerts in §2 follow the same rule: a symptom, never a fix.
- Why: the player diagnoses on the computer first, then walks to the fix. With the Busy rule, guessing costs time.
- Exception: the Fire mail keeps "Grab an extinguisher". The flames already make the fix obvious.
- Code: the `Warning` of each Incident in `game-core/Incidents/` (`SecurityAttack.cs`, `Fire.cs`, …).

### Rack choice

- **E** at the server room rack opens a choice: **Open the rack**, **Reboot servers**. The game no longer picks the fix for the player.
- Open the rack opens the Rack view, where drives and server parts are swapped by hand. A wrong move there never makes the player Busy.
- The cooling is not repaired here but at the AC unit (see Cooling failure steps).
- Reboot servers is not a repair: it only works after an Auto-shutdown once the room has cooled, and otherwise does nothing and costs nothing (like Eco Mode on the admin console).
- While Busy, E shows the countdown and does not open the choice.
- Code: `dusk-till-dawn/main/disk_repair/DiskRepairSpot.cs`.

### Cooling failure steps

- **E** at the AC unit in the server room opens the AC view. Its display shows an error code, and the sticker says what each code means:

  | Code | Cause | Repair | Status |
  |---|---|---|---|
  | E1 | Clogged filter | Slide it out, rub its 3–5 dust patches off, put it back | Built (#219) |
  | E2 | Stuck fan | Pull the debris out, spin the blades free | Built (#220) |
  | E3 | Tripped breaker | Open the cover, flip the AC's own switch | Built (#220) |

- Then the player switches the AC off and on with the red switch, waits until the room is below 32 °C, and reboots the servers at the rack if they shut down.
- Restarting before the cause is fixed: the AC tries for 3 s, then shows the same code. The lost time is the only cost, never Busy.
- Esc keeps the progress and the clock keeps running. With no cooling failure the display shows OK and nothing needs fixing.
- The tutorial's cooling failure is always E1.
- Why: a restart does not fix a cause. The player reads the code first, then repairs.
- Code: `game-core/Incidents/OverheatingServer.cs`, `game-core/World/Servers/AirFilter.cs`, `game-core/Game.cs` (`RestartAc`); AC unit: `dusk-till-dawn/main/ac_repair/AcRepairSpot.cs`, `dusk-till-dawn/main/ac_view_ui/AcView.cs`.

### Electrical fault steps

- The main breaker on the server room wall throws sparks. **E** next to it opens the Breaker view.
- The player drags the big lever down to cut the power, then back up to restore it. A click on the lever works too.
- The incident is fixed only once the power is back on. Cutting the power does not shut the servers down.
- Without a fault the lever is locked on: it gives a little, then springs back. It never makes the player Busy.
- Esc keeps the lever where it is and the clock keeps running.
- Code: `game-core/World/Servers/PowerBreaker.cs`, `game-core/Game.cs` (`ThrowPowerBreaker`); breaker: `dusk-till-dawn/main/power_breaker/PowerBreakerSpot.cs`, `dusk-till-dawn/main/breaker_view_ui/BreakerView.cs`.

### Expired certificate (proposal, to validate with the team)

- The fix has 2 steps, in order, on the admin console: **Renew** the certificate, **Reload** the web server.
  The incident is fixed only after the reload.
- A correct step that is not the last one is **not** a wrong action: it does not make the player Busy.
  A step done out of order (Reload before Renew) is a wrong action and makes the player Busy for 5 s (see Wrong action).
- Renewing without reloading fixes nothing: visitors still see the warning until the web server reloads.
- Warning mail: symptom only, for example "Visitors get a security warning when they open our website."
  Never "Renew the certificate".
- Points: 100, so +150 with at least half the time left, +100 after, −50 if the time runs out (section 3). From `docs/statistics.md`.
- SLA drain: 0.4 % per in-game minute (0.8 % once Escalated, when #156 adds the stages). From `docs/statistics.md`.
- Where: Admin → Certificates, from `docs/game-v1.md` and `admin_console_spec.md`.
- Time: 75 s (two steps, like Overheating).
- Nights: from night 1 (`docs/statistics.md`), to confirm with #166.
- Why: renewing a certificate is not enough in real life either; the server keeps the old one until it reloads.
- Code: `game-core/World/Servers/Certificate.cs` (Renew), `game-core/Game.cs` (`RenewCertificate`), `game-core/Incidents/ExpiredCertificate.cs` (Reload counts only once renewed); buttons: `dusk-till-dawn/main/admin_ui/`.

### Dirty and damaged solar panels (proposal, to validate with the team)

- The panels charge the battery only from 06:00 to 08:00 (0.5 % per in-game minute when the whole roof is clean).
- Dust settles on every panel all night: 0.06 cleanliness per in-game hour on average, 0.03 to 0.09 depending on the panel.
  So the first panels turn dirty around 23:20, the last ones around 06:00.
- A panel is **dirty** below 70 % clean. A fully dirty panel gives 40 % of its power (−60 %); a broken panel gives 0.
- The charge follows the average of the nine panels: 3 broken panels on a clean roof = 2/3 of the charge.
- **E** next to a dirty panel opens the Panel view: rub off its 3–5 dirt patches. Not a repair: it never makes the player Busy,
  but does not work while Busy. A broken panel needs its repair first, then a cleaning if it is dirty.
- A broken panel burns: **E** with the server room extinguisher puts it out ("Put out the fire first" without it).
  Then **E** opens the Panel view: drag its 2–4 missing pieces into their holes. A wrong piece flies back, no penalty. 30 s.
- Dirt is not an incident: no timer, no points, no Warning mail. The only cost is a slower charge at dawn.
- Why: cascade #1 of `docs/game-v1.md` §5. A trip to the roof before 06:00 pays back in battery.
- Code: `game-core/World/Roof/SolarPanel.cs` (dust, sweep), `SolarArray.cs` (`Output`), `game-core/World/Servers/ServerRoom.cs` (charge);
  roof: `dusk-till-dawn/main/solar_repair/PanelRepairSpot.cs`.

### Server heat on Monitoring

The Servers tab shows the server room's heat on every server, so the player sees
the room getting hot before the servers stop.

- **Warn** (yellow): the room is at 27 °C or more and below 45 °C
  (Warning or Throttling heat zone).
- **Down** (red): the servers are shut down by heat (45 °C) or are rebooting.
- **Ok**: the room is below 27 °C and the servers are running.
- The worse status wins: a server hit by an Incident stays Down, even when the
  room is only Warn.
- Running on battery (UPS) is not heat, so it does not change the status here.

## 4. Incidents per night (proposal, to validate with the team)

Our six implemented incidents mapped to the v1 incidents (`docs/game-v1.md` §8):
Security attack = DDoS (#2), Broken hard drive = Failing hard drive (#7),
Overheating server and Fire = Cooling failure → fire (#6), Fake e-mail = Phishing (#8).
Expired certificate = TLS (#1), built; its nights wait for #166.
Vulnerable dependency = #3, nights 3–5.
Unplugged cable is not in the v1 list. Bad update (#4) is not built yet.
Solar panels (#5): lightning breaks them and dust makes them dirty (section 3), outside the spawner.

| Night | Incidents | One new incident every | Fake e-mails | v1 table (§9) |
|---|---|---|---|---|
| 1 | Broken hard drive, Security attack, Overheating server | 180 s (3 min) | 1 | 1 every ~3 min |
| 2 | Same as night 1 | 150 s | 2 | 1 every ~2.5 min |
| 3 | + Unplugged cable | 120 s | 2 | 1 every ~2 min |
| 4 | + Fire | 90 s | 3 | 1 every ~90 s |
| 5 | Same as night 4 | 75 s | 3 | 1 every ~75 s |

- Fake e-mails come from Phishing mails, not from the spawner (section 5). `docs/game-v1.md` §9 has no Phishing before night 4: to agree with the team.
- A night lasts 10 real minutes, so night 1 gets about 3 incidents and night 5 about 8.
- Fire spawns on its own from night 4; before that it only comes from Electrical faults (`ElectricalFaultRisk`).
- Two spawned incidents overlapping on night 5 is not built: one spawned incident runs at a time, plus at most one Fake e-mail.
- Nights 2 to 5 start by themselves at 20:00 (#214); the Shop app that sells counter-upgrades comes with #216.
- Tutorial (proposal, to validate with the team): when the player opens the computer for the first
  time on night 1, an Overheating server starts. Arrows show each step: Monitoring, the server
  room, the AC unit (clean the filter, restart the AC), then wait below 32 °C and reboot the servers if they shut down.
  This Overheating server has no time limit, so the player cannot fail the tutorial. The clock
  and the SLA are frozen until the points popup closes. The normal spawns, Fake e-mails and
  Electrical faults wait for that too, then spawns come every 180 s.
- Code: `game-core/Night/NightPlan.cs`.

## 5. Fake e-mail (proposal, to validate with the team)

A Phishing mail starts a Fake e-mail incident when it arrives, if none is running and the night still allows one
(table in section 4). Reporting the mail fixes it. The other Phishing mails can still be reported, for no points.

| Time since the mail arrived | Stage | SLA drain per in-game minute |
|---|---|---|
| 0 to 24 s | Warning | none |
| 24 s to 96 s | Active | 0.04 % |
| 96 s to 2 min | Escalated | 0.08 % (doubled) |
| 2 min | Failed: counts as a failure, −50 points | stops |

- Points: 100, so +150 when reported in the first 1 min (fast repair bonus, section 3), +100 after.
  This matches #44 ("+150 in Warning, +100 later") with the one points rule.
- A wrong report (a real mail) still costs −25. The Mail app shows "Reported ✓ +150" or "Not phishing −25".
- Ignored, one Fake e-mail costs about 5.8 % SLA (86.4 in-game min × 0.04 + 28.8 × 0.08), the same as an ignored
  incident of another kind, plus the −50 failure. Fixed, it gives no SLA back: it drained nothing in Warning.
- Code: `game-core/Incidents/PhishingEmail.cs`, `game-core/Incidents/Sources/PhishingIncidents.cs`.
