# Super Beet Boy: 5 stages of performance and quality optimization

Every number below was measured in this repo with the tools in `scripts/` and `SuperBeetBoyUnity/Assets/Tests/PlayMode/PerfBenchmark.cs`.
Raw data is in `perf/*.json`. "Before" and "after" were measured on the same levels unless the table says otherwise.

| Tool | What it measures |
|---|---|
| `scripts/simbench.sh <label>` (`BENCH_ASYNC=150` for live-bot mode) | The engine-free simulation and bot under .NET 6. It reports sim step cost, allocations, bot CPU per simulated second, the worst single bot frame, and how many frames go over 8 ms. |
| `PerfBenchmark` PlayMode test (`SBB_BENCH_LABEL`, `SBB_BENCH_ASYNC`, `SBB_BENCH_FRAMES`) | The full Unity game loop with the bot playing every world, one 60 Hz sim step per rendered frame. It reports frame time (avg / p95 / max), GC per frame, presentation cost, resident sprite sheets and memory. |
| `scripts/simcli.sh play --mode both --report perf/funreport` | Two bots (Expert and Casual) play the whole game and write a fun and fairness report. |

---

## Stage 1: Bot planning spikes (attract mode and F8 autopilot)
**Problem.** The bot plans with an A* search over cloned simulations. The title screen's attract-mode bot and the F8 autopilot ran a full search in one frame, which caused visible hitches.

**Fix.** The search is now time-sliced:
- `BotPlanner.Begin/Continue/FinishWithBest` make the search resumable.
- `BotPilot.asyncBudget` makes the bot plan ahead from the *exact* predicted state at the end of its queued inputs. This works because the sim is deterministic.
- Each frame does at most 150 expansions, capped at 2.5 ms of wall time.
- On world entry the bot idles for 12 frames while the first plan is computed in the background.
- If a search runs late, the bot uses the best partial plan found so far instead of stalling.
- The headless CLI and tests still plan synchronously (`asyncBudget = 0`), so the bot remains a deterministic test oracle.

| Metric (final levels, .NET simbench) | Sync (before) | Async (after) |
|---|---:|---:|
| Worst single bot frame | 138.1 ms | **19.7 ms** |
| Frames over 8 ms (all 20 worlds) | 959 | **48** |
| Bot CPU per simulated second | 76.3 ms | 65.9 ms |

| Metric (in Unity, Mono, bot plays every world) | Sync | Async |
|---|---:|---:|
| Worst frame | 597.8 ms | **13.8 ms** |
| Average frame | 8.5 ms | 3.0 ms |

## Stage 2: Allocations and the per-frame presentation path
**Fixes.**
- `WorldSim.CloneInto` and a planner node pool recycle retired search states. The planner no longer allocates a new world copy per node, and the pool holds at most 4096 states.
- `LevelView` reuses its dirty-chunk buffer instead of allocating one whenever a tile changes.
- Presentation is now timed separately (`GameManager.PresentMsLastFrame`): sync for level, entities, FX, camera and HUD costs about **0.03 ms per frame** on average and 0.4 ms at worst.

| Metric | Before | After |
|---|---:|---:|
| Bot CPU per simulated second (sync, same levels) | 95.2 ms | 88.8 ms (−7%) |
| GC allocated per frame while the bot plays (Unity) | 221 KB | **103 KB** |
| Mono heap after a 20-world run (Unity) | 45.3 MB | **29.8 MB** |
| Sim step / steady-state allocation | 0.34 µs, 0 B | 0.33 µs, 0 B |

The determinism check covers the pooled clone. Pooled and unpooled runs produce identical frame counts on every level that wasn't being edited during the comparison, and `SimulationIsDeterministic` passes.

## Stage 3: Texture residency
**Fix.** `AssetRegistry.FocusWorld` runs on each world change:
- It preloads exactly the sheets the new world uses: its tiles, its enemies, its boss and the shell frames. This removes mid-level load hitches.
- It destroys the sprites from every other world and enemy sheet and unloads their textures.
- Hero and item sheets stay resident.

