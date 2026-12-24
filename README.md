# Reusable Launch Platform

Fly a launcher to orbit once. After that, order deliveries on the same route from the VAB.

For Kerbal Space Program 1.12.x, built with career mode in mind: it takes away the repeat flying,
not the cost or the time. Handy for assembling stations and large ships in orbit.

**This is a beta. Back up your save before installing.**

## Install

Unzip into your KSP folder so that you have `GameData/ReusableLaunchPlatform`. There are no required
dependencies. [StageRecovery](https://github.com/linuxgurugamer/StageRecovery) is recommended: the
funds it recovers from dropped stages lower your route's price.

## Use

1. Put a **Mock Payload** (Payload category, available from the start) on your launcher with a
   decoupler under it. Set its mass, diameter and height to the largest payload you want to carry, and pick a finish. A nose cone takes its share of that height.
2. Launch. Get the Mock Payload into a stable orbit of Kerbin and separate it from every engine.
3. After about 10 seconds the route is certified.
4. Build a payload craft in the VAB, open the toolbar window (orange arrow) and press **Order**, or
   **Order & fly** to time warp to its arrival and switch to it.

## Rules

- **Price:** what the proving flight cost, less what you recovered from it, plus your payload craft.
  Parts recovered later still lower the price.
- **First delivery:** no launch charge, because the proving flight carried only a Mock Payload. When it
  arrives, the spent Mock Payload is removed from orbit, unless it has crew, a probe core or anything
  from another launch attached.
- **Rendezvous:** choose a vessel orbiting near the route's orbit before ordering. If you use
  **Order & fly** (or **Warp & fly**), or are flying next to the target when it arrives, the craft
  comes in about 1 km behind at 8 m/s and passes about 150 m away after two minutes. Otherwise it
  waits about 500 m behind the target. The target is selected
  for you when you first fly the craft. You still do the braking and docking.
- **Time:** a delivery takes as long as the proving flight did.
- **Limits:** the craft must be within the certified mass, diameter and height, and use only
  unlocked parts, including items stored in containers.
- **Crew:** whoever you seat in the VAB travels with the craft. Tourists cannot.
- **Proving:** exactly one Mock Payload. Cheats such as infinite fuel or no crash damage void it.
- **Cancelling:** a pending order can be cancelled for a full refund.

## Optional difficulty

In a save, open **Settings > Difficulty Options > Reusable Launch Platform**. Everything is off to
begin with.

- **Launch price premium:** adds a percentage to every launch price.
- **Launch failure:** the delivery and what you paid are lost, and the crew return safely.
- **Catastrophic failure:** everyone aboard is killed, with the usual reputation penalty.
- **Routes become more reliable:** each successful delivery lowers that route's risk, down to a
  quarter of where it started.

Failures show up at arrival time, and reloading a save made after ordering gives the same result.

## Known limitations

- Kerbin orbit only (or your home planet). No docking delivery: without a rendezvous target the
  craft appears at a random point on the orbit.
- The set-orbit and set-position cheats, and mods that move vessels, are not detected.
- Crew in transit do not count towards the Astronaut Complex limit, and may not receive experience
  for reaching orbit.
- StageRecovery is the only recovery mod supported. FMRS has not been tested.
- Robotics, expansion parts and other part mods have had little testing.

## Settings

`GameData/ReusableLaunchPlatform/Settings.cfg`, read when the game starts: instant delivery, the periapsis
margin, how much recovered funds count and how near a rendezvous target must be.

## Uninstalling

**Let pending deliveries arrive, or cancel them, first.** Kerbals in transit are hidden from the
game's crew lists and would stay hidden without the mod.

## Reporting a problem

Include `KSP.log` from your KSP folder, copied before you restart the game, and say what you were
doing. The mod's lines start with `[ReusableLaunchPlatform]`.

## Building from source

Needs the .NET 8 SDK and a KSP install. Set `KSPDIR` if KSP is not in the default Steam folder.

```
dotnet test tests/ReusableLaunchPlatform.Tests
dotnet build src/ReusableLaunchPlatform -p:Deploy=true    # build and install; close KSP first
powershell -File package.ps1                      # make the release zip in dist/
```

## Licence

[MIT](LICENSE). Not affiliated with the makers of Kerbal Space Program.
