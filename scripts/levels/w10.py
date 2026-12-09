import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
from levelkit import Level

# World 10 - Chili Caldera Volcano (relic world: Chili Flame).
# Hop the ember puddles, cross the lava lake on basalt stacks, drill through the cooled lava walls
# (bombers lob acorns from above), whip-zip over the moat to the frost-sealed shrine and claim the
# Chili Flame. Then burn your way out: ice-plugged lava tubes, a Frozen gate, and the vent finale.
# Medallion: atop the geyser chimney, reachable only by riding its updraft (Maple Cape, W15).
W, H = 232, 26
G = 7
L = Level(W, H)


def lava_pit(x0, x1, depth=2):
    """Replace the floor of columns x0..x1 with a lava bath `depth` rows deep (surface below G)."""
    L.clear(x0, 0, x1, G - 1)
    L.ground(x0, x1, G - depth)
    L.rect(x0, G - depth, x1, G - 1, 'L')


# ---------------------------------------------------------------- 0-33 caldera rim: zig-zag up through the rim tower to its high window
L.ground(0, 33, G)
L.put(3, G, 'P')
L.put(6, G, '!')
L.rect(10, G + 3, 10, H - 1)              # tower west wall (door at the bottom)
L.rect(11, G + 3, 24, G + 4)              # floor 2 slab (open at the east end)
L.ground(27, 28, G + 2)                   # step up to floor 2
L.put(19, G, '2')                         # cinder mole on floor 1
L.row(13, G + 1, "o o o")
L.rect(11, G + 7, 12, G + 7)              # perch at the west end of floor 2
L.row(15, G + 5, "o o o o")
L.put(21, G + 5, "1")                     # a jalapeno hopping along floor 2
L.rect(14, G + 8, 28, G + 9)              # floor 3 slab
L.row(17, G + 13, "?B?")
L.rect(29, G, 30, H - 1)                  # tower east wall...
L.clear(29, G + 10, 30, G + 12)           # ...with a window at the top
L.coins_arc(29, G + 11, 5, rise=1)
L.row(31, G + 2, "=="); L.row(32, G + 5, "=="); L.row(31, G + 8, "==")   # ledges up the outside (the way back in from the east)

# ---------------------------------------------------------------- 31-61 lava lake on basalt stacks
lava_pit(34, 61)
L.ground(34, 35, G + 1)
L.ground(38, 39, G + 3)
L.ground(42, 44, G + 5)                   # the lake's tall central stack
L.ground(48, 49, G + 3)
L.ground(53, 54, G + 1)
L.ground(57, 58, G + 2)
L.coins_arc(35, G + 3, 5, rise=2); L.coins_arc(46, G + 3, 5, rise=2)
L.row(42, G + 9, "?H?")
L.put(53, G + 6, 'o'); L.put(54, G + 6, 'o')

# ---------------------------------------------------------------- 62-110 cooled-lava walls (Acorn Drill), bombers, the geyser chimney
L.ground(62, 117, G)
L.put(65, G, '@')
L.put(71, G, '3')                         # artichoke prickler
L.rect(77, G + 2, 79, H - 1)              # basalt wall...
L.rect(77, G, 79, G + 1, 'r')             # ...with a thick cracked plug
# the cinder vault: everything past the second wall goes UNDER it, and every way down needs the drill
L.rect(94, G, 95, H - 1)                  # second basalt wall (no plug: go under)
L.clear(81, 1, 99, 3)                     # underground lava-tube (y=1..3)
L.clear(81, 4, 82, G - 1)                 # west hole down into a little chamber...
L.ground(81, 81, 4)                       # ...with a ledge to climb back out
L.rect(83, 1, 84, 3, 'r')                 # cracked plug between the chamber and the tube
L.rect(85, 4, 89, G - 1, 'r')             # or drill-dive straight through the cracked floor
L.row(85, G + 2, "o o o")
L.put(91, G, '4')                         # acorn bomber guarding the dive
L.put(92, 1, '1')                         # a jalapeno hopping in the tube
L.row(86, 2, "o o o")
L.clear(96, 4, 99, G - 1)                 # east shaft up out of the tube
L.ground(98, 99, 4)
L.put(97, 1, 'g')
# geyser chimney (medallion): the updraft rises far above any jump
L.rect(101, G + 4, 101, H - 2); L.rect(105, G + 4, 105, H - 2)
L.rect(101, H - 1, 105, H - 1)
L.rect(102, G + 4, 104, G + 4, '|')
L.water(102, G + 5, 104, H - 5, '|')
L.row(102, H - 4, "===")
L.put(103, H - 3, 'M')
L.put(102, H - 3, 'o'); L.put(104, H - 3, 'o')
L.put(103, G, 'g')
L.put(110, G, '3')

