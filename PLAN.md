# Reusable Launch Platform: build plan


## 1. What the mod does

Fly a launcher once with a mock payload of a chosen mass and size. If it reaches orbit, that flight becomes a **certificate**. Later, any craft that fits within the certificate can be ordered from the VAB and appears in that orbit for the price of the flight, minus what you recovered.

It is aimed at stock and stock-alike career mode, so nothing should be cheaper or easier than flying it yourself. Only the repetition goes away.

### MVP scope

| In | Later |
|---|---|
| Configurable mock payload part | Recovery discounts beyond stock and StageRecovery |
| Proving flight, KSC to Kerbin orbit | Other bodies, docking delivery |
| Order delivery from the VAB | Choosing LAN or rendezvous timing |
| Crew delivery | Booster refurbishment cost and turnaround |

## 2. Rules

**Certificate contents:** name, body, apoapsis, periapsis, inclination, maximum payload mass, maximum diameter and height, launch cost, recovered value, flight duration, `launchID`.

**A proving flight passes when:**
- It started on the pad or runway with exactly one mock payload.
- The mock payload separated from every engine, with periapsis above the atmosphere (plus a small margin), and stayed that way for about 10 s.
- No cheats were active during the flight.

Revert and quickload need no special handling: the run state is saved in the game save and rewinds with it.

**Price of a delivery:** `launch cost - recovered value + payload craft cost`. The mock payload itself is left out of both launch cost and recovered value.

Each newly certified route has one prepaid delivery: the first order pays for the payload craft only.

**Delivery takes time:** the order completes after the proving flight's duration. A settings option can make it instant.

**A delivery is allowed when** the craft in the VAB:
- has mass (fuel included) no greater than the certificate's,
- fits inside its diameter and height,
- carries no tourists,
- uses only unlocked and purchased parts,
- and you can afford it.

## 3. Code

One C# class library targeting .NET Framework 4.7.2, referencing the DLLs in `KSP_x64_Data\Managed`. The .NET 8 SDK already on this machine can build it with the `Microsoft.NETFramework.ReferenceAssemblies` package.

```
src/ReusableLaunchPlatform/
  Core/                      plain C#, no Unity, unit tested
    Certificate.cs
    DeliveryOrder.cs
    Envelope.cs              fit check
    Pricing.cs
    OrbitSpec.cs
  Parts/
    ModuleMockPayload.cs
  Game/
    RouteScenario.cs         ScenarioModule: saves certificates, runs, orders
    ProvingRunTracker.cs     flight scene state machine
    RecoveryLedger.cs        credits recoveries to a launchID
    PayloadInspector.cs      mass, cost, bounds of the VAB craft
    VesselSnapshotter.cs     VAB craft -> part ConfigNodes
    OrbitSpawner.cs          part ConfigNodes -> vessel in orbit
    DeliveryProcessor.cs     completes due orders
  UI/
    EditorRouteWindow.cs     VAB: list certificates, check fit, order
    FlightRunWindow.cs       proving flight status and checklist
    ToolbarButton.cs         stock ApplicationLauncher
  Compat/
    StageRecoveryBridge.cs   optional, found by reflection
tests/ReusableLaunchPlatform.Tests/
```

### 3.1 Mock payload (`ModuleMockPayload`)
- Editor sliders for diameter, height and mass.
- Implements `IPartMassModifier`, `IPartSizeModifier`, `IPartCostModifier`.
- Rescales the model and collider, moves the attach nodes, and regenerates drag cubes. The drag cubes are easy to miss and they change how the ascent flies.
- Settings lock at launch.
- No resources, no crew, near-zero cost. Separation uses an ordinary stock decoupler.

### 3.2 Proving flight (`ProvingRunTracker`)
States: `Armed -> Delivered -> Certified`, or `Failed`.
- Arm at launch: record `launchID`, start time, cost of every part and resource, mock payload settings.
- Watch separation events and the mock payload's orbit.
- On delivery, record the orbit and duration and ask for a route name.

