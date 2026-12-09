import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
from levelkit import Level

# World 2 - Root Burrow Caverns: crumbling tunnels and burrowing moles.
# Teach crumble safely (a collapsing floor over a shallow dip), develop it (a crumble walkway over the
# mole den, a crumbling staircase), twist it (crumble stepping stones over real pits), and finish with a
# long collapsing bridge over a spike trench guarded by bats.
# Medallion: sealed in a root vault above the den behind cracked rock (come back with the Acorn Drill, W5).
W = 258
L = Level(W, 18)


def ceil(x0, x1, y):
    """Cave roof: solid from y up to the top row."""
    L.rect(x0, y, x1, 17)


def checkpoint(x, s):
    """Checkpoint inside a low burrow arch (you walk under it, so you can't hop past the flag)."""
    L.put(x, s, '@')
    L.rect(x - 1, s + 2, x + 1, 17)


# ---- A: burrow mouth (safe intro) -------------------------------------------------
L.ground(0, 27, 3)
ceil(0, 27, 14)
L.put(3, 3, 'P')
L.put(6, 3, '!')
L.coins_arc(9, 5, 4, rise=1)
L.row(13, 7, "B?B")
L.put(21, 3, '1')                       # first mole
L.row(16, 13, "##"); L.row(24, 13, "###")  # stalactites

# ---- B: first crumble floor over a shallow dip (fall = land 2 tiles lower, no harm) ----
L.ground(28, 39, 1)
L.hline(28, 39, 2, 'x')
ceil(28, 39, 13)
L.row(30, 1, "o.o.o.o.o")
L.row(31, 6, "oooooo")
L.ground(40, 62, 3)
ceil(40, 62, 12)
L.put(41, 3, '!')
L.row(45, 7, "?o?")
L.put(50, 8, '2')                       # first bat
L.put(53, 3, '1')
L.put(59, 3, '3')                       # turnip
checkpoint(57, 3)

# ---- C: climb into the upper gallery -------------------------------------------------
L.ground(63, 68, 5)
L.hline(66, 67, 7, 'x')                 # crumble step (s8)
L.ground(69, 80, 11)                    # upper gallery (s11)
ceil(63, 68, 15)
ceil(69, 80, 15)
L.coins_arc(63, 7, 4, rise=1)
L.row(70, 14, "BHB")
L.put(74, 11, '3')
L.put(78, 11, 'o'); L.put(79, 11, 'o')
L.row(81, 9, "==")                      # perch between the gallery and the walkway

# ---- D: crumble walkway above the mole den ------------------------------------------
L.ground(81, 112, 2)                    # den floor
L.hline(81, 92, 6, 'x')                 # walkway (surface 7)
L.ground(93, 98, 7)                     # safe pillar mid-walkway
L.rect(93, 2, 98, 6)
L.hline(99, 106, 6, 'x')
ceil(81, 112, 16)
L.row(84, 9, "o.o.o.o")
L.row(101, 9, "o.o.o")
L.put(94, 10, '?'); L.put(95, 10, 'U')
L.put(86, 2, '1'); L.put(103, 2, '1'); L.put(109, 2, '4')   # moles + a shellback in the den
L.row(83, 2, "o.o"); L.row(100, 2, "g")
# the root vault (medallion) above the den, sealed with cracked rock
L.rect(84, 12, 92, 12)                  # vault floor (surface 13)
L.rect(84, 15, 92, 15)
L.vline(84, 13, 14, '#')
L.vline(92, 13, 14, 'r')
L.put(87, 13, 'M'); L.put(86, 13, 'o'); L.put(88, 13, 'o'); L.put(89, 13, 'o')
L.row(93, 12, "====")                   # ledge at the vault door
L.row(97, 10, "==")                     # step up from the pillar top

