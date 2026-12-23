# DuskTillDawn

A single-player game about the only sysadmin on a solar-powered night shift, keeping a three-floor building alive from 20:00 until 08:00. This glossary covers the game's core terms and the 3D asset pipeline.

## Language

**Incident**:
Something that goes wrong during a night and that the player must fix (an expired certificate, a phishing mail, a failing drive). It moves through Warning, Active, Escalated and Resolved.
_Avoid_: défi, challenge, problem, panne

**Server**:
One named machine in the server room (WEB-01, DB-01, MAIL-01…, the same names the Mails use). It hosts Clients, has a load and a status: OK, WARN or DOWN. An Incident hits one Server, a circuit of two, or every Server.
_Avoid_: machine, host, node, box

**Client**:
A customer company hosted on a Server. When its Server breaks, the SLA drains by the number of Clients hurt. Every Client counts the same in v1.
_Avoid_: customer, user, tenant

**Solar panel**:
One of the nine named panels on the Roof (PANEL-01 to PANEL-09) that charge the battery. Lightning in a Storm can break any intact panel, even during other Incidents: the broken panel burns and loses 2–4 pieces of glass. The player puts the fire out with the server room extinguisher, then puts the pieces back in the Panel view. Dust makes panels dirty during the night; the player cleans a dirty panel in the Panel view. Dirty and broken panels charge the battery less.
_Avoid_: solar cell, module, PV

**Close-up**:
A view of one device, opened with E next to it, where the player repairs it by hand (drag, click, hold, rub), or of one Parcel, which the player inspects. The clock keeps running and leaving with Esc keeps the progress. The Close-ups are the Panel view, the Rack view, the AC view, the Breaker view and the Parcel view.
_Avoid_: minigame, repair screen, repair view

**Panel view**:
The Close-up of one Solar panel, opened with E next to it. On a dirty panel the player rubs its 3–5 dirt patches off with a sponge; the panel is clean only when every patch is gone. On a broken panel whose fire is out, the player drags each missing piece from the tray into its own hole. Leaving keeps the progress.
_Avoid_: cleaning minigame, sweep screen

**Rack view**:
The Close-up of the server rack, opened with "Open the rack" at the rack. A Server that is down or has something dead in it shows its name in red. The player slides that Server out on its rails, takes its lid off, pulls the dead Server part and puts a spare from the tray in its place then closes the lid and the Server slides back in. The tray shows how many of each Server part are in stock; an empty one is greyed out. The Run starts with one of each and fitting one uses it. A healthy part pulled by mistake costs nothing: it goes back in. Later: a loose cable goes into the port with its Server's label, and each Server that is off gets its power button pressed.
_Avoid_: server screen, drive minigame

**Breaker view**:
The Close-up of the main breaker, one big lever on the Basement wall that sparks during an Electrical fault. The player drags the lever down to cut the power, then back up to restore it. Cutting the power does not shut the Servers down. Without a fault the lever is locked on.
_Avoid_: fuse box, PDU screen

**AC view**:
The Close-up of the Basement AC unit. Its display shows an error code, and the sticker says what each code means: E1 clogged filter, E2 stuck fan, E3 tripped breaker. The player fixes that cause by hand, then switches the AC off and on. Restarting with the cause still there only brings the same code back. The AC's breaker is a switch inside the AC, not the main breaker of the Breaker view.
_Avoid_: cooling screen

**Parcel view**:
The Close-up of one Parcel at the Dock, opened with E next to it. The player turns the box, reads its label and can open it to see the part, then accepts it (the part goes into stock) or sends it back for free (the same Order arrives again). It does not say what was ordered: the player checks the Order mail. Leaving decides nothing.
_Avoid_: package view, delivery screen

**Hardware failure**:
An Incident where one Server part dies inside one Server. The Warning mail names the Server and the symptom (CPU errors, memory errors, a fan at 0 RPM); the player swaps the part in the Rack view.
_Avoid_: hardware fault, component failure, broken server

**Server part**:
One of the parts inside a Server that can die and be swapped by hand: the CPU, a RAM stick, a fan or a drive. A failing drive is its own Incident; the other three are a Hardware failure.
_Avoid_: component, hardware, module

**Electrical fault**:
An Incident in the Basement power equipment. Fixed in the Breaker view: cut the power, then bring it back. Cutting it alone fixes nothing. If ignored it counts as a failure and escalates into a Fire: the fault itself is over, the sparks stop and only the Fire is left to put out. It is the only cause of a Fire Incident; heat alone never starts one. A broken Solar panel also burns, but that fire is a step of the broken-panel Incident, not a Fire Incident.
_Avoid_: short circuit, electrical fire (for the Warning stage)

**Auto-shutdown**:
The servers switching themselves off when the room gets too hot. They stay off until the room cools and the player reboots them at the racks.
_Avoid_: crash, overheat fire

**Recovering**:
An Incident the player has fixed, but that only counts once the room is back to normal (the cooling failure: below 32 °C with the servers running, or only waiting for power). Its timer is stopped and it stays on the dashboard until then.
_Avoid_: half-fixed, pending fix, cooling (as a state)

**Busy**:
The few seconds a player loses after a computer repair action that fixes nothing while an Incident runs. A wrong move in a Close-up never makes the player Busy and costs nothing. A busy player cannot repair anything until the time runs out, except reporting a Phishing mail (a wrong report already costs points).
_Avoid_: cooldown, stun, lockout

