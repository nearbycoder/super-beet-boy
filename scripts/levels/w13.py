import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
from levelkit import Level

# World 13 - Clockwork Conservatory. Brass gear platforms (m / n) carry you through a steam-driven
# greenhouse: a safe first gear over a beetle trench, a gear-lift switchback, a hanging gear over the
# terrace chasm, the twin-lift clock tower and a gear chain. Then claim the Comet Dash on its pedestal and
# use it at once on the upper gantry: crystal pane, dash gap, crystal (Y) gate, and a crystal display case.
# Under the gantry runs a boiler corridor: a dead end eastbound, but the gantry holes drop into it, so a
# missed dash costs no heart and the way back west never needs the Dash.
# Medallion: in the dome above the first gear trench, up a steam updraft (Maple Cape, W15).
L = Level(256, 18)

# --- A: Entry hall --------------------------------------------------------------------------
L.ground(0, 20, 3)
L.put(3, 3, 'P')
L.put(6, 3, '!')                               # sign 0: gears
L.row(9, 7, "?B?")
L.coins_arc(12, 4, 5, rise=2)
L.put(16, 3, '1')                              # Brass Cog-Beetle (spiky: don't stomp)
# --- B: first gear over a shallow beetle trench (safe to learn on) ------------------------------
L.ground(21, 34, 1)
L.put(27, 2, 'm')                              # horizontal gear platform (top at y=3)
L.put(23, 1, '1'); L.put(32, 1, '1')           # Cog-Beetles patrol the trench floor
L.coins_arc(21, 5, 6, rise=1); L.coins_arc(29, 5, 6, rise=1)
# medallion dome: a steam vent (updraft, Maple Cape) rises through a hole in the dome floor
L.vline(28, 1, 15, '|')
L.rect(23, 13, 33, 13); L.clear(28, 13, 28, 13)
L.rect(23, 14, 23, 16); L.rect(33, 14, 33, 16); L.rect(23, 17, 33, 17)
L.put(25, 14, 'M'); L.put(31, 14, 'g'); L.put(30, 14, 'o'); L.put(26, 14, 'o')
# --- C: gear-lift switchback: east along the floor, west along shelf A, east along shelf B ----------
L.ground(35, 62, 2)
L.rect(37, 6, 37, 17)                          # switchback building: west wall (floor corridor runs under it)
L.rect(38, 6, 57, 7)                           # shelf A (surface 8)
L.rect(44, 12, 62, 13)                         # shelf B (surface 14)
L.put(42, 2, '2')                              # Chargin' Cob down the floor corridor
L.row(46, 2, "ooooo")
L.put(53, 2, '1')
L.put(60, 1, 'n')                              # lift 1: floor 2 -> shelf A 8
L.coins_arc(48, 8, 7, rise=0)
L.put(51, 8, '4')                              # Acorn Bomber on shelf A
L.put(40, 8, 'n')                              # lift 2: shelf A 8 -> shelf B 14
L.put(49, 14, '@')
L.row(52, 14, "o.o.o.o")
# --- D: terrace gardens (surface 14): hanging gear over a chasm ---------------------------------------
L.ground(63, 66, 14)
L.put(72, 13, 'm')
L.coins_arc(67, 16, 12, rise=1)
L.ground(79, 82, 14)
L.put(80, 14, '1')
L.ground(83, 84, 11)                           # steps down to the east wing
# --- E: east wing (surface 8): gear shuttle, twin-lift clock tower, gear chain ------------------------
L.ground(85, 96, 8)
L.put(88, 8, '!')                              # sign 1: lifts
L.put(92, 8, '2')
L.row(90, 12, "?H?")
L.put(103, 7, 'm')                             # shuttle over the chasm 97..110
L.coins_arc(97, 10, 14, rise=2)
L.put(104, 13, '3')                            # Wisp Lantern
L.ground(111, 119, 8)
L.put(114, 8, '4')
L.put(118, 7, 'n')                             # clock tower west lift (8 -> 14)
L.ground(120, 124, 15)                         # clock tower (surface 15)
L.row(120, 15, "ooooo")
L.put(122, 15, '1')
L.ground(125, 131, 8)
L.put(126, 7, 'n')                             # east lift (for the way back west)
L.put(130, 8, '@')
L.put(134, 7, 'm')                             # gear chain: two shuttles either side of a brass pillar
L.ground(140, 141, 8)
L.put(144, 7, 'm')
L.coins_arc(132, 10, 8, rise=1); L.coins_arc(142, 10, 8, rise=1)
L.put(141, 13, '3')
L.ground(150, 153, 8)
L.ground(154, 155, 5)                          # steps down into the relic hall
# --- F: relic hall ----------------------------------------------------------------------------------
L.ground(156, 172, 3)
L.put(157, 3, '!')                             # sign 2: Comet Dash
L.ground(163, 165, 4)
L.put(164, 4, '$')                             # Comet Dash on its pedestal
L.coins_arc(159, 5, 11, rise=2)
L.put(170, 2, 'n')                             # gear lift up to the gantry (3 -> 9)
# --- G: upper gantry (surface 8) over the boiler corridor (floor 2) ---------------------------------
L.rect(173, 6, 234, 7)                         # gantry deck = corridor ceiling
L.ground(173, 234, 2)                          # boiler corridor floor (6 below the deck: no climbing out)
L.ground(235, 255, 8)                          # east exit sits on the gantry level (corridor dead-ends)
L.vline(178, 8, 10, 'c'); L.rect(178, 11, 178, 17)   # crystal pane: dash straight through it
L.coins_arc(174, 9, 4, rise=0)
L.put(181, 8, '1')
L.clear(185, 6, 192, 7)                        # dash gap (a miss drops into the corridor, no harm done)
L.coins_arc(184, 9, 10, rise=2)
L.put(197, 8, '2')
L.vline(203, 8, 10, 'Y'); L.rect(203, 11, 203, 17)   # crystal gate
L.put(206, 12, '3')
L.clear(210, 6, 217, 7)                        # gear shuttle over the second boiler vent
L.put(213, 7, 'm')
L.coins_arc(209, 10, 10, rise=1)
L.row(221, 12, "?U?")
L.vline(225, 8, 9, 'c'); L.vline(229, 8, 9, 'c')   # crystal display case: dash in for the gem
L.hline(225, 229, 10, 'c')
L.put(227, 8, 'g')
L.put(232, 8, '4')
# boiler corridor: coins and a beetle, dead end at the east wall
L.row(175, 2, "ooo"); L.row(197, 2, "ooo"); L.row(221, 2, "ooooo")
L.put(201, 2, '1')
# --- H: exit ------------------------------------------------------------------------------------------
L.clear(240, 0, 245, 7)                        # sunken garden: dash across, or hop down and out
L.ground(240, 245, 5)
L.put(242, 5, '1')
L.coins_arc(239, 10, 8, rise=1)
L.put(249, 8, '!')                             # sign 3: onward
L.put(252, 8, 'Q')

L.save("w13", "Clockwork Conservatory", enemies="1=15 2=21 3=27 4=4", par=140, signs=[  # ordered as the parser numbers them: bottom row first, then left to right
    "Brass gears carry the gardeners around. Ride them, but mind the Cog-Beetles: their backs are spiked!",
    "The Comet Dash! Press Power to streak forward, even in mid-air. It shatters crystal panes and crystal gates.",
    "Gear lifts rise and sink on their own. Hop on as one comes down to meet you.",
    "Beyond the glass dome glow the Amethyst Crystal Mines. Keep that Dash ready!",
])
print("ok")
