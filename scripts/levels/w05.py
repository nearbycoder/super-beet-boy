import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
from levelkit import Level

# World 5 - Amber Honeycomb Hive: claim the Acorn Drill.
# Most of the hive tests the Briar Whip and your swimming: a hook over the honey well, a bramble
# gate, a honey bath under a low wax roof, and a lake you can swim or zip across on vine hooks.
# The Drill Shrine sits late in the hive, and its only exit is an Iron-Root gate. The drill then
# carries you out through the Queen's Comb: ride the honey-dipper lift, drill-dive down two
# cracked wax floors, and bore through the comb's doorway.
# Medallion: a royal jelly cell carved under the first comb step, sealed with wax (a Frozen gate).
# Melt it with the Chili Flame (W10).
W = 244
L = Level(W, 18)
G = 3


def ceil(x0, x1, y):
    L.rect(x0, y, x1, 17)


def checkpoint(x, s):
    L.put(x, s, '@')
    L.rect(x - 1, s + 2, x + 1, 17)              # comb arch: walk under the flag


# ---- A: hive entrance, honey puddles ------------------------------------------------------
L.ground(0, 44, G)
ceil(0, 44, 15)
L.put(3, G, 'P')
L.put(6, G, '!')
L.coins_arc(8, G + 2, 4, rise=1)
L.ground(11, 12, 2); L.ground(29, 30, 2)         # steps down to the honey
L.clear(11, 2, 12, 2); L.clear(29, 2, 30, 2)
L.clear(13, 1, 28, 2)
L.water(13, 1, 28, 3)                            # sticky honey: wade it, head under the wax
L.rect(13, 4, 28, 14)                            # wax wall sitting on the honey
L.row(15, 1, "o o o o o o o")
L.put(31, G, '2')                                # jellyberry blob
L.row(31, 7, "B?B?B")
L.put(36, 9, '1')                                # nectar hornet
L.put(40, G, '2')

# ---- B: up the comb, hook across the honey drop, bramble gate --------------------------------
L.ground(45, 52, 6)
# royal jelly cell (medallion) carved under the first comb step, wax-sealed (Chili gate)
L.clear(46, 3, 50, 4)
L.vline(45, 3, 4, 'F')
L.put(48, 3, 'M'); L.put(47, 3, 'o'); L.put(49, 3, 'o'); L.put(50, 3, 'o')
L.ground(53, 60, 9)
ceil(45, 60, 16)
L.row(46, 7, "oo")
L.put(57, 9, '3')                                # acorn bomber
# honey drop 61..69: a hook to zip across (the honey well below is safe but slow)
L.ground(61, 69, 1)
L.water(61, 1, 69, 4)
L.put(64, 12, 'O')
L.coins_arc(61, 11, 9, rise=1)
L.row(63, 2, "o o o")
L.row(66, 5, "==")                               # climb-out step from the honey well
L.ground(70, 88, 9)
ceil(61, 88, 16)
checkpoint(74, 9)
L.put(79, 9, '2')
L.vline(84, 9, 13, 'V')                          # bramble gate
L.rect(84, 14, 85, 17)
L.ground(89, 92, 6)

# ---- C: the wax tunnel and the honey bath (swim it - no shortcuts yet) ---------------------------
L.ground(93, 150, G)
ceil(93, 104, 10)
checkpoint(96, G)
L.row(99, 7, "?o?")
L.put(103, G, '2')
L.clear(106, 1, 127, 2)
L.water(106, 1, 127, 4)                          # honey bath under a low wax roof
L.rect(108, 5, 125, 9)
ceil(105, 127, 10)
L.row(107, 2, "o o o o o o o o o o o")
L.put(116, 1, 'g')
ceil(128, 150, 11)
L.put(131, 7, '1')
L.row(134, 6, "B?B?B")
L.put(138, G, '2')
L.put(143, G, '3')
L.row(146, 5, "oo")

# ---- D: the Honey Lake - zip the hooks or swim it ---------------------------------------------------
L.clear(151, 1, 178, 2)
L.ground(151, 178, 1)
L.water(151, 1, 178, 3)
for hx, hy in ((154, 8), (160, 9), (166, 8), (172, 9)):
    L.put(hx, hy, 'O')
    L.put(hx, hy + 2, 'o')
L.row(153, 2, "o   o   o   o   o   o")
L.put(163, 13, '1')
L.rect(151, 16, 178, 17)
L.ground(179, 186, G)
ceil(179, 186, 14)
L.put(181, G, '!')
L.put(184, G, '*')

# ---- E: the Drill Shrine - claim the drill, bore out through the Iron-Root gate --------------------
L.ground(187, 205, G)
ceil(187, 205, 15)
L.ground(193, 197, G + 2)                        # altar
L.put(195, G + 2, '$')
L.row(194, G + 6, "ooo")
L.put(201, G, '4')                               # artichoke prickler
L.vline(205, G, G + 5, 'R')                      # Iron-Root gate: drill through
L.rect(205, G + 6, 206, 17)

# ---- F: the Queen's Comb - ride the lift, dive down two wax floors ------------------------------------
L.ground(206, 212, G)
L.put(210, G, 'n')                               # honey-dipper lift up to the lip
L.vline(210, 6, 9, 'o')
L.rect(206, 16, 212, 17)
L.ground(213, 216, 9)                            # lip of the comb (s9)
L.rect(217, 14, 224, 15)                         # comb roof (top s16, level with the east wall)
L.rect(217, 6, 224, 6, 'r')                      # top floor (s7)
L.rect(217, 3, 224, 3, 'r')                      # middle floor (s4)
L.ground(217, 228, 1)                            # bottom cell floor (s1)
L.row(218, 10, "o o o"); L.row(218, 4, "oooooo"); L.row(218, 1, "o gg o")
L.rect(225, 4, 228, 15)                          # east wall of the comb (top s16)
L.vline(225, 1, 3, 'R')                          # doorway out of the bottom cell
L.row(229, 4, "==="); L.row(229, 7, "==="); L.row(229, 10, "==="); L.row(229, 13, "===")   # westbound ladder
L.ground(229, W - 1, 2)
L.put(233, 2, '!')
L.row(235, 6, "?U?")
L.put(238, 2, '2')
L.put(W - 4, 2, 'Q')

L.save("w05", "Amber Honeycomb Hive", enemies="1=11 2=26 3=4 4=6", par=110, signs=[
    "The Amber Honeycomb Hive. Mind the honey - it's sticky! A royal jelly cell lies sealed in wax nearby...",
    "The Drill Shrine lies ahead. Press Action with the Acorn Drill to bore through Iron-Root gates - and jump, hold Down, and press Action to dive through cracked wax floors!",
    "The hive hums behind you. Ahead, the Sunkissed Spice Dunes shimmer in the heat.",
])
print("ok")
