import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
from levelkit import Level

# World 11 - Bogberry Ooze Marsh: frozen gates and bog hoppers.
# A haunted, frost-bitten marsh. Torch the Frozen gate on the boardwalk, hop the lily pads past
# ooze pumpkins and toadstool thumpers, dive under the mangrove roots, zig-zag up the hollow
# mangrove to the canopy walk (another Frozen gate, peekaboo onions), then run the bog-hopper
# gauntlet and burn the twin gates of the exit. Medallion: a willow hollow under the canopy walk,
# walled in crystal (Comet Dash, W13).
W, H = 250, 24
G = 8
L = Level(W, H)


def bog(x0, x1, floor, ch="~"):
    """A marsh pool: dig columns x0..x1 down to `floor` and flood them flush with the bank (top G)."""
    L.clear(x0, 0, x1, G - 1)
    L.ground(x0, x1, floor)
    L.water(x0, floor, x1, G - 1, ch)


# ---------------------------------------------------------------- 0-29 boardwalk start
L.ground(0, 29, G)
L.put(3, G, 'P')
L.put(6, G, '!')
L.coins_arc(8, G + 2, 5, rise=2)
L.row(10, G + 4, "?B?")
L.put(15, G, '1')                         # ooze pumpkin
bog(20, 25, G - 3)
L.row(22, G, "==")
L.row(22, G + 1, "oo")
L.put(28, G, '1')

# ---------------------------------------------------------------- 30-58 the first Frozen gate, then the lily-pad bog
L.ground(30, 58, G)
L.put(31, G, '!')
L.rect(33, G + 5, 40, H - 1)              # weeping-willow canopy over the boardwalk
L.vline(36, G, G + 4, 'F')                # Frozen gate: torch it
L.row(38, G, "oo")
bog(42, 56, G - 4)
L.row(44, G, "==="); L.row(49, G, "==="); L.row(54, G, "==")
L.put(45, G + 1, '3')                     # snap-pea hopper on a lily pad
L.put(50, G + 1, '2')                     # toadstool thumper on a lily pad
L.coins_arc(43, G + 2, 14, rise=3)
L.put(48, G - 4, 'g')

# ---------------------------------------------------------------- 59-99 sunken bog: dive under the mangrove roots
bog(59, 99, 2, "w")
L.rect(66, 5, 68, H - 1)                  # root curtain 1
L.rect(80, 5, 82, H - 1)                  # root curtain 2
L.rect(92, 5, 94, H - 1)                  # root curtain 3
L.row(65, 3, "o o o o o")
L.row(79, 3, "o o o o o")
L.row(91, 3, "o o o o o")
L.put(74, 2, '5')                         # chomper on the bog floor (swim above it)
L.put(87, 2, '5')
L.put(73, G + 2, '4')                     # peekaboo onion drifting over the water
L.row(71, G + 3, "?H?")
L.put(86, 6, 'g')

# ---------------------------------------------------------------- 100-125 the hollow mangrove: zig-zag up inside the trunk
L.ground(100, 125, G)
L.put(102, G, '@')
L.rect(105, G + 3, 105, H - 1)            # trunk west wall (root door at the bottom)
L.rect(106, G + 3, 119, G + 4)            # floor 2
L.ground(122, 123, G + 2)                 # step
L.put(112, G, '1')
L.rect(106, G + 7, 107, G + 7)            # perch
L.row(110, G + 5, "o o o")
L.put(115, G + 5, '3')
L.rect(109, G + 8, 124, G + 9)            # floor 3
L.rect(125, G, 125, H - 1)                # trunk east wall...
L.clear(125, G + 10, 125, G + 12)         # ...with a knot-hole onto the canopy walk
L.row(113, G + 12, "?U?")

# ---------------------------------------------------------------- 126-164 canopy walk (and the willow hollow beneath it)
C = G + 10                                # walk surface
L.rect(126, C - 2, 164, C - 1)            # the walk (2 thick)
L.ground(126, 164, G)                     # marsh floor below
L.put(130, C, '4')
L.coins_arc(131, C + 2, 5, rise=1)
L.rect(137, C + 4, 143, H - 1)            # leafy roof...
L.vline(140, C, C + 3, 'F')               # ...over the second Frozen gate
L.put(146, C, '1')
L.put(152, C + 3, '4')
L.row(155, C + 3, "ooo")
L.put(160, C, '3')
# willow hollow (medallion) hanging under the walk
L.row(143, G + 2, "==")
L.row(145, G + 3, "===")
L.rect(148, G + 2, 155, G + 3)            # hollow floor (2 thick)
L.rect(155, G + 4, 155, C - 3)            # back wall
L.vline(148, G + 4, C - 3, 'c')           # crystal wall: dash through it
L.put(153, G + 4, 'M')
L.put(150, G + 4, 'o'); L.put(151, G + 4, 'o')
L.put(140, G, '5')                        # chomper lurking on the marsh floor
L.put(134, G, 'g')

# ---------------------------------------------------------------- 165-214 bog-hopper gauntlet
for i, xx in enumerate(range(165, 169)):  # thin root stairs down from the canopy (walk beneath them)
    top = C - 2 - 2 * i
    L.rect(xx, top - 2, xx, top - 1)
L.clear(157, C - 2, 158, C - 1)           # a rotten gap in the walk: drop to the marsh below
L.ground(165, 176, G)
L.put(172, G, '@')
bog(177, 181, G - 3)
L.ground(182, 186, G + 1); L.put(184, G + 1, '1')
bog(187, 192, G - 3)
L.put(189, G + 5, 'O')
L.coins_arc(186, G + 3, 7, rise=2)
L.ground(193, 196, G + 2); L.put(195, G + 2, '2')
bog(197, 201, G - 3)
L.ground(202, 206, G + 1); L.put(203, G + 1, '5'); L.put(206, G + 1, '1')
L.row(203, G + 6, "?H?")
bog(207, 211, G - 3)
L.row(208, G + 2, "ooo")

# ---------------------------------------------------------------- 212-249 the twin Frozen gates and the exit
L.ground(212, W - 1, G)
L.rect(218, G + 5, 228, H - 1)            # frost-rimed archway
L.vline(220, G, G + 4, 'F')
L.vline(225, G, G + 4, 'F')
L.row(222, G, "oo")
L.put(232, G, '!')
L.put(236, G, '3')
L.coins_arc(239, G + 2, 5, rise=2)
L.put(W - 4, G, 'Q')

L.save("w11", "Bogberry Ooze Marsh", enemies="1=17 2=10 3=2 4=7 5=3", par=120, signs=[
    "Bogberry Marsh. Ooze Pumpkins and Toadstool Thumpers bounce everywhere - time your hops between theirs.",
    "A Frozen gate! A witch's frost has sealed the boardwalk. Your Chili Flame will thaw it.",
    "Past the frost gates, a pumpkin-lit manor looms in the dark. Something there is watching...",
])
print("ok")