| Metric | Before | After |
|---|---:|---:|
| Sheets resident after visiting all 20 worlds | up to 58 (every sheet ever seen) | **12–17** (current world only) |
| Estimated standalone VRAM for sheets (BC3/DXT5, ~1 MB per 1024² sheet) | ~60 MB | **~17 MB** |

The editor's graphics-memory counter barely moves (57.5 MB in both runs) because the editor keeps imported assets cached. The resident-sheet count is the reliable figure here.

## Stage 4: Startup time and download size
**Fixes.**
- Music loops are now synthesized when first played (`AudioSynthEngine.GetMusicClip`) instead of all eight at boot.
- Removed unused packages and modules: Purchasing, Analytics, Collab, AI Navigation, Timeline, Multiplayer Center, XR, Tilemap, Terrain, Cloth, Vehicles, Wind, Video, Particle System, Vector Graphics and others.
- WebGL now uses Medium managed stripping, size-optimized IL2CPP code generation and Brotli compression. The JS decompression fallback stays on, so GitHub Pages can serve the files without special headers.
- `SBB_WEBGL_OPT=0` reproduces the old settings, which is how the "before" build was made.

| Metric | Before | After |
|---|---:|---:|
| Boot (bootstrap, title, attract mode) | 173 ms | **28 ms** |
| WebGL `wasm` | 9.97 MB | **5.07 MB** (−49%) |
| WebGL `data` | 9.36 MB | 8.25 MB |
| **WebGL total download** | **19.47 MB** | **13.52 MB (−31%)** |

## Stage 5: Gameplay quality, driven by the bot fun report
All 20 worlds were rebuilt against `scripts/levels/DESIGN_BRIEF.md`. The bots then played the full game repeatedly, and each flag in the fun report was fixed in the simulation or in the level.

**Physics and exploit fixes found by the bots:**
- The hero could rise through a 1-tile ceiling once their head was embedded in it (for example after a lift carried them up).
- Chaining sideways drills in mid-air let the hero hover. Each jump now allows one air drill, and the hero sinks slowly during it.
- The hero could hop over gates and tower walls above the map's top row. Top-row walls now extend upward.
- The checkpoint trigger was 1.8 tiles tall, so jumping past a crystal often missed it. It is now a tall column.
- Fast travel now lands at the shrine nearest the world's entrance, not whichever shrine was parsed first.

**Bot fixes:**
- Progress tracking now resets when the objective changes, so the bot no longer reports false "stuck" after grabbing a relic or the key.
- The planner's state key now includes the air-drill flag.

**Gamepad fix:** RB both walked and switched power. Walk is now Y only.

**Level changes:**

| World | What changed |
|---|---|
| W1 | The tutorial ran 24 s. It is now 33 s: a moving-platform meadow, a crumble-bridge lesson, rolling hills and a second shrine. The two new gaps have shallow floors. The sign text now matches the controls. |
| W3 | Act-1 Casual damage averaged about 3/min over the 2.7 cap. Added a stepping branch over the bramble carpet and removed the thorn ceiling in the hedge tunnel. Average over 6 seeds is now about 1.2/min. |
| W4 | Thicket Titan HP 5 → 4. Added a heart block on an arena perch. The final run has 0 Casual deaths. |
| W16 | The medallion was unreachable via fast travel, so the spring moved out from under the cloud platform. Casual players averaged 3.8 falls per run; one-way catch clouds in the glide gaps bring that to 1.2. |

| Full-game result | First full playthrough | Final |
|---|---:|---:|
| Expert: medallions | 18 / 19 | **19 / 19** (all) |
| Expert: relics, bosses | 6/6, 5/5 | 6/6, 5/5 |
| Casual: deaths across the whole game | 1 | **0** |
| Casual: total game time | 882 s | 851 s |
| Worlds with a fun-report flag | 5 | 4 (all minor: one NAV retry or ≤0.1/min over a cap) |
| Average world score | 96.7 | 97.0 |

**Tests:**
- EditMode 5/5: levels parse, art loads, determinism, the Expert bot clears W1, save round-trip.
- PlayMode 4/4: hero physics and view, every world builds and renders, steady-state frame cost, title/attract and HUD capture.
