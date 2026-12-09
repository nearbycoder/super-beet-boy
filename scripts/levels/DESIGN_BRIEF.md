# Super Beet Boy level design brief (W2–W20)

Super Beet Boy is an original 2D platformer, with a Metroidvania flavour, starring a beet hero. It has 20 handcrafted worlds chained west to east, and you leave a world by walking off its east edge (or its west edge to go back). The game logic is a deterministic C# sim in `SuperBeetBoyUnity/Assets/Scripts/Sim/`. A planning bot in `Sim/Bot/` plays every world and scores how fun it is. **Your job is to author whole, fun, varied levels as ASCII, and prove them with the bot.**

## Files

- Write `scripts/levels/wXX.py` (copy the style of `scripts/levels/w01.py`), then run `python3 scripts/levels/wXX.py`. That writes `SuperBeetBoyUnity/Assets/Resources/Levels/wXX.txt`.
- Helper API: `scripts/levelkit.py`. Coordinates have y going **up**, with y=0 the bottom row. `ground(x0,x1,top)` fills the columns so that their walkable surface is at y=top. Entities go *on* the surface, e.g. `put(x, top, '1')`.
- The full tile legend is in the header comment of `Sim/LevelData.cs`. Enemies use slots `1`-`9`, mapped by the `enemies="1=0 2=5"` header to indices in `WorldCatalog.Enemies` (`Sim/WorldCatalog.cs`). Use the enemies that fit the biome, and at least 3 different types per world.
- World list, gimmicks, relic worlds and boss worlds: `WorldCatalog.BuildWorlds()`. Bosses are in `Sim/WorldSim.Boss.cs`.
- **Do NOT edit any `.cs` file, `levelkit.py`, `render_level.py`, or any level file outside your assigned worlds.** Other agents are working in parallel on other worlds and on the Unity code. If you hit a sim bug or limitation, work around it in level design and report it in your final message.

## Tools (run from the repo root)

```
scripts/simcli.sh phys                          # measured jump physics
scripts/simcli.sh check N                       # parse world N: errors + content counts
scripts/simcli.sh world N                       # expert bot plays world N (progress = everything earned before world N)
scripts/simcli.sh world N --mode casual         # human-like noisy bot (the fun/fairness judge)
scripts/simcli.sh world N --verbose             # objective log
scripts/simcli.sh world N --no-medallion        # skip medallion hunting
scripts/simcli.sh world N --powers 1111111 --key   # all powers + root key (proves backtrack medallions are reachable)
scripts/simcli.sh world N --from-east           # enter from the east (Q) and go west: backtracking must work too
scripts/simcli.sh world N --trace --trace-file /tmp/x.csv   # frame,world,x,y,hearts,(boss x,y,state,hp,awake)
scripts/simcli.sh reach N [--powers mask] [--to x,y]        # ASCII reachability overlay of the nav field
python3 scripts/render_level.py SuperBeetBoyUnity/Assets/Resources/Levels/wXX.txt   # PNG preview with real art -> assets/previews/levels/wXX.png
```

Look at your rendered PNG with the Read tool. It is the best check that the level reads well. The `--powers` mask is a binary string, with bit i meaning PowerType i: 1 Whip, 2 Dash, 3 Chili, 4 Aqua, 5 Drill, 6 Cape. So `0100011` = Whip + Drill, written right to left. Bit 0 is always on.

## Physics (measured)

- Walking full jump: 3.97 tiles high, 4.95 far. Running full jump: 4.29 high, 8.25 far. Running tap jump: 2.4 high, 4.8 far.
- Walls ≤3 high are walkable. Gaps ≤5 are comfortable, 6–7 need a run.
- Player is 0.72 × 1.30 tiles. Springs launch about 10 tiles.

## Powers and progression (the critical path MUST respect this)

