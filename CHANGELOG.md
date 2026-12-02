# Changelog

## Unreleased

- **The mod is now called Phil's Hangar** (it was Phil's Reusability Suite), and Phil's Builds is now Phil's Design
  Bureau. Only the names you see change: the GameData folder, saves and settings stay as they were, so a game in
  progress carries on as it is.
- **A new toolbar icon, in the look Phil's mods share:** a small rocket-shaped P and an orange hangar with an arched roof,
  in place of the old hangar outline.

From Phil's play (2026-12-01):
- **Recoveries leave a message in KSP's Messages app,** like a finished contract. Every stage that comes home or is
  lost, and every ship recovered with the Recover button, leaves one (the envelope button), kept with the save: green
  for home whole, yellow for a hard landing (outer parts broken off, or tipped over), red for a lost stage, blue for a
  sale. It says how and where it landed, the money, and where it went: the hangar ship with its flights and wear, or the
  parts bin and why. A Recover-button recovery's message also says what KSP's own dialog doesn't: the hardware was kept,
  the transport, and KSP's refund taken back. The messages on screen stay as they were.
- **Kerbals and planted flags aren't hardware.** Recovering a kerbal on EVA or a planted flag is plain KSP recovery: no
  Recover prompt, and nothing added to the hangar or the parts bin (a kerbal's jetpack and chute used to go to the bin).
  A parts bin that already holds a kerbal's or a flag's entry loses it when the save loads. Flag parts on a ship are
  still hardware.
- **The Recover prompt only shows when KSP can recover right now.** With a kerbal on a ladder, or the ship still
  moving, KSP says so in its own dialog, with no prompt first (it used to ask, then KSP refused).
- **Launch clamps left on the launch pad or runway are recovered automatically** when you come back to the Space Center,
  into the parts bin, with no prompt (StageRecovery used to do this). Only clamps on their own: nothing else is touched.

From Phil's play (2026-11-30):
- **Landing burns need 3 landing legs.** A stage needs at least 3 landing legs or landing gear (rover wheels don't
  count) to land upright with a burn. Without them it still slows down and lands, but it tips over: it comes home
  hard, and each outer part may break off. The VAB's landing check and the message as it drops say so: "tips over:
  1 landing leg (needs 3)".
- **The VAB's landing check shows landing burns as flight makes them.** The burn line says how much propellant to keep
  out of what the stage holds: "lands with a burn if it keeps 0.85 t of its 4.00 t propellant (21%)". A stage with the
  engines for a burn but no probe core or pilot to steer it says so ("with a probe core or pilot it could land with a
  burn..."). A stage landing at 6-12 m/s on its chutes shows the burn it makes in flight instead of "comes home hard". A
  Pilot assigned in the VAB now counts, as in flight.
- **Landing burns judge engines by their sea-level thrust.** A vacuum engine loses most of its thrust in air (a Terrier
  gives about 15 kN at sea level, not 60), so a stage on one is no longer told it can land with a burn that its engine
  couldn't hold up.

From Phil's play (2026-11-29):
- **Parachutes need a probe core or a kerbal aboard to open them.** A stage that falls out of range comes home on its
  chutes only if it carries a probe core (any part that commands the ship with no crew, such as ReStock+'s Experiment
  Return Unit) or a kerbal. Without one its chutes stay packed and it's lost, and the forecast as it drops and the VAB's
  landing check say why: "no probe core or crew to open them". Landing burns are unchanged (a pilot or a SAS part).
- **The Build panel keeps one size.** Its parts list and its landing check each have a fixed height and scroll, so a big
  ship no longer makes the panel fill the screen. The bottom-right corner still drags the list taller.

From Phil's play (2026-11-24):
- **Assembly costs 5% of a part's price.** Putting a part on a ship costs 5% of its price (fuel not counted), for new
  parts and parts from the parts bin. Parts already on a hangar ship are already assembled, so they don't pay it
  again: a refurbish pays none, adding one part to a built ship pays for that one part, and Restore pays only for the
  parts the ship lost. It's part of the build price, so it takes build time (a ship built only from bin parts is no
  longer instant) and counts toward Overtime and Outsource. The Build panel shows it on a line of its own. The share is
  `assemblyShare` in Settings.cfg (0 makes it free).
- **New wear numbers: G wears a ship much less.** A flight now adds up to 15% for speed (was 10%), 25% for heat (was
  30%) and 5% for G (was 20%), so planes aren't worn out by G any more. Wear already on a ship stays as it is.

From Phil's play (2026-11-21):
- **A part keeps its setup's price through launch, the hangar and the parts bin.** KSP saves its own copy of a launched
  ship before the ship's parts start, so a price a mod works out once a part starts was missing from it: Kerbalism's
  probe memory and experiments, a B9 fuel tank. Ships came home cheaper than they were built, and their parts went into
  the parts bin that way, so a Stayputnik with its memory raised (1,600) came back from the bin matching neither its
  own setup nor the basic one (400). Each launch is now recorded at the prices the ship was built and launched with.
  Ships and bin parts that came home before this keep their old price; a ship puts it right the next time it's built
  or launched from the VAB.
- **The Build panel shows all of itself, new parts first and by name.** Its list of what goes into the build is as tall
  as it needs to be, as far as the screen allows, and its bottom-right corner drags it bigger. New parts are listed
  first, by name, since they're what the build costs: the Stayputnik it was building was out of sight under the bin's
  seven parts.

From the code scan (2026-11-16):
- **Moving a ship between the VAB and the SPH keeps it the ship you opened.** After the switch button, Build made a new
  ship, and the hangar ship you'd opened left the hangar with its number, flights and log; Phil's Iterative Parts also
  gave its flown parts the newest Mk for free. The Build panel showed the design's name without the ship's number.
- **The Recover prompt shows what recovery charges.** It could say "free" and then charge for refurbishing parts into
  the parts bin: parts added in flight, parts that can't be put back on the ship, and struts or fuel lines whose other
  end didn't come home.
- **Cargo used up in flight comes off the ship's price.** A ship that came home with less in its inventory was still
  priced with the cargo it launched with, so it lost "Launch as it is", and Refurbish, Restore, Take apart, Sell and
  the parts bin counted cargo that wasn't there any more.
- **Cargo in KIS containers comes home with the ship too.** A ship's Kerbal Inventory System containers came home
  holding what they launched with, priced with it: anything used up or taken out in flight was back, for free. Now
  whatever is packed in a KIS container comes home as it is, and its price counts only what's still there.

From Phil's play on his new career:
- **Scrolling over a suite window scrolls only the window.** At the Space Center the scroll wheel zoomed the camera
  too. The Recover prompt still leaves the camera free to look the ship over, except while the mouse is on the prompt.
- **Cancelling a refit and starting it again keeps it the same ship:** same number, same history. (Bering I #1,
  cancelled and built again, came out as a new Bering I #2 with one flight.)
- **An open suite window costs nothing you can feel.** It made the Space Center stutter: it worked out the picked
  ship's prices several times a frame, and asked Phil's Iterative Parts again every two seconds about each old-Mk part
  it showed. It now works them out once and keeps them until something changes (a build, a recovery, funds, research,
  a scene, or opening the window).

From Phil's sixth play-test (round 4): ship identity rebuilt. A ship's name, number, flights and log are the suite's
own record now, not copies kept on every part, and nothing guesses who a ship is from its parts any more.
- **A ship is always itself.** A hangar ship opened in the VAB and changed, even saved as another design, is still
  that ship through build, launch, flight and recovery: same name, number, flights and log, and no new number used up.
  (Peleus III #2 launched as "Peleus IV #1", came home as Peleus III #2, and used up Peleus IV #1.) To make a new ship
  from old hardware, take the old one apart first.
- **Only the ship's own name is shown** everywhere: cards, the Build panel, the queue, logs and messages.
- **Coming home goes by the launch.** Each launch records the ship that went up in it and which parts are its own. The
  piece with the ship's pod or probe core comes home as that ship; anything else is parts for the bin.
- **Launchers are parts** (Phil: "whatever is saved as the payload - 'Peleus III #2' for example is the ship"). Parts
  placed from a Phil's Builds launcher or upper-stage design are the launcher a ship is built on, not the ship: no
  booster gets a hangar entry, a name or a log. Recovered launcher parts (a booster with its own probe core too) go to
  the parts bin, and the next launcher you build takes them from there. A ship saved together with its booster owns
  it, and Restore builds it again. A launcher on its own can't be built, and the Space Center's library lists craft
  only. Picking a particular flown booster from the hangar or Phil's Builds' Launchers tab is gone.
- **Two hangar ships in one build:** the one you opened is the ship; the other's parts are owned parts of it, and it
  stops being a ship.
- **A ship taken apart is gone.** Its parts go to the parts bin knowing nothing about it, so it can never come back
  (the Kupe came home as the Peleus III #2 taken apart before).
- **A ship's flight count is its own launches** (the Kupe showed "5 flights" before it had flown).
- **Each ship has its own blueprint**, the ship as it was last built (without the launcher under it), kept hidden in
  the save. **Restore** puts back whatever of it didn't come home, from the parts bin first ("Restore", no design
  name), and Phil's Builds' Load or Pick up on a hangar ship that lost parts brings in that whole ship.
- **A ship belongs to the design it was first built as, for good:** Phil's Builds counts Peleus III #2 as a Peleus
  III after a refit too.
- **Built ships are picked, never guessed:** loading a design is always a new build. The Build panel's "Use it" offer
  is gone; open the ship from the hangar or from Phil's Builds' hangar list instead.
- **"On X"** names the launcher a ship is built on ("Kupe I #1 · on Boulder 001", not "on Peleus III #2 and Boulder
  001").
- **The parts bin is a count of each kind of part** ("Siren I Mk 2 × 1"). Parts are refurbished as they go in and paid
  for then (Take apart shows the price; stage recovery adds it to the transport), and they're emptied of fuel. In a
  build they're already paid for, so they cost nothing but the fuel to fill them ("3 parts from the parts bin, already
  paid for"). This replaces bin parts keeping their fuel and their wear.
- **Price lines** say where owned parts come from ("13 parts from Peleus III #2, already paid for"), never "flown
  parts". A hangar ship's parts a build leaves out go to the parts bin, refurbished with the rest, and the line says so.
  Anything added to a hangar part in the VAB (cargo, a bigger size) costs its full price.
- **The VAB knows which parts are a real, built ship's:** only the suite's own loads mark them, checked against the
  hangar. Anything loaded, merged or picked up from a file is new parts, and so is a copy of a part already there.
- **Cargo comes home as it is:** parts used or taken out of a container in flight are gone (they came back free).
- **A launch from the VAB's launch-site list** of a ready hangar ship now counts as that ship's launch.
- **Older saves start fresh** (empty hangar, bin and queue; queued builds refunded; ships still in flight go to the parts
  bin when they're recovered). The save file isn't changed until the game saves.

From Phil's first play-test, and work on the night after.

New:
- **Build from Phil's Builds without the VAB.** The Build queue tab has "Build from Phil's Builds…": every filed
  launcher, upper stage and craft with its price and build time (Normal, Overtime or Outsource). Anything that
  can't be built yet says why: a part not researched or not bought, too many parts for the building, too heavy
  or too big for the launch pad or runway.
- **Restore to design, from the hangar.** A flown copy of a filed design (a first stage that came home, a ship
  that lost a fin) has "Restore to <design>" in the Hangar tab: its own parts plus new ones (or matching bin
  parts) for everything it's missing, priced and queued without the VAB. It stays the same ship, with the same
  name, number and flight log, and is ready to launch when it's done.
- **The VAB's landing check says how much propellant to keep** for a stage that can make a landing burn (it can
  steer and has liquid engines): "lands with a burn if it keeps 0.25 t of propellant". It says so if its engines
  are too weak to hold it up.
- **Each dropping stage says at once whether it will come home**: on its chutes, with a landing burn, hard, or
  not at all. Stages dropping together make one message ("6 × … won't survive the landing").

Simplified (Phil: "more complexity and overlapping stuff... has more ways in which it can fail"). Three questions
that were each answered in several places now have one rule each, and the code is about 100 lines shorter:
- **Is this VAB part real hangar hardware?** One rule: a part keeps its serial if that serial belongs to nothing
  else, or if the suite itself put that hardware in the VAB. This replaces three lists and a timing flag. It also
  closes a gap: after KSP's New button, a design saved from a hangar ship's parts could still take that ship.
- **What did a piece lose on the way?** Worked out once, when it comes home, from the ship as it launched: a part
  that didn't come home was lost unless it left at a decoupler, docking port, claw or launch clamp. This replaces
  following KSP's joint-break, decouple and destruction events through the flight (and their timing rules). One
  small change: a decoupler whose joint snaps instead of firing now counts as a stage leaving, not a part lost.
- **What is a returning piece called?** One rule, used both when it comes home and by the flight forecast.

From Phil's third play-test (Gallant I, the afternoon after):
- **Wear and Refurbish.** Each craft has one wear number, 0 to 100%, from how hard its flights were: top speed,
  how close its hottest part came to its heat limit, and G. It shows in the hangar, the Build panel and Phil's
  Builds. Refurbishing (it was "Refit") is optional now: launch a hangar ship again as it is (it's refuelled,
  which is all it pays), or refurbish it back to 0% whenever you like. The refurbish price follows the wear:
  the craft's price × its wear × half (20% wear costs about what a refit did; 100% costs half the price of
  new). At 100% it must be refurbished before it flies again. Wear does nothing else: no failures. Any build
  refurbishes the flown hardware in it, Restore included, so the built craft leaves at 0%. This replaces the
  refit rule (10% plus 1% per flight) and refitting before every reuse. The numbers are in Settings.cfg.
- **The hangar panel's buttons stay at the bottom** and the flight log scrolls: with five flights in the log,
  "Open in the VAB" couldn't be reached.
- **"Gallant I #1 #1".** A ship opened from the hangar and built in the VAB now stays that ship (Gallant I #1).
  Refurbish and restore builds are called by the ship's own name in the queue and the log ("Gallant I #1", not
  "Gallant I"), so two copies can be told apart.
- **"Open in the VAB" from the Space Center** goes to the ship's building and opens it there. Phil's Builds
  offers it beside Load, as "Load as stored".
- **Fuel against what it launched with:** "fuel 100% of launch load" for a booster loaded to 30% on purpose that
  brought all of it back (it read "fuel 31%").
- **The Build panel's breakdown is a list,** not cards to pick from: "8 flown parts from Gallant I #1",
  "7 new parts".
- The Recover prompt's scrap line says what the sum does: half of what it's worth where it landed.
- **The Build panel points out flown copies too.** Load the plain Gallant I with a flown Gallant I #1 in the hangar
  and the panel says so: "Gallant I #1 is in the hangar: 8 of its 15 parts, at 23% wear. Build from it for 1,303
  instead of 4,881?" "Use it" builds from it (its parts refurbished, only the missing ones new), and it stays
  Gallant I #1. A ready, complete copy is still offered first; before, only those were offered.

From Phil's fifth play-test (the next morning):
- **Pick the crew before launch.** Launching a hangar ship with seats opens its crew first: who's in each seat and
  who's at home, with Add, Fill, Clear and Reset, like KSP's own crew panel. It starts with the crew KSP would pick.
  A ship with no seats launches straight away.

From Phil's fourth play-test (the evening after):
- **Phil's Iterative Parts parts are the current Mk wherever a build starts.** A build from the Space Center used
  the Mk the design file was saved with: Gallant I #4 flew Mk 1 parts, priced as Mk 3. Now every new part is what
  the VAB would make. Flown hardware keeps the Mk it was built at: Restore no longer swaps a flown part's Mk for the
  design file's, and opening a hangar ship in the VAB no longer quietly upgrades it.
- **Update PIP parts.** Bin parts and hangar copies whose programs have moved on say so ("Augur I Mk. 1 → Mk. 3")
  and have an "Update PIP parts" button: 10% of the part's price for each Mk it gains (`pipUpdatePerMk`). A build
  that finds an old-Mk bin part that would fit asks first: update it and use it, or build that part new (the old
  one stays in the bin). Old-Mk bin parts are never used as they are. A hangar ship's own old parts can fly as they
  are; Restore asks whether to update them too.
- **The Build panel splits new parts by design:** "Cabral I · 1 new part", "Shkhara 022 · 31 new parts".
- **Bin parts are named** in the Build panel and the library, with their wear and refurbish cost, and each bin row
  says what a build would pay to refurbish it.
- **Bin parts keep the fuel they came back with:** a build tops them up instead of filling them from empty.
- **Pictures** of each design in the Build queue and the Hangar, from Phil's Builds. A copy that's missing parts
  is marked.

From Phil's second play-test (the morning after):
- **Building a design could quietly use up a hangar ship.** Craft files saved in the VAB keep their parts'
  serial numbers, so a design saved from parts that were later built (Harris Hawk II saved from the I's parts)
  brought that hangar ship's hardware back in when loaded in the same VAB visit, and the build took the ship.
  A design loaded, merged or picked up from a file now always comes in as new parts. Only the suite's own
  hangar actions (Load from the hangar, "Use it", editing a queued build, picking a hangar copy in Phil's
  Builds) bring real hardware into the editor.
- **A ship built from hangar ships keeps the top ship's identity.** A ready Argo I #1 stacked on a ready
  Rockall 002 #1 is built as Argo I #1, with its flight log, not a new Argo I #2. Hangar cards say what a ship
  is stacked on: "on Rockall 002 #1" (that ship's own hardware) or "on Rockall 002" (built new with it).
- The landing check calls each piece a stage ("Stage with LV-909 Terrier"), and a heat shield is no longer a
  piece of its own: its jettison isn't in the staging unless you turn it on, so it stays with its pod.
- Letters that hang below the line (g, p, q, y, commas) were cut off in the suite's windows: "Argo" read "Arao".
- "1 parts" now reads "1 part".
- Moving or deleting parts in the VAB no longer writes "destroyed with the rest of its ship" to the log.

Fixed:
- Stage recovery now works while you're at the Space Center or the Tracking Station. A ship left falling there
  used to vanish with no landing check and no message.
- A launcher built on its own was called "Untitled Space Craft". A ship that is all one design is now built
  under the design's name; a payload stacked on a launcher takes the payload's name.
- A payload stacked on a launcher was listed under the launcher in Phil's Builds as one of its copies. A ship
  counts as a copy of a design only if every part placed from a design came from that one.
- A hangar ship opened in the VAB lost its hangar identity after a trip to the Space Center and back.
- The VAB's landing check gave different speeds each time and measured each piece as if still stacked in the
  ship. It now measures each piece on its own, as it will fall, and leaves out launch clamps (they stay on the
  pad).
- Coming back to the VAB after a launch, KSP brings back the ship just launched: its parts now get new serial
  numbers unless they're hangar hardware, instead of sharing serials with the ship still flying.
- A build can't be started from an old price: if a bin part or hangar ship it uses was sold, taken apart or put
  in another build since it was priced, the build is refused (nothing charged) and priced again.
- After building with parts from the bin, the ship left in the VAB no longer matched its build: changing it and
  pressing Build started a second build at full price. It now takes the bin parts' serials and stays the build.
- One bin part could stand in for two parts of a build (two parts with the same serial). A bin part already in the
  ship is no longer matched again.
- "Update build" on a build that had just been finished or cancelled reserved parts for a build that no longer
  existed. It's refused and the panel prices the ship again.
- A multi-mode engine (a RAPIER) counted its thrust once per mode when judging a landing burn.
- Going back to a ship still on the pad (or quickloading it) counted another flight on every part each time.
- A saved craft launched from KSP's own launch-pad building could carry the serials of hangar ships, bin parts or
  ships still flying; those parts now get new serials.
- A ready hangar ship couldn't be launched from the VAB or SPH when funds were below its full price (KSP's own
  "can you afford it" check). It's already paid for, so it now launches.
- "Bring it home" on a ship with no launch record took KSP's refund and gave back bin parts that couldn't be
  used or sold. Bin parts from such recoveries now keep what they need to be matched and valued.
- In the Tracking Station, picking another ship in the list while the Recover prompt was open recovered that one
  instead. The prompt now always recovers the ship it was asked about.
- Pieces of one ship that came home separately all became the same hangar ship. Now the piece holding the launched
  ship's root part comes home as that ship, with its name, number and flight log. A piece that came off it is a
  ship of its own: named after its design if it's a copy of one ("Kopje 005 #2"), or the next number otherwise.
  Reused hardware with an identity of its own (a flown "Kopje 005 #1" under a new payload) keeps that identity.
- The VAB's launch-site list (the slide-out by the green button) launched past the Build panel; it now opens the
  Build panel unless the ship is a ready hangar ship.
- A dropped stage crashing could count its top part as broken off, so the piece it came from showed parts
  missing. A destroyed part now only counts as lost if its ship survives it (a fin lost on landing). Launch
  clamps letting go at launch no longer count as broken off.
- Settings.cfg accepts 0 for overtime and outsourcing prices, the refurbish share and scrap value.
- "Back to the queue" in the library list threw an error; the "Take apart" and "Sell for scrap" links showed
  "<u>" tags; landing-check lines were cut off when they wrapped; prices in the Build panel's piece list lost the
  tail of their comma, so 16,303 read as "16.303".
- KSP's pre-launch warnings during a build say "Build anyway" instead of "Launch anyway".
- Messages say why a piece went to the parts bin.

## 0.1.0 (pre-release)

First release, for testing. Back up your saves.

- A build queue in place of instant launches. The green Launch button opens the Build panel: each piece
  of the ship, what it costs and how long it takes. Overtime builds twice as fast; Outsourcing finishes
  at once. One build line per VAB or SPH level.
- A hangar. Finished builds wait there, ready, and launch at no extra cost. Recovered ships come back
  exactly as they landed and fly again after a refit: 10% of a part's price plus 1% per flight.
- A Recover prompt on all three of KSP's Recover buttons: To the hangar (pay the transport home), Sell for
  scrap (half its value), or Cancel.
- Stage recovery. Stages that fall out of range come home if they'd land safely on parachutes or with a
  landing burn. Hard landings break off outer parts. The VAB shows each dropping piece's landing speed.
  The suite leaves stage recovery to StageRecovery while it's installed.
- A parts bin. Loose parts are used automatically in new builds at refit price.
- Every part has a serial number and a flight count, and every hangar ship has a flight log.
- The link with Phil's Builds: hangar copies listed under each design in its library window; picking a
  flown first stage puts the whole launcher on the cursor (that stage plus a new upper stage); "Use it?"
  for a ready copy of the design in the editor; a "Not filed in Phil's Builds" warning. Pieces of unfiled
  ships go to the parts bin (`requireDesign` in Settings.cfg).
- Every number in `GameData/PhilsReusabilitySuite/Settings.cfg`.
- Nothing is recorded during KRASH simulations. Recoveries are reported the stock way, so other mods
  (such as Phil's Iterative Parts) count them.