# ---------------------------------------------------------------- 112-124 lava moat with whip hooks
L.put(113, G, '!')
lava_pit(118, 125)
L.ground(121, 122, G + 1)                 # a basalt stepping stone (or zip the hook above it)
L.put(121, G + 7, 'O')
L.coins_arc(117, G + 3, 9, rise=3)

# ---------------------------------------------------------------- 126-156 the frost-sealed shrine: a switchback up the cinder cone (relic)
I = G + 3                                 # island shore surface
T = I + 10                                # top shelf surface
L.ground(126, 150, I)
L.put(127, I, '@')
L.put(136, I, '1')
L.row(131, I + 1, "o o o o")
L.ground(149, 150, I + 3)                 # step up at the east end...
L.rect(128, I + 3, 147, I + 4)            # ...onto shelf A (run back west)
L.put(138, I + 5, '3')
L.row(132, I + 6, "ooo")
L.rect(126, I + 7, 127, I + 7)            # a perch at the west end...
L.rect(129, I + 8, 150, I + 9)            # ...up to shelf B (the shrine)
L.ground(136, 139, T + 2) if False else L.rect(136, T, 139, T + 1)   # altar
L.put(138, T + 2, '$')
L.put(133, T, '!')
L.row(135, T + 5, "o o o")
# from here on the corridor is roofed: everything ahead is sealed in magic frost
L.rect(143, T + 3, 156, H - 1)
L.rect(146, T, 146, T + 2, 'i')           # ice plug #1
L.put(148, T, 'o'); L.put(149, T, 'o')
for i, xx in enumerate(range(151, 157)):  # a stair down into the tubes
    L.ground(xx, xx, T - 1 - 2 * i if i else T - 1)
L.ground(151, 151, T - 1)

# ---------------------------------------------------------------- 157-200 ice-plugged lava tubes
L.ground(157, 200, G)
L.rect(157, I + 4, 200, H - 1)            # tube roof (interior y=3..9)
L.put(155, G, '1')
L.rect(159, G, 159, I + 3, 'i')           # ice plug #2 (full height)
L.row(161, G, "o o o")
lava_pit(165, 168, 1)
L.coins_arc(164, G + 2, 6, rise=2)
L.put(171, G, '1')
L.rect(175, G, 176, I + 3, 'i')           # ice plug #3 (double thick)
L.put(179, G, '2')
L.ground(182, 184, G + 2); L.row(182, G + 5, "???")
L.vline(189, G, I + 3, 'F')               # the frozen gate (full height)
L.row(191, G, "ooo")
L.put(196, G, '3')
L.rect(170, G, 170, I + 3, 'i')           # ice plug #2b right after the ember puddle
L.put(193, G, '1')

# ---------------------------------------------------------------- 201-231 vent exit
L.ground(201, W - 1, G)
L.put(204, G, '!')
lava_pit(208, 210, 1)
L.coins_arc(207, G + 2, 5, rise=2)
L.put(214, G, '1')
L.ground(225, 227, G + 3); L.ground(228, W - 1, G + 1)   # vent steps up to the exit
L.row(217, G + 4, "BUB")
L.put(222, G, '4')
L.put(W - 4, G + 1, 'Q')

def splice(at, C):
    for y in range(H):
        L.g[y][at:at] = C.g[y]
    L.w += C.w


# ---------------------------------------------------------------- spliced at x=184 (inside the tubes): the ice stair
C = Level(14, H)
C.ground(0, 13, G)
C.rect(0, I + 4, 13, H - 1)               # tube roof
C.rect(3, G, 5, G, 'i'); C.rect(4, G + 1, 5, G + 1, 'i')   # slippery ice steps
C.rect(6, G, 7, I + 3, 'i')               # ...up against a thick plug
C.put(10, G, '1')
C.row(9, G + 3, "ooo")
splice(184, C)

# ---------------------------------------------------------------- spliced at x=112 (before the moat): crumbling basalt causeway
C = Level(14, H)
C.ground(0, 13, G)
C.clear(1, 0, 12, H - 1); C.ground(1, 12, 1); C.rect(1, 1, 12, G - 1, 'L')
C.hline(1, 12, G - 1, 'x')                # crumble tiles: keep moving!
C.row(3, G + 3, "o o o o o")
C.put(7, G + 6, '?')
splice(112, C)

L.save("w10", "Chili Caldera Volcano", enemies="1=8 2=24 3=6 4=4", par=110, signs=[
    "The Chili Caldera! Glowing lava burns - hop the ember puddles and never stomp a Magma Jalapeno.",
    "The shrine ahead is sealed in magic frost. Zip across the moat with your Briar Whip!",
    "The Chili Flame! Press Action to hurl bouncing fireballs. They melt ice and burn Frozen gates. Burn a way out!",
    "The frost is broken. Beyond the vents, the Bogberry Ooze Marsh bubbles in the gloom.",
])
print("ok")
