import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
from levelkit import Level

# World 6 - Sunkissed Spice Dunes: sinking sand and buried ruins.
# Sinking sand (crumble) is introduced over a shallow hollow, then stretched across a bottomless
# sand pit. The Buried Temple is entered by drilling its Iron-Root door and leaving through a
# cracked sandstone wall. Vine hooks on broken columns span the Sinking Sea, and the climax is a
# collapsing colonnade over a spike trench.
# Medallion: on top of the Sun Obelisk, reached by riding the hot-air vent (needs Maple Cape, W15).
W = 260
L = Level(W, 18)
G = 4


def arch(x, s):
    """Checkpoint under a ruined archway (walk under the flag)."""
    L.put(x, s, '@')
    L.rect(x - 1, s + 2, x + 1, 17)


# ---- A: rolling dunes, first sinking sand ------------------------------------------------------
L.ground(0, 14, G)
L.ground(15, 20, G + 1)
L.ground(21, 26, G + 2)
L.ground(27, 31, G + 1)
L.ground(32, 37, G)
L.put(3, G, 'P')
L.put(6, G, '!')
L.coins_arc(9, G + 2, 5, rise=1)
L.put(23, G + 2, '1')                            # prickle bandito on the dune crest
L.row(17, G + 5, "?B?")
# shallow hollow with a sinking-sand skin (fall = land 2 lower, harmless)
L.ground(38, 45, 2)
L.hline(38, 45, 3, 'x')
L.row(39, 2, "o o o o")
L.row(39, 6, "oooooo")
L.ground(46, 58, G)
L.put(50, G, '2')                                # cinder mole
arch(56, G)

# ---- B: the sinking-sand bridge over a bottomless pit -----------------------------------------------
L.hline(59, 74, 3, 'x')
L.ground(64, 65, G)                              # solid rock islands
L.ground(70, 71, G)
L.coins_arc(59, G + 2, 16, rise=2)
L.ground(75, 96, G)
L.put(79, G, '3')                                # dry-root skeleton
L.row(83, G + 4, "?H?")
L.put(88, G, '1')
L.put(92, G, '!')

# ---- C: the Buried Temple - drill the door, bore out the far wall -------------------------------
D0, D1 = 97, 125
L.ground(D0, D1, 10)                             # the great dune (top s10)
L.clear(D0, 4, D1, 6)                            # temple corridor (floor s4)
L.clear(107, 4, 115, 8)                          # tall sanctum
L.vline(D0, 4, 6, 'R')                           # Iron-Root temple door
L.put(113, G, '3')                                # skeleton waits in the tall sanctum
L.row(100, 5, "o o o")
L.row(109, 8, "?U?")
L.put(111, G, 'g')
L.vline(117, 4, 6, 'r')                          # rubble plug
L.put(120, G, '3')
L.clear(121, 4, 124, 9)                          # exit shaft up through the dune
L.row(123, 6, "==")                              # ledge in the shaft
L.row(121, 7, "oo")
# ruined columns on top of the dune
for cx in (101, 108, 115):
    L.vline(cx, 10, 12, '#')
L.row(104, 11, "o.o"); L.row(118, 11, "o.o")

# ---- D: the Sinking Sea - crumble islands and vine hooks ------------------------------------------
L.ground(126, 132, G)
L.ground(126, 127, 7)                            # sand step down from the dune
L.put(129, G, '2')
for ix in (134, 140, 146, 152, 158, 164):
    L.hline(ix, ix + 2, 3, 'x')                  # sinking-sand islands (s4)
for hx, hy in ((137, 9), (143, 9), (149, 9), (155, 9), (161, 9), (167, 9)):
    L.put(hx, hy, 'O')                           # hooks on broken columns
    L.vline(hx, hy + 1, hy + 2, '#')
L.coins_arc(133, G + 3, 37, rise=1)
L.ground(170, 182, G)
arch(173, G)
L.put(177, G, '4')                               # chargin' cob
L.row(175, G + 5, "?o?")
L.put(179, G, '*')

# ---- D2: the Ruin Mesa - ride the sand lifts up and over ---------------------------------------
L.put(181, G, 'n')                               # lift up the west face (tops out at s11)
L.vline(181, G + 3, G + 6, 'o')
L.ground(183, 190, 12)                           # mesa top (s12)
L.row(184, 16, "?U?")
L.put(187, 12, '3')
L.row(185, 13, "o.o.o")
L.ground(191, 196, G)
L.put(192, G, 'n')                               # lift up the east face (for westbound travellers)
L.rect(198, 9, 199, 17)                          # toppled pillar wedged over the colonnade (blocks high routes)

# ---- E: the collapsing colonnade over the spike trench ----------------------------------------
E = 197
L.hline(E, E + 29, 0, '#')
L.hline(E, E + 29, 1, '^')
L.hline(E, E + 29, 3, 'x')                       # sinking-sand floor over the spikes
for px in (E + 6, E + 14, E + 22):
    L.rect(px, 0, px + 1, 3)                     # solid column bases (safe spots)
    L.rect(px, 7, px + 1, 7)                     # broken capitals
L.put(E + 7, 8, '1'); L.put(E + 23, 8, '1')      # banditos on the capitals
for cx in (E + 1, E + 9, E + 17, E + 25):
    L.row(cx, 6, "oooo")
L.ground(E + 30, W - 1, G)
# a wind-carved ridge before the obelisk (kept low so it never reaches the obelisk top)
L.ground(E + 31, E + 32, 6)
L.ground(E + 33, E + 35, 8)
L.ground(E + 36, E + 37, 6)
L.row(E + 33, 11, "ooo")
L.put(E + 34, 8, '2')
# the Sun Obelisk: a floating ruin with the medallion on top, reached by the hot-air vent
O = E + 41
L.rect(O, 8, O + 3, 14)
L.put(O + 1, 15, 'M'); L.put(O + 2, 15, 'o')
L.vline(O - 2, G, 14, '|')
L.put(O + 6, G, '3')
L.clear(O + 8, 2, O + 12, 3)                     # last sinking-sand hollow
L.hline(O + 8, O + 12, 3, 'x')
L.row(O + 9, 2, "o o")
L.put(O + 11, G, '!')
L.coins_arc(O + 13, G + 2, 4, rise=1)
L.put(W - 4, G, 'Q')

L.save("w06", "Sunkissed Spice Dunes", enemies="1=12 2=24 3=18 4=21", par=100, signs=[
    "The Sunkissed Spice Dunes. Pale sand sinks under your feet - keep moving and never stand still!",
    "A buried temple! Its Iron-Root door only yields to a drill.",
    "The Sun Obelisk... hot air rushes up that vent. With a cape you could ride it to the top.",
])
print("ok")