# ---- E: up out of the den: crumbling staircase ----------------------------------------
L.ground(107, 112, 2)
L.row(108, 4, "===")                    # hop-up ledge back onto the walkway (westbound)
L.ground(113, 115, 4)
L.hline(116, 117, 5, 'x')               # crumble steps, safe floor (y=4) under them
L.ground(116, 121, 4)
L.hline(119, 120, 7, 'x')
L.ground(122, 140, 9)
ceil(113, 140, 15)
L.coins_arc(116, 7, 6, rise=2)
L.put(125, 9, '!')
checkpoint(129, 9)
L.row(132, 13, "?B?")
L.put(137, 9, '3')
L.put(139, 9, '*')

# ---- F: crumble stepping stones over a real pit -------------------------------------
L.hline(142, 144, 8, 'x')
L.hline(147, 149, 9, 'x')
L.hline(152, 154, 8, 'x')
L.hline(156, 157, 9, 'x')
L.coins_arc(141, 10, 18, rise=2)
ceil(141, 158, 16)
L.ground(159, 172, 9)
ceil(159, 172, 15)
L.put(163, 9, '1')
L.put(169, 9, '3')
L.row(168, 11, "o.o")

# ---- G: drop into the lower tunnel, mover ride over a gap -------------------------
L.ground(173, 175, 6)
L.ground(176, 182, 3)
L.put(181, 3, '1')
checkpoint(179, 3)
ceil(173, 182, 13)
# mole ditch 183..193 with a horizontal mover riding over it
L.ground(183, 193, 1)
L.put(188, 3, 'm')
L.put(185, 1, '1'); L.put(191, 1, '1')
L.row(186, 1, "o.o")
L.coins_arc(184, 6, 9, rise=1)
ceil(183, 193, 14)
L.ground(194, 197, 3)
ceil(194, 197, 13)

# ---- G2: the crumbling chimney - zig-zag up collapsing ledges (safe floor below) ----
L.ground(198, 212, 3)
L.rect(198, 16, 212, 17)
L.hline(202, 204, 5, 'x')               # s6
L.hline(198, 200, 8, 'x')               # s9 (back left)
L.hline(203, 205, 11, 'x')              # s12
L.row(202, 7, "ooo"); L.row(198, 10, "ooo"); L.row(203, 13, "ooo")
L.put(200, 3, '1')
L.put(200, 14, '2')
L.put(205, 3, 'g')
L.ground(207, 218, 12)                  # exit ledge (surface 12)
L.rect(207, 16, 218, 17)
checkpoint(212, 12)
L.put(216, 12, '3')
L.coins_arc(219, 13, 3, rise=0)
L.ground(219, 221, 3)
ceil(219, 221, 15)
L.row(219, 5, "==="); L.row(219, 8, "===")   # ladder of ledges back up (for westbound travellers)

# ---- H: the collapsing bridge over the spike trench (climax) -----------------------
X = 222
L.hline(X, X + 19, 0, '^')
L.hline(X, X + 19, 2, 'x')
L.rect(X + 9, 0, X + 10, 2)             # one solid rest stone in the middle
L.put(X + 5, 8, '2'); L.put(X + 15, 8, '2')
L.row(X + 1, 5, "oooo"); L.row(X + 12, 5, "oooo")
ceil(X, X + 19, 13)
L.ground(X + 20, W - 1, 3)
ceil(X + 20, W - 1, 13)
L.put(X + 24, 3, '3')
L.put(X + 27, 3, '!')
L.row(X + 22, 7, "?H?")
L.put(W - 4, 3, 'Q')
L.hline(0, W - 1, 17, "#")             # unbroken cave roof

L.save("w02", "Root Burrow Caverns", enemies="1=24 2=16 3=0 4=1", par=80, signs=[
    "Root Burrow Caverns! Cinder Moles tunnel under your feet - watch for the dirt to bulge, then hop clear.",
    "Pale cracked floors crumble a moment after you step on them. Keep your feet moving!",
    "Halfway home. The old roots sealed a vault behind cracked stone above the den - an acorn could bore through.",
    "The Bramble Thicket lies east. They say a Briar Whip grows deep in its heart.",
])
print("ok")
