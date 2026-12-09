import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
from levelkit import Level

# World 4 - Bioluminescent Fungal Grotto: mushroom springs, then the Thicket Titan.
# Springs are introduced under a safe ledge, then used to cross a chasm off a glowing stalk.
# The Glowpool is a calm swim under low stalactites. Springs vault the Shelf Cliff, caps and
# springs cross the bottomless Glowcap Gulf, and glowcap lifts climb the Sporelight Walls
# to the boss hall.
# Medallion: a spore vault above the first spring, sealed by a crystal gate (needs Comet Dash, W13).
W = 260
L = Level(W, 18)
G = 3


def ceil(x0, x1, y):
    L.rect(x0, y, x1, 17)


def checkpoint(x, s):
    L.put(x, s, '@')
    L.rect(x - 1, s + 2, x + 1, 17)              # glowing stalactite: walk under the flag


# ---- A: grotto mouth, first spring -------------------------------------------------
L.ground(0, 27, G)
ceil(0, 27, 16)
L.put(3, G, 'P')
L.put(6, G, '!')
L.coins_arc(8, G + 2, 4, rise=1)
L.put(13, G, 'S')
L.vline(13, G + 3, G + 8, 'o')
L.row(15, 11, "======")                           # high cap (s12)
L.row(16, 12, "o.g.o")
# spore vault (medallion) behind a crystal gate, east end of the high cap
L.rect(21, 11, 27, 11)
L.rect(21, 15, 27, 15)
L.vline(27, 12, 14, '#')
L.vline(21, 12, 14, 'Y')
L.put(24, 12, 'M'); L.put(23, 12, 'o'); L.put(25, 12, 'o')
L.put(19, G, '1')                                # toadstool thumper

# ---- B: the glowing stalk in the chasm ------------------------------------------------
L.ground(33, 34, 1)                              # sunken stalk (s1)
L.put(33, 1, 'S')
L.coins_arc(28, G + 3, 12, rise=6)
ceil(28, 39, 17)
L.ground(40, 45, G)
ceil(40, 45, 14)
L.put(43, G, '3')                                # ooze pumpkin on the bank

# ---- B2: the Glowpool - swim beneath the stalactites -----------------------------------
P0, P1 = 46, 79
L.ground(P0, P1, 1)                              # pool bed (s1)
L.water(P0, 1, P1, 5)
ceil(P0, P1, 8)
for x in range(P0 + 4, P1 - 2, 7):               # stalactites dipping to the waterline
    L.rect(x, 6, x + 1, 7)
L.row(P0 + 2, 2, "o  o  o")
L.row(P0 + 12, 3, "o g o")
L.row(P0 + 22, 2, "o  o  o")
L.ground(P0 + 15, P0 + 16, 3)                    # a mossy rock to stand on mid-pool
L.ground(80, 86, G)
ceil(80, 86, 14)
checkpoint(83, G)

# ---- C: spring up the Shelf Cliff ---------------------------------------------------------
L.ground(87, 92, G)
L.put(89, G, 'S')
L.ground(93, 96, 8)                              # first shelf (s8)
L.put(95, 8, 'S')
L.ground(97, 115, 12)                            # upper shelf (s12)
L.rect(87, 16, 115, 17)
L.vline(89, G + 3, G + 7, 'o')
L.vline(95, 10, 14, 'o')
L.put(103, 12, '1')
L.row(106, 13, "o.o.o")
L.put(112, 12, 'g')

# ---- D: Glowcap Gulf - mushroom caps and springs over a bottomless gulf --------------------
D = 116
L.row(D, 9, "===")                               # s10
L.row(D + 5, 7, "===")                           # s8
L.row(D + 11, 9, "===")                          # s10
L.row(D + 16, 7, "===")                          # s8
L.put(D + 17, 8, 'S')
L.row(D + 22, 8, "===")                          # s9
L.row(D + 27, 5, "===")                          # s6 (low step, so the gulf works westbound too)
L.row(D + 17, 14, "ooo")
L.coins_arc(D, 11, 30, rise=1)
L.put(D + 8, 15, '2')
L.rect(D, 17, D + 31, 17)
X = D + 31                                       # 147
L.ground(X, X + 11, G)
ceil(X, X + 11, 15)
L.put(X + 3, G, '!')
L.put(X + 7, G, '1')

# ---- D2: the Sporelight Walls - ride the glowcap lifts ----------------------------------------
L.put(X + 10, G, 'n')                            # lift up wall 1 (tops out at s10)
L.vline(X + 10, G + 4, G + 6, 'o')
L.ground(X + 12, X + 19, 12)                     # wall 1 (s12)
L.row(X + 13, 13, "o.o.o")
L.ground(X + 20, X + 30, 4)                      # lift pit (s4)
L.put(X + 21, 4, 'n')                            # westbound lift back up wall 1
L.put(X + 25, 4, '3')
L.put(X + 29, 4, 'n')                            # lift up wall 2 (tops out at s11)
L.vline(X + 29, 7, 9, 'o')
L.ground(X + 31, X + 37, 13)                     # wall 2 (s13)
L.row(X + 32, 14, "o.g.o")
L.ground(X + 38, X + 40, 10)                     # steps down the far side
L.ground(X + 41, X + 43, 7)
L.ground(X + 44, X + 46, 5)
L.rect(X + 12, 16, X + 46, 17)
L.ground(X + 47, X + 56, G)                      # 194..203
ceil(X + 47, X + 56, 15)
L.row(X + 46, 9, "?H?")
L.put(X + 50, G, '*')
checkpoint(X + 53, G)

# ---- E: the Thicket Titan's hall (validated arena geometry) ---------------------------------
A, g = 204, 2
L.ground(A - 1, A - 1, g)
L.ground(A, A + 35, g)
L.put(A, g + 13, '['); L.put(A + 35, g + 13, ']')
L.rect(A - 2, g + 14, A + 37, g + 15)
L.row(A + 10, g + 4, "====="); L.row(A + 20, g + 4, "=====")
L.put(A + 12, g + 8, 'H')                        # first boss: one heart block above the left perch
L.put(A + 25, g, 'Z')

# ---- exit: the flooded glow-tunnel ------------------------------------------------------------
L.ground(A + 36, A + 39, g)
L.ground(A + 40, W - 6, 0)
L.ground(A + 40, W - 6, 1)
L.water(A + 40, 1, W - 6, 4)
L.ground(W - 5, W - 1, g)
ceil(A + 38, W - 1, 6)
L.put(A + 37, g, '!')
L.row(A + 42, 2, "o o o o o o")
L.put(A + 47, 3, 'g')
L.put(W - 4, g, 'Q')

L.save("w04", "Bioluminescent Fungal Grotto", enemies="1=10 2=5 3=17", par=150, signs=[
    "The Fungal Grotto. Land on a glowing mushroom spring and hold Jump to soar!",
    "Glowcap lifts drift up and down the Sporelight Walls. Hop on and ride to the top.",
    "The Thicket Titan is no more! The Amber Honeycomb Hive hums to the east.",
])
print("ok")
