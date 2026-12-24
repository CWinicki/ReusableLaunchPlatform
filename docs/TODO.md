# Manual testing TODO (0.1.0)

Use a scratch career save. `debugTools = true` in the installed `Settings.cfg` gives a free
"fly this craft in orbit" button, which helps with arrival tests but skips pricing and ordering.
After any failure, copy `KSP.log` before restarting KSP.

## Main loop (do these first)

- [ ] Prove a route: one Mock Payload, stable orbit, separated from engines. Certified after about 10 s.
- [ ] Route price equals proving cost minus recovered funds.
- [ ] First order has no launch charge (craft cost only). The second charges the launch price.
- [ ] **Order**: funds taken, order listed, craft arrives after the proving flight's duration.
- [ ] **Order & fly**: warps and switches to the craft. Try a long route (the warp slowing down broke this before).
- [ ] **Warp & fly** on a pending order at the Space Center.
- [ ] Changing warp yourself during a jump calls it off, and the order stays pending.
- [ ] Cancel an order: full refund, crew returned, free delivery restored if it was used.
- [ ] Delivered craft matches the VAB build: staging, symmetry, action groups, resources, decouplers.

- [ ] Very large craft (several hundred parts): note any hitch on ordering and arrival, and whether it loads without shaking or breaking.

## Rendezvous

- [ ] The target list shows the right vessels in the VAB, including one launched this session.
- [ ] **Order & fly**: closest pass is about 150 m, about 2 minutes after arrival.
- [ ] **Order** then visit later: craft is about 500 m from the target and not drifting.
- [ ] Arrival while flying the target: approach happens in view, nothing collides.
- [ ] Two deliveries to the same target do not appear on top of each other.
- [ ] Target removed or moved before arrival: delivered to the route orbit, with a message.
- [ ] A vessel outside the margins is not listed.
- [ ] The target is selected on the navball when first flying the delivered craft, including after saving and reloading.

## Difficulty settings

- [ ] The section appears in Difficulty Options, in a new game and an existing save, and values persist.
- [ ] Premium shows in the route price and is what gets charged.
- [ ] Failure (set 20%, reload before ordering to retry): no craft, no refund, crew available again.
- [ ] Catastrophe (set 10%): crew dead or respawning, reputation drops.
- [ ] A failure during **Order & fly** stops the warp.
- [ ] Risk shown in the window falls after each successful delivery.

## Crew

- [ ] Crewed delivery from an uncrewed proving flight: crew arrive in the seats chosen.
- [ ] Kerbals in transit cannot be assigned to another flight.
- [ ] Delivered Kerbals can EVA, return and be recovered. Check whether they gain experience.
- [ ] Tourists are refused.

## Cleanup of the proving vessel

- [ ] First free delivery removes the spent Mock Payload.
- [ ] It is kept if it has crew, a probe core or a part from another launch attached.

## Rules and limits

- [ ] Craft over mass, diameter or height is refused with a reason.
- [ ] Locked part is refused, including one stored in a container.
- [ ] Items stored in containers arrive with the craft.
- [ ] Not enough funds is refused.
- [ ] Two Mock Payloads gives a warning and no route.
- [ ] A cheat during the proving flight voids it.

## Recovery

- [ ] StageRecovery: dropped stages lower the price, counted once.
- [ ] Without StageRecovery: mod loads cleanly, stock recovery lowers the price.
- [ ] Recovering a stage after certification still lowers the price.

## Mock Payload part and UI

- [ ] Each finish (White, Banded, Striped, Silver) renders correctly.
- [ ] Nose cone from 0 to 100%: shape, attached parts, drag and collisions look right.
- [ ] Toolbar icon is sharp. Window collapse, grouping, sorting, rename and delete work. F2 hides it.

## Saves and install

- [ ] Routes and pending orders survive save, quit and reload.
- [ ] Quicksave and quickload during a proving flight.
- [ ] Clean install from the release zip with no other mods.

## Untried

- [ ] SSTO spaceplane with the Mock Payload in a cargo bay (doors, drag, release).
- [ ] Contracts with a delivered craft (station, satellite).
- [ ] Robotics and expansion parts, other part mods.
- [ ] FMRS.