**Eco Mode**:
A low-power mode the player can turn on when the battery runs low: less Traffic served, slower drain.
_Avoid_: load-shed mode, power saving

**Mail**:
A message in the computer's Mail app. Four kinds: a Warning mail (sent by an Incident when it starts, naming the Server it hits, if it hits one), a News mail (tech news, flavour and hints), a Phishing mail (a fake that the player must report) and an Order mail (it confirms an Order, or its replacement after Send back). The inbox empties at the start of each night, except the Order mails of unchecked Orders.
_Avoid_: email, e-mail, message

**App**:
A program on the desk computer: Mail, Monitoring, Admin, Shop, Terminal or Blackjack. The player opens it from the computer's desktop and closes it with Esc or its close button.
_Avoid_: screen, program

**Dashboard**:
The small HUD panel (top right) with failures and every running Incident. It shrinks to "All good" when nothing is wrong. Points are in the HUD status bar. Not the computer's Monitoring app.
_Avoid_: monitoring (for the HUD panel)

**Points**:
The player's only currency. Earned by fixing Incidents and surviving nights, lost on failures; spent in the Shop on Counter-upgrades and Server parts.
_Avoid_: score, coins, money

**Dock**:
The receiving hall in the yard north of the building, behind the roll-up door. The player walks there from the Basement exit to fetch a Parcel.
_Avoid_: loading bay, warehouse, garage

**Order**:
One Server part the player bought, on its way to the Dock. It has a unique order ID.
_Avoid_: purchase, request

**Order mail**:
The Mail that confirms an Order: its order ID, the part and the arrival time. Sending a Parcel back brings a second one, with the same order ID and the new arrival time.
_Avoid_: receipt, invoice

**Parcel**:
The box delivered to the Dock for one Order, with one Server part inside. Its 3D model is the Package Element.
_Avoid_: package (means software), box, delivery

**Truck**:
The delivery truck that brings Parcels to the Dock. It is away between deliveries and backs in when an Order is due. Not the parked TankerTruck.
_Avoid_: van, lorry, courier

**Run**:
Nights 1 to 5 played in a row. Points and Counter-upgrades last the whole Run; losing ends it and resets them.
_Avoid_: game, campaign

**Day**:
08:00 to 20:00 between two nights. No Incidents start; Counter-upgrades are on sale. The next night starts by itself at 20:00.
_Avoid_: shop phase, break

**Shop**:
The App where the player spends Points on Counter-upgrades and Server parts. Counter-upgrades are sold only during the Day (at night their list is read-only), Server parts Day and night.
_Avoid_: store, market

**Counter-upgrade**:
Bought in the Shop for one Incident kind, in two levels. Level 1 makes the Incident easier; level 2 (needs level 1) stops it from ever starting again in the Run. The Shop says what each one teaches.
_Avoid_: upgrade (alone), perk, item

**Scenery**:
Everything past the yard fence: Unfinished sites, road, dry land, distant trees and houses, hills. The player sees it but never reaches it, and no Incident happens there.
_Avoid_: outdoors, map, background

**Unfinished site**:
A building lot next to the data center where the company's expansion is paused for the night. Clean machines and tidy materials, nobody there. It is not abandoned.
_Avoid_: construction zone, ruin

**Asset table**:
`game-assets/INDEX.md`. A generated index of every Element, rebuilt from the Specs by `voxel-sdk index`. Never edited by hand.
_Avoid_: asset list, master list

**Element**:
One thing built as its own model (a Desk, a Server1U). Each Element has its own folder in `game-assets/`.
_Avoid_: object, asset, model

**Spec**:
The hand-owned `spec.md` of one Element (40 lines max). The single source of truth for that Element's size, grid, states and detail lists.
_Avoid_: build spec, asset file, spec doc

**Tier**:
A size class of Element (T1 tiny up to T6 building), which sets the palette size range and the folder.
_Avoid_: size class, category

**Grid**:
The voxel size an Element is built on: S (1/64 m) for large things, F (1/128 m) for small parts. Elements that assemble together share a grid.
_Avoid_: resolution, scale

**State**:
A variant of an Element built as its own separate model named `Name_State`, swapped in place in the engine.
_Avoid_: variant, skin

**Piece**:
One separately built section of a room shell (floor, a wall, ceiling) so the camera can hide walls.
_Avoid_: section

**Part**:
One named shape inside an Element (the bezel, neck, base of a Monitor). Listed with a size and colour key in the Spec, and placed relative to other Parts in the Layout.
_Avoid_: component, shape

**Layout**:
The `layout.toml` of one Element. Says where each Part sits relative to the others; the Spec says what the Parts are. Generated build output is never edited by hand.
_Avoid_: model file, placement file

**Assembly**:
A group of built Elements put together by hand in Blender, with no build call of its own.
_Avoid_: prefab, composite

**Seam**:
A recessed gap or dark line between parts. May be 1 voxel wide, unlike every other feature (2 voxels minimum).
_Avoid_: groove, gap

**Footprint**:
The shared floor area of the building (800×600 cm) that all three floors use; the StairShaft sits outside it on the +x side.
_Avoid_: floor plan, layout

**Stage**:
One step of the server progression, 1 (single laptop) to 5 (multiple racks). In v1 the player buys the next Stage in the shop with points. Not to be confused with Tier, which is an Element size class.
_Avoid_: tier (for the progression), level

**Night den**:
The small corner of the Basement near the stair door where the sysadmin's personal belongings collect. It grows over the Stages and never covers an incident cue.
_Avoid_: cozy corner, break area
