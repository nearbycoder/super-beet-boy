import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
from levelkit import Level

# World 18 - Sugarberry Orchard Valley: jelly trampolines.
# Jellyberry Blobs are living trampolines: stomp one while holding Jump to soar ~8 tiles.
# They sit in little "jelly pens" (2-deep pits they can't hop out of). Introduced safely,
# then used to scale candy cliffs, mixed with springs over the orchard canopy, set loose as
# roaming hazards in the jelly meadow, chained up the sky-jelly tower (medallion skill
# challenge) and finally stacked into the jelly cascade climax.
# Medallion: caged atop the sky-jelly tower behind a Root Key door: come back from W19 and
# bounce pen-to-pen up two floating islands to reach it.
# Climax: the Jelly Well, an enclosed shaft climbed only by bouncing ledge-pen to ledge-pen.
W, H = 251, 30
L = Level(W, H)
G = 4
signs = []

def sign(x, y, text):
    L.put(x, y, '!')
    signs.append((y, x, text))

def pen(x, top, jelly=True):
    """A 3-wide, 2-deep jelly pen whose rim is at surface `top`; the blob sits at its centre."""
    L.clear(x, top - 2, x + 2, top - 1)
    if jelly:
        L.put(x + 1, top - 2, '1')

# ------------------------------------------------------------------ A: meadow intro
L.ground(0, 34, G)
L.put(3, G, 'P')
sign(6, G, "Jellyberry Blobs are living trampolines! Stomp one and HOLD Jump to bounce sky-high. Touching their sides still stings.")
L.coins_arc(8, G + 2, 4, rise=1)
pen(14, G)
L.row(13, 11, "?o?o?")
L.rect(19, 8, 25, 8)                      # optional ledge reachable by bouncing
L.row(19, 9, "oogoo")
L.put(29, G, '2')
L.row(30, 7, "???")                       # nav aid + reward for the cliff bounce below

# ------------------------------------------------------------------ B: candy cliff (mandatory bounce)
L.ground(35, 39, G)
pen(35, G)
L.coins_arc(35, 9, 6, rise=3)
L.ground(40, 62, 9)
sign(42, 9, "Candy cliffs ahead and roaming blobs below. Bounce off the jelly, then glide to safety.")
L.put(48, 13, '4')
L.row(50, 14, "?B?")
L.put(54, 9, '@')
L.put(58, 13, '3')
L.coins_arc(56, 10, 5, rise=1)
L.ground(63, 64, 7)                       # stairs back down (and up, from the east)
L.ground(65, 66, 5)

# ------------------------------------------------------------------ C: orchard canopy (springs)
L.ground(65, 104, G)
L.put(70, G, '5')
L.put(74, G, 'S')
L.row(72, 12, "=========")
L.row(73, 13, "oo o oo")
L.row(84, 14, "========")
L.row(85, 15, "ooogooo")
L.put(80, 17, '3')
L.put(88, G, '1')                         # a loose blob roaming the orchard floor
L.put(84, G, '2')
# hedge wall: spring over it (one spring each side)
L.ground(95, 96, 13)
L.put(92, G, 'S')
L.put(99, G, 'S')
L.coins_arc(91, 14, 8, rise=2)
L.row(101, 8, "H")

# ------------------------------------------------------------------ D: jelly meadow + jam tunnel
L.ground(105, 150, G)
L.clear(111, 0, 113, G - 1)               # pits
L.clear(122, 0, 124, G - 1)
L.coins_arc(110, G + 2, 5, rise=2)
L.coins_arc(121, G + 2, 5, rise=2)
L.put(107, G, '1')
L.put(117, G, '@')
L.put(127, G, '5')
# jam tunnel: a low candy roof - blobs bounce you into the ? blocks
L.rect(130, 10, 148, 13)
for x in (133, 134, 139, 140, 145):
    L.put(x, 10, '?')
L.put(136, G, '1')
L.put(142, G, '2')
L.put(146, G, '1')
L.row(131, G + 1, "ooo")
L.put(141, 15, '4')

# ------------------------------------------------------------------ E: sky-jelly tower (medallion skill challenge)
L.ground(151, 176, G)
pen(153, G)
L.row(148, 15, "???")                     # nav aid for the first bounce
L.rect(156, 6, 162, 9)                    # island 1 (surface 10) with a pen
pen(158, 10)
L.put(156, 10, 'o'); L.put(162, 10, 'o')
L.row(155, 13, "??")                      # nav aid + reward for the second bounce
L.rect(161, 15, 169, 15)                  # island 2 (surface 16)
L.vline(163, 16, 18, 'K'); L.vline(164, 16, 18, 'K')   # Root Key cage (double door)
L.rect(168, 16, 169, 18)
L.rect(163, 19, 169, 20)
L.put(166, 16, 'M')
L.put(165, 16, 'o'); L.put(167, 16, 'o')
L.put(168, G, '5')
L.put(171, 9, '4')

# ------------------------------------------------------------------ F: jelly cascade
L.rect(173, G + 4, 174, H - 1)            # giant lollipop-tree trunk: duck under it, no gliding past

L.ground(177, 182, G)
L.put(175, G, '@')
pen(179, G)
L.coins_arc(178, 9, 5, rise=2)
L.ground(183, 192, 9)                     # terrace 1, with its own pen
pen(188, 9)
L.row(184, 12, "?o?")
L.row(190, 13, "??")
L.ground(193, 200, 14)                    # terrace 2
L.put(196, 17, '3')
L.row(194, 16, "oooo")
L.row(197, 18, "U")
L.ground(201, 202, 11)                    # stairs down
L.ground(203, 204, 8)
L.ground(205, 206, 6)
L.ground(207, 219, G)
L.put(213, G, '5'); L.put(211, G + 7, '4')
L.coins_arc(210, G + 2, 6, rise=1)
L.put(208, G + 2, '*')

# ------------------------------------------------------------------ G: the Jelly Well (climax)
D = 11                                    # well offset
WL, WR = 209 + D, 223 + D                 # walls
L.ground(WL, WR, G)
L.rect(WL, 8, WL, 25)                     # west wall (door at the bottom)
L.rect(WR, 0, WR, 25)                     # east wall
L.clear(WR, 19, WR, 22)                   # door at the top
L.rect(WL, 25, WR, 25)                    # roof
pen(212 + D, G)                               # L0: ground pen (west)
L.rect(216 + D, 6, 222 + D, 8); pen(218 + D, 9)     # L1: east ledge, surface 9
L.rect(210 + D, 11, 215 + D, 13); pen(211 + D, 14)    # L2: west ledge, surface 14
L.rect(214 + D, 18, 222 + D, 18)                  # L3: top bridge, surface 19 (clear of both bounce columns)
L.row(217 + D, 19, "ooo")
L.row(216 + D, 11, "oo")
L.put(210 + D, 16, 'g')
L.put(216, G, '!')
signs.append((G, 216, "The Jelly Well: no stairs, no springs. Bounce blob to blob up the ledges and out the top!"))
# valley rim and exit
L.ground(WR + 1, W - 1, 19)
L.coins_arc(225 + D, 20, 5, rise=1)
L.put(228 + D, 19, '@')
L.put(231 + D, 19, '2')
sign(234 + D, 19, "Bouncy work! Past this valley the Ancient Root Temple waits, and with it the Root Key.")
L.put(W - 4, 19, 'Q')

signs.sort()
L.save("w18", "Sugarberry Orchard Valley", enemies="1=26 2=17 3=11 4=5 5=2", par=110,
       signs=[t for _, _, t in signs])
print("ok")
