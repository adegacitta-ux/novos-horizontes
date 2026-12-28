# Hunting and Fishing Tool Roles

Status: proposed gameplay direction approved for implementation planning.

## Design goals

Tools must create distinct choices rather than being interchangeable bonuses. Their roles should be legible in the world, have different costs and risks, and respect wildlife and shoal recovery.

## Hunting

### Bow and arrows
- Primary active hunting tool for rabbits and other small, quick terrestrial prey.
- Uses a ranged hunting approach: stalking, aiming and shooting, followed by tracking/retrieval.
- Requires crafted bow and a limited supply of arrows; ammunition must be represented as a real resource or durability cost, not infinite free shots.
- Higher potential success than improvised close-range hunting when the hunter has the relevant skill.
- Does not replace traps for passive food gathering.

### Traps
- Passive capture method for small animals, especially rabbits.
- Takes time to set and check; can fail and should not guarantee a catch every cycle.
- Requires placement in suitable habitat and may be checked by a resident autonomously.
- Avoid placing traps so densely that they exhaust the population.

### Spear
- Close-range defense and hunting tool for larger or dangerous animals.
- Retains its existing role in wolf defense; should not become the best universal rabbit weapon.

## Fishing

### Fishing rod
- Individual fishing: one fisher works a shoreline spot and catches fish one at a time.
- Lower setup/material cost and accessible early.
- Performance depends more strongly on fisher skill and time.
- Should remain useful when only a small amount of fish is available.

### Net
- Group/volume fishing: several fish can be harvested per work cycle or a larger haul can be carried.
- Higher material/crafting cost and more setup/workers.
- Best for replenishing community food stores, but heavy use depletes shoals faster and should trigger existing sustainability feedback.
- Does not replace the rod for small-scale, flexible fishing.

## Current implementation gap

The current domain has ToolKind.FishingRod and ToolKind.Net, and shoal gathering is already modeled around fish spots. However, the inspected flow selects the fish-spot gather behavior without a distinct rod-vs-net catch model. The rod is not yet a clearly separate individual-fishing activity. Rabbit hunting currently relies on the generic prey/weapon matching rules; a dedicated bow-and-arrow tool and ammunition lifecycle do not yet exist.

## Implementation sequence

1. Add explicit weapon/tool rules for bow and arrow, and map rabbits to the bow rather than making spear the default rabbit weapon.
2. Add arrow inventory or a clear, finite durability/ammunition abstraction; test depletion, crafting and save/load.
3. Split fishing work outcomes: rod catches individually at a slower/skill-sensitive rate; net produces larger hauls with higher shoal impact and appropriate equipment requirements.
4. Add distinct work poses/props and concise knowledge-panel explanations so the player can see which method is being used.
5. Add trap placement/checking as a later passive-hunting feature, with habitat and population safeguards.

## Balance and acceptance criteria

- No tool is strictly superior in every situation.
- Rod and net produce observably different work and yields.
- Bow hunting has a real ammunition cost and does not permit infinite shooting.
- Rabbits remain able to reproduce; hunting pressure cannot silently erase a species without warning.
- Existing spear/wolf-defense behavior remains intact.
- Tests cover yields, costs, depletion, wildlife population effects, and snapshot round-trips.
- Human playtest confirms that players understand the differences without reading a long manual.

## Scope boundaries

This document does not claim the new mechanics are implemented. It establishes the intended behavior and a testable sequence. Changes to saves, resource schemas, economy, or combat should be reviewed in implementation PRs with migration and balance notes.