| Relic | Earned in | Opens / enables |
|---|---|---|
| Briar Whip | W3 | `V` gates, `t` thorns, `O` hooks (zip), breaks `B` |
| Acorn Drill | W5 | `R` gates, `r` cracked rock, drill dive |
| Dewdrop Aqua | W7 | `w` deep water (swim down; without Aqua you're pushed up), bubble shot |
| Chili Flame | W10 | `F` gates, `i` ice blocks, fireballs |
| Comet Dash | W13 | `Y` gates, `c` crystal, air dash (+~4 tiles of reach) |
| Maple Cape | W15 | glide, `|` updrafts (hold jump to rise) |
| Root Key | W19 (`k`) | `K` gates |

- In world N, the west→east main path may only need powers from relic worlds **before** N, plus that world's own relic **after** it is collected there. That makes the relic world a lock-and-key showcase: get the relic, then immediately use it to leave.
- Each world (W1–W19) has **exactly one `M` medallion**. Put many of them behind a gate or obstacle that needs a *later* power, which creates backtracking. Some can be pure skill or secret challenges. Every medallion must be reachable with `--powers 1111111 --key`.
- Bricks `B` break with any non-Aqua power, and you can head-bump `?` blocks.
- Both `P` (west entry, near x=3) and `Q` (east entry, near width-4) are required. The path must work in both directions with the powers available at that point. Test with `--from-east`.
- Place `@` checkpoints about every 50–70 columns, plus one right before any boss arena.
- Use 2–4 `!` signs per world, with short, original story or hint text (no references to other franchises). Use them to teach each new mechanic. The `signs=[...]` list order equals the left-to-right order of the `!` tiles.

## Boss arenas (W4, W8, W12, W16, W20)

Build the arena exactly like the validated test arena below, with x offsets relative to your own arena. All 5 bosses are proven fair in this geometry, so don't change its proportions.

```
L.ground(A, A+35, g)                  # flat floor, surface y=g, from arena-left A to A+35
L.put(A, g+13, '['); L.put(A+35, g+13, ']')   # bounds markers (the doors close these columns while the fight runs)
L.rect(A-2, g+14, A+37, g+15)         # ceiling 14 above the floor
L.row(A+10, g+4, "====="); L.row(A+20, g+4, "=====")   # two one-way perches
L.put(A+25, g, 'Z')                   # boss spawn on the floor
```

- The `[`/`]` columns must be **empty** from the floor up to the ceiling; they become doors while the boss is awake. Leave a normal corridor in and out of the arena (west and east), with the `@` checkpoint just before it.
- W20's arena is the finale. Put a `K` Root-Key gate on the path before it. Defeating the Wither Court wins the game, so W20 needs no `Q`... but include `Q` anyway for the parser, at the far east.

## Fun targets (the report flags these)

- Expert bot: CLEARED, 0 deaths and 0 falls (UNFAIR otherwise), no "stuck" lines, ≥12 jumps, 30–160 s (220 s for boss worlds).
- Casual bot: CLEARED. Damage per minute ≤ 1.5 + act×1.2 (acts: W1-4=1, W5-8=2, W9-12=3, W13-16=4, W17-20=5). Deaths ≤ 1 + act/2.
- Engagement ≥ 70%, and no quiet stretch over 5 s. Keep enemies, coins, blocks or set pieces arriving regularly.
- Width 160–260 columns. Height is 18 for flat worlds; vertical worlds (e.g. the W17 tower, W15 canopy) can be taller, up to about 60.
- Each world should feel distinct: its gimmick is the star. Introduce the gimmick safely, then develop it, twist it, and finish with a climax. Use coin arcs to show jump lines, `?`/`H`/`U` blocks as rewards, `g` gems as bonus collectibles off the beaten path, and `*` hearts sparingly before hard parts.
- Movers `m`/`n`, crumble `x` (falls after you stand on it), springs `S`, hooks `O` (whip zip, range 5.5), water `~`, deep water `w`, lava `L` and spikes `^` are all available. Lava and pits cost a heart and respawn you on safe ground; spikes hurt.

## Done means

For each of your worlds:

1. `check N` shows errors=0.
2. `world N` (expert) and `world N --mode casual` are CLEARED with the targets above.
3. `world N --from-east --no-medallion` is CLEARED (it exits west).
4. `world N --powers 1111111 --key` gets the medallion (`medallion=yes`).
5. You have looked at the rendered PNG.

In your final message, report per world: the theme and set pieces, the medallion's location and requirement, and the RESULT lines (expert, casual, from-east, all-powers). Also report any sim/bot bugs you worked around.
