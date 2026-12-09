import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
from levelkit import Level

# World 20 - Starlight Citadel: the finale gauntlet. Five starlit ramparts, each split off by a
# tall citadel tower (walk through its gate; no gliding over), remix every mechanic in the game:
#   I   Briar Rampart   - Whip gate, vine-hook climb, cracked-rock wall (Drill), Magi-Aubergine
#   II  Jelly Rampart   - Jellyberry pens bounce you up two terraces, Volt Citron overhead
#   III Moat Rampart    - Aqua dive under a stone curtain, Chili gate, ice wall, Rutabaga Sentinel
#   IV  Crystal Rampart - Dash gate, crystal wall, Grimstone crushers in a low gallery
#   V   Clockwork Orrery - three root lifts up to a crumbling star bridge, cape updraft shaft
# Then the Root-Key gate (K), a last checkpoint and the Wither Court's arena (validated template).
# No medallion in W20. Q sits at the far east only for the parser: the Court's defeat wins the game.
W, H = 258, 34
G = 3
L = Level(W, H)
TOP = H - 1
signs = []

def sign(x, y, text):
    L.put(x, y, '!')
    signs.append((y, x, text))

def tower(x, ch=None, door=4):
    """A citadel tower wall from the floor to the top row with a door (or a gate) at the bottom."""
    L.rect(x, G + door, x, TOP)
    if ch:
        L.vline(x, G, G + door - 1, ch)

def updraft(x0, x1, y0, y1):
    for x in range(x0, x1 + 1):
        for y in range(y0, y1 + 1):
            if L.get(x, y) == '.':
                L.put(x, y, '|')

def pen(x, top):
    L.clear(x, top - 2, x + 2, top - 1)
    L.put(x + 1, top - 2, '4')

L.ground(0, W - 1, G)

# ------------------------------------------------------------------ approach
L.put(3, G, 'P')
sign(6, G, "The Starlight Citadel. The Wither Court waits at its heart, and every relic you own will be tested on the way.")
L.coins_arc(8, G + 1, 6, rise=2)
L.row(13, 7, "?U?")
L.put(19, 9, '1')

# ------------------------------------------------------------------ I Briar Rampart (whip, hooks, drill)
tower(24, 'V')
L.coins_arc(27, G + 1, 5, rise=1)
L.ground(36, 41, 8)                       # ledge 1
L.ground(42, 53, 13)                      # ledge 2
L.put(34, 9, 'O')
L.put(40, 14, 'O')
L.row(37, 9, "ooo")
L.rect(47, 13, 48, 16, 't')               # thorn curtain (whip)
L.rect(47, 17, 48, TOP)
L.put(51, 13, '2')
L.ground(54, 57, 8)                       # step down (hooks back up going west)
L.put(55, 14, 'O')
L.put(59, 9, 'O')
L.rect(60, G, 61, 6, 'r')                 # cracked-rock wall (drill)
L.rect(60, 7, 61, TOP)
L.put(58, G, '@')

# ------------------------------------------------------------------ II Jelly Rampart
tower(63)
L.clear(66, 1, 68, 2); L.put(67, 1, '4')  # ground pen
L.ground(70, 79, 8)                       # terrace 1 with its own pen
pen(76, 8)
L.ground(80, 88, 13)                      # terrace 2
L.row(70, 9, "o")
L.coins_arc(66, 9, 5, rise=2)
L.put(87, 18, '5')
L.row(81, 14, "oogoo")
L.ground(89, 90, 10)
L.ground(91, 92, 7)

# ------------------------------------------------------------------ III Moat Rampart (aqua, chili)
tower(97)
L.put(99, G, '@')
L.ground(101, 102, 6)
L.ground(103, 104, 9)
L.water(105, G, 122, 8, 'w')
L.rect(112, 5, 114, TOP)                  # stone curtain into the moat
L.row(111, G, "ooooo")
L.put(108, 11, '6')
L.ground(123, 126, 9)
L.ground(127, 128, 6)
tower(132, 'F')
L.rect(138, 3, 139, 4, 'i')               # ice wall
L.rect(138, 5, 139, TOP)
L.put(135, 8, '6')
L.put(143, G, '3')                        # Rutabaga Sentinel
L.coins_arc(141, G + 1, 6, rise=1)

# ------------------------------------------------------------------ IV Crystal Rampart (dash, crushers)
tower(149, 'Y')
L.put(151, G, '@')
L.rect(156, 3, 157, TOP, 'c')             # crystal wall
L.rect(160, 12, 174, TOP)                 # low gallery
L.put(163, 10, '7'); L.put(169, 10, '7')
L.row(161, G + 1, "ooooooooooooo")
L.put(177, G, '2')

# ------------------------------------------------------------------ V Clockwork Orrery (lifts, crumble, cape)
# Three root lifts zig-zag up to the star bridge; drop down the far shaft to the Root-Key gate.
# (Going west, the shaft's updraft carries you back up.)
tower(180)
sign(181, G, "The Orrery: ride the lifts to the star bridge, then drop to the Root-Key gate. Westbound? The shaft's updraft lifts you home.")
L.put(183, G, 'n')                        # lift A  (4..10)
L.rect(186, 9, 190, 9)                    # slab 1 (surface 10)
L.put(192, 10, 'n')                       # lift B  (5..17)
L.rect(186, 16, 190, 16)                  # slab 2 (surface 17)
L.put(183, 17, 'n')                       # lift C  (11..24)
L.rect(186, 24, 192, 24)                  # slab 3 / star bridge (surface 25)
L.rect(193, G, 194, 24)                   # dividing wall (no walking underneath)
L.row(195, 24, "xxx")                     # crumbling end of the bridge
L.row(187, 10, "ooo"); L.row(187, 17, "ogo"); L.row(188, 25, "ooooo")
L.put(189, 29, '1')                       # Cosmic Starfruit over the bridge
L.put(187, 13, '5')
updraft(198, 200, G, 26)                  # the drop shaft's updraft (westbound way up)

# ------------------------------------------------------------------ Root-Key gate + the Wither Court
tower(201, 'K')
L.put(204, G, '@')
sign(206, G, "Beyond these doors: the Wither Court. Sentinel, Magi and Starfruit as one. Use the perches, keep moving, and finish it!")
A = 210
g = G
L.ground(A, A + 35, g)                    # flat floor
L.put(A, g + 13, '['); L.put(A + 35, g + 13, ']')
L.rect(A - 2, g + 14, A + 37, g + 15)     # ceiling 14 above the floor
L.row(A + 10, g + 4, "====="); L.row(A + 20, g + 4, "=====")
L.put(A + 25, g, 'Z')
# east corridor
L.coins_arc(A + 38, g + 1, 5, rise=1)
L.put(W - 4, G, 'Q')

signs.sort()
L.save("w20", "Starlight Citadel", enemies="1=29 2=20 3=28 4=26 5=22 6=27 7=19", par=180,
       signs=[t for _, _, t in signs])
print("ok")
