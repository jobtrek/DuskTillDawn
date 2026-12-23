# Game rules (v1)

Numbers are starting values; the full tables (fix steps, upgrades, nights) are in `docs/game-v1.md` §5–§9.

## Time

- Night 20:00 → 08:00. 1 in-game hour = 50 real s (night = 10 min).
- Day 08:00 → 20:00, SLA frozen. Implemented in `game-core/GameState.cs`.
- At 08:00 open incidents are dropped (no failure, no points). At 20:00 the next night starts: SLA 100, inbox empty except Order mails of unchecked Orders, 0 failures. Points and upgrades kept. `game-core/Night/Run.cs`.

Phases (`Run.Phase` decides, `Run.Tick` ticks only what the phase allows):

- Tutorial: clock held at 20:00, no weather, mail or SLA drain. Guided Incident, Busy and server room run; nothing spawns.
- Night: everything runs (clock, weather, mail, Orders, Incidents, faults, lightning damage, server room, SLA drain).
- Day: clock, weather and Orders run (lightning flashes, damages nothing). Busy and a started server reboot finish; battery and heat frozen. No Incident starts, only Order mails, no SLA.
- Lost (SLA 0 or too many failures): nothing runs.

## Simulation: 5 values

| Value | Range | Key rule |
|---|---|---|
| Power | 0–100 % | Battery: 100 % at the first night's 20:00 (later nights keep the 08:00 level), drains all night, solar 06–08. 0 % = UPS 15 s |
| Heat | 18–55 °C | 27 warning, 32 throttling, 45 Auto-shutdown (no fire) |
| Traffic | 0–100 % | > 100 % requests dropped |
| Disk | 0–100 % | 100 % = app crash |
| SLA | 0–100 % | The score. Starts at 100 each night |

Cascades: dirty or broken panels → slower charge from 06:00 to 08:00; cooling fails → Heat → Auto-shutdown;
DDoS → load → Heat and Power draw → Electrical fault → Fire.

## Win and lose

- Lose: SLA hits 0 % (bankruptcy). Win a night: reach 08:00 with SLA > 0.
- Win the run: survive night 5 ("You won the run" panel, Main menu). A lost night's report has a Main menu button.
- SLA drain/min: Clients on broken Servers × 0.05 % (each Server once) + flat rate of Incidents with no Server.

## Incident life cycle

`Dormant → Warning → Active → Escalated → Resolved`

- Warning → Active after 60 s; Active → Escalated after 3 min (drain doubles).
- Fixing at Warning gives +50 % points.
- A fix only happens with the player standing in the Incident's room.
- Spares: one CPU, RAM stick, fan and drive per Run, kept between nights; an accepted Parcel adds one. With none left, the Incident's timer pauses (it cannot fail), the Server stays down and drains SLA, and new Incidents keep coming.
- Orders: the Shop sells Server parts Day and night, 100 Points each, one part per Order. An Order arrives 2 in-game hours (100 real s) later; an Order mail confirms it. Pending Orders carry over 08:00 and 20:00. The Truck is away between deliveries: when an Order is due it backs into the Dock, leaves the Parcel and drives off. Unchecked Parcels wait at the Dock with no penalty, and several can queue. E at a Parcel opens the Parcel view: accept it (the part goes straight into stock) or send it back for free (the same Order arrives again 2 in-game hours later, with a new Order mail).

## The 8 Incidents

TLS cert, DDoS, vulnerable dependency, bad update, phishing mail (Control room); dirty solar panels (Roof); cooling failure, Electrical fault → Fire, failing drive (Basement).
Cooling failure: E at the AC unit opens the AC view; its display shows an error code. E1 clogged filter: slide it out, rub 3–5 dust patches off, put it back, then flip the red switch. E2 stuck fan: drag the rubbish out, then circle the hub to spin the blades free. E3 tripped breaker: open its cover, then flip the lever. The cause is random, never the same twice in a row; the tutorial always uses E1. Restarting with the cause still there costs 3 s and the code comes back, never Busy. Then wait below 32 °C and reboot the servers if they shut down.
Electrical fault: the main breaker on the Basement wall sparks. E opens the Breaker view: drag the lever down to cut the power, then up to restore it. Fixed only once the power is back on; the servers keep running. Without a fault the lever is locked on.
Dirty panel: E opens the Panel view with 3–5 dirt patches; hold left-click and rub each off (~0.5 s). Clean only once every patch is gone; Esc keeps the progress; the clock keeps running.
Damaged panel (30 s): it burns first; E with the server room extinguisher puts it out (without it: "Put out the fire first"). Then E opens the Panel view: drag its 2–4 missing pieces from the tray into their holes (one hole each, no rotation; a wrong piece flies back, no penalty). Fixed only when the fire is out and every piece is in; Esc keeps the progress. The panel fire is a step of this Incident, never a Fire Incident.