### 3.3 Recovery credit (`RecoveryLedger`)
Every part keeps the `launchID` of its launch, so any later recovery of those parts can be credited to the right certificate. That covers a booster recovered minutes later and an upper stage deorbited a week later, with no "finish" button.
- Stock: `GameEvents.onVesselRecoveryProcessing`.
- StageRecovery: `APIManager.instance.RecoverySuccessEvent`.

### 3.4 Ordering and spawning
1. **In the VAB**, snapshot the live craft into part ConfigNodes (`ProtoPartSnapshot`), charge funds (`Funding.Instance.AddFunds`), and store the snapshot in the order. Editing or deleting the craft file afterwards changes nothing.
2. **When due** (space center, tracking station or flight), build the vessel with `ProtoVessel.CreateVesselNode`, give it new part IDs and a new `launchID`, and `Load` it into `flightState`.
3. Place it at a random point on the certified orbit, away from other vessels, and post a stock message.

## 4. Other files

```
GameData/ReusableLaunchPlatform/
  Plugins/ReusableLaunchPlatform.dll
  Parts/MockPayload/mockPayload.cfg
  Localization/en-us.cfg
  Textures/toolbar.png
  Settings.cfg                 delay on/off, orbit margin, refurbishment factor
  ReusableLaunchPlatform.version
```

No art is needed for the MVP: the mock payload can rescale a stock cylinder model.

Also: `.gitignore`, `README.md`, `LICENSE`, and a build step that copies `GameData` into the KSP folder. No KSP DLLs in the repository.

## 5. Milestones

Each one ends with something you can test in game.

| # | Work | Done when |
|---|---|---|
| 0 | Project skeleton, build and deploy | A log line from the mod appears in `KSP.log` |
| 1 | **Spike:** snapshot a multi-part VAB craft and spawn it in orbit from a debug button | It survives loading, staging, resources and save/reload |
| 2 | Mock payload part | Sliders change mass and size; it flies and decouples normally |
| 3 | Scenario persistence and proving flight | A flown mission produces a certificate that survives reload |
| 4 | VAB window and delivery orders | **MVP:** certified route delivers a payload and charges funds |
| 5 | Recovery credit, stock and StageRecovery | Recovering a booster lowers the route price |

Milestone 1 comes first because everything depends on it and it is the least certain part.

## 6. Testing

- Unit tests for `Core/`: fit limits, pricing, orbit validation.
- Manual checklist in a scratch career save: revert and quickload during a proving flight, save/reload with a pending order, insufficient funds, oversize payload, satellite contract completion by a delivered craft.

## 7. Risks

| Risk | Handling |
|---|---|
| Spawned vessels explode, lose resources or misbehave | Milestone 1; test docking ports, fairings, solar panels, robotics |
| Contracts may not accept a spawned craft | Fresh `launchID`, fire the normal creation events, test early |
| Stock deletes dropped stages in atmosphere before you can land them | Use StageRecovery (already installed) for MVP |
| FMRS reloads earlier saves, which may rewind route data | Treat as unsupported until tested |
| Part mods that change mass or cost | Read values through the live part, not the part config |

## 8. Prior art

**Routine Mission Manager** is the closest existing mod: it repeats flights you have already flown, ending in a docking. This plan differs by certifying a mass and size envelope that any payload can use. **StageRecovery** already handles parachute and powered recovery of dropped stages, so the MVP builds on it instead of copying it.

## 9. What has been checked

Checked against the installed game: KSP is 1.12.5 build 3190; the `ProtoVessel`, `ProtoPartSnapshot`, `Funding`, `GameEvents` and modifier interface members named above exist; StageRecovery 1.9.8 exposes `APIManager.RecoverySuccessEvent`.

Not yet checked: that the spawning approach works from the VAB, how StageRecovery fills its event values, contract behaviour, and FMRS compatibility.
