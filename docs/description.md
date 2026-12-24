# Mod page text

Text for SpaceDock. The long description is Markdown and can be pasted as is.

## Short description

Fly a rocket to orbit once, then order deliveries of the same size to the same orbit from the VAB. You still pay for each launch. Recovering your boosters makes it cheaper.

## Long description

Reusable Launch Platform is a mod for Kerbal Space Program 1.12.x. I made it for career mode.

The problem I wanted to solve: when you are building a station or a large ship in orbit, you end up launching the same rocket to the same orbit many times. The first time is fun. The fifth time is mostly waiting and pressing the same buttons in the same order. With this mod, you fly the rocket once, and after that you can order deliveries on that route from the VAB.

You still pay for every launch, and a delivery still takes time. The only thing the mod removes is the repeated flying.

## How it works

1. Build your launcher. Where the payload would go, put a **Mock Payload** (it is in the Payload category and is available from the start), with a decoupler under it.
2. Set the Mock Payload's mass, diameter and height. These are the limits for every future delivery on this route, so set them to the biggest thing you expect to send. You can also choose its color and give it a nose cone. The nose cone counts as part of the height.
3. Fly it to a stable orbit around Kerbin, and separate the Mock Payload from every engine.
4. Wait about 10 seconds. The route is now certified.
5. Later, build only the payload in the VAB, open the mod window (the toolbar button with the rocket and "RLP"), and press **Order**. Or press **Order & fly**, which time warps until it arrives and then switches to it.

## What a delivery costs

The launch price is what your proving flight cost, minus whatever you recovered from it. You also pay for the payload craft itself.

So if you recover your boosters, the route gets cheaper. This works with stock recovery. It also works with StageRecovery, which I recommend but which is not required.

The first delivery on a new route has no launch charge, because your proving flight only carried a Mock Payload. You still pay for the craft. When that first delivery arrives, the mod also removes the leftover Mock Payload from orbit, so it does not stay there as clutter. It leaves it alone if anything important is attached to it.

## Other rules

- A delivery takes the same amount of time as your proving flight did.
- The craft has to fit within the certified mass, diameter and height.
- All of its parts have to be unlocked, including items stored in inventory containers.
- You can send crew, even if the proving flight had none. Tourists cannot be sent.
- There has to be exactly one Mock Payload on the proving flight.
- Using cheats such as infinite fuel during the proving flight voids it.
- You can cancel a pending order and get a full refund.

## Rendezvous

Before you order, you can choose a vessel that is orbiting near the route's orbit. If you warp to the delivery, the craft arrives about 1 km behind that vessel and passes about 150 m from it two minutes later. Otherwise it waits about 500 m behind it. The vessel is selected as your target for you. You still do the braking and docking.

## Optional difficulty settings

These are in the game's Difficulty Options, and they are all off until you turn them on:

- A premium on the launch price.
- A chance that a launch fails. You lose the craft and the money, and the crew return safely.
- A chance of a catastrophic failure, which kills everyone aboard.
- Routes becoming more reliable with each successful delivery.

## What it does not do

- It only does Kerbin orbit (or your home planet, if you use a planet pack). I decided that other planets should still have to be flown.
- It does not dock anything for you. Without a rendezvous target, the craft appears at a random point on the orbit.

## This is a beta

**Please back up your save before installing it.**

Some things have not been tested in game, or have had very little testing. These include spaceplanes and SSTOs, contracts, robotics and expansion parts, other part mods, and FMRS. Kerbals who are in transit do not count towards the Astronaut Complex limit, and they might not get experience for reaching orbit.

**Before uninstalling**, let your pending deliveries arrive or cancel them. Otherwise any Kerbals in transit will stay hidden.

If something breaks, please send me your `KSP.log` (copy it before you restart the game, because restarting overwrites it) and tell me what you were doing when it happened.

The source code is [on GitHub](https://github.com/CWinicki/ReusableLaunchPlatform). The license is MIT.
