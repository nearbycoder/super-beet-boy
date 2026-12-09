import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
from levelkit import Level

# World 19 - Ancient Root Temple Ruins: a temple of trials that demands every relic, in the order
# they were earned. Six sealed halls under one stone roof:
#   1 Briar Hall   - Whip gate, vine-hook climb up two ledges, thorn curtains, skeleton guards
#   2 Acorn Crypt  - Drill gate, cracked-rock walls, drill-dive into a gem vault (spring back out)
#   3 Drowned Hall - Dewdrop Aqua: dive under two hanging stone curtains through abyssal water
#   4 Frost Hall   - Chili gate, ice walls, an ice-plugged pillar stair, armoured Rutabaga Sentinel
#   5 Crystal Hall - Dash gate, crystal walls, Grimstone crushers over a low gallery
#   6 Wind Hall    - Maple Cape: ride twin updrafts over a spike floor up to the raised sanctum
# The sanctum holds the Ancient Root Key, and its first use is right there: the reliquary
# (medallion) and the east door are both Root-Key gates.
W, H = 260, 24
G = 3
L = Level(W, H)
signs = []

def sign(x, y, text):
    L.put(x, y, '!')
    signs.append((y, x, text))

def gate(x, ch, h=4, top=19):
    """A wall column at x from the top of a floor gate up to the roof."""
    L.rect(x, G + h, x, top)
    L.vline(x, G, G + h - 1, ch)

def updraft(x0, x1, y0, y1):
    for x in range(x0, x1 + 1):
        for y in range(y0, y1 + 1):
            if L.get(x, y) == '.':
                L.put(x, y, '|')

ROOF0, ROOF1 = 24, 252
L.ground(0, W - 1, G)
L.rect(ROOF0, 20, ROOF1, H - 1)           # the temple roof (runs to the top row: no going over it)

# ------------------------------------------------------------------ approach
L.put(3, G, 'P')
sign(6, G, "The Root Temple tests every relic you carry, in the order you earned them. Its heart keeps the Ancient Root Key.")
L.coins_arc(8, G + 1, 5, rise=2)
L.row(12, 7, "?B?")
L.put(16, G, '1')
L.put(20, G, '@')
L.rect(24, 8, 25, 19)                     # entrance arch

# ------------------------------------------------------------------ 1 Briar Hall (whip)  x 26..71
gate(29, 'V')
L.put(34, G, '1')
L.coins_arc(31, G + 1, 4, rise=1)
L.ground(40, 45, 8)                       # ledge 1
L.ground(46, 64, 13)                      # ledge 2
L.put(38, 9, 'O')
L.put(44, 14, 'O')
L.row(41, 9, "ooo")
L.rect(51, 13, 52, 19, 't')               # thorn curtains
L.put(55, 13, '1'); L.put(48, 13, '3')
L.rect(59, 13, 60, 19, 't')
L.row(61, 14, "og")
L.ground(65, 68, 8)                       # step down (hooks lead back up when going west)
L.put(66, 14, 'O')
L.put(70, 9, 'O')

# ------------------------------------------------------------------ 2 Acorn Crypt (drill)  x 69..104
o = 6
L.put(64 + o, G, '@')
gate(66 + o, 'R')
L.ground(70 + o, 71 + o, 5)
L.ground(72 + o, 96 + o, 7)
L.rect(78 + o, 7, 79 + o, 19, 'r')        # cracked-rock walls
L.rect(91 + o, 7, 92 + o, 19, 'r')
L.clear(82 + o, 3, 88 + o, 5)             # gem vault under the floor
L.rect(84 + o, 6, 85 + o, 6, 'r')         # drill-dive plug
L.put(84 + o, 3, 'S')
L.put(87 + o, 3, 'g'); L.put(82 + o, 3, 'o'); L.put(83 + o, 3, 'o')
L.put(87 + o, 7, '6')
L.row(80 + o, 11, "oooooooooo")
L.put(95 + o, 7, '1'); L.put(75 + o, 7, '6')
L.ground(97 + o, 98 + o, 5)

# ------------------------------------------------------------------ 3 Drowned Hall (aqua)  x 105..152
o = 6
L.put(100 + o, G, '@')
L.ground(102 + o, 103 + o, 6)
L.ground(104 + o, 105 + o, 9)
L.ground(106 + o, 107 + o, 12)
sign(104 + o, 9, "The Drowned Hall. Stone curtains hang into the abyss: only the Dewdrop Aqua lets you dive beneath them.")
L.water(108 + o, G, 144 + o, 11, 'w')
L.rect(116 + o, 5, 118 + o, 19)           # hanging stone curtains
L.rect(132 + o, 5, 134 + o, 19)
L.row(115 + o, 3, "ooooo")
L.row(131 + o, 3, "ooooo")
L.put(125 + o, 6, '7')
L.put(140 + o, 5, '7')
L.row(109 + o, 9, "o  o  o")
L.row(121 + o, 8, "o  g  o")
L.ground(145 + o, 148 + o, 12)
L.ground(149 + o, 150 + o, 9)
L.put(147 + o, 12, '3'); L.put(154 + o, G, '1')
L.ground(151 + o, 152 + o, 6)

# ------------------------------------------------------------------ 4 Frost Hall (chili)  x 163..192
gate(163, 'F')
L.put(165, G, 'n')                        # root elevator up to the frost gallery
L.ground(167, 184, 10)                    # upper frost gallery
L.row(167, 14, "?i?i?")
L.put(171, 14, '4')
L.rect(174, 10, 175, 11, 'i')             # ice wall (melt a doorway)
L.rect(174, 12, 175, 19)
L.coins_arc(176, 11, 6, rise=1)
L.put(180, 10, '5')                       # Rutabaga Sentinel
L.put(183, 14, '4')
L.ground(185, 186, 7)                     # steps down (and up, going west)
L.ground(187, 188, 4)
L.put(186, 7, '1')
L.put(191, G, '@')

# ------------------------------------------------------------------ 5 Crystal Hall (dash)  x 193..222
o = 26
gate(168 + o, 'Y')
L.rect(176 + o, 3, 177 + o, 19, 'c')      # crystal wall
L.put(180 + o, G, '3')
L.rect(182 + o, 12, 195 + o, 19)          # low gallery ceiling
L.put(185 + o, 10, '2'); L.put(191 + o, 10, '2')   # Grimstone crushers
L.row(183 + o, G + 1, "oooooooooooo")

# ------------------------------------------------------------------ 6 Wind Hall (cape) + sanctum
o = 26
L.row(197 + o, G, "^^^^^^^^^^^")
updraft(197 + o, 198 + o, G + 1, 9)
L.rect(201 + o, G, 202 + o, 7)            # pillar between the vents
L.row(201 + o, 8, "og")
L.put(204 + o, 11, '4')
updraft(205 + o, 207 + o, G, 14)
L.ground(208 + o, ROOF1, 12)              # raised sanctum floor (x 234..)
L.put(235, 12, '@')
sign(237, 12, "The Ancient Root Key! Root-sealed doors swing open at its touch. Try the reliquary, then head east to the Starlight Citadel.")
L.ground(238, 241, 13)                    # altar (also the step up to the reliquary)
L.put(240, 13, 'k')
L.rect(242, 15, 248, 15)                  # reliquary floor
L.vline(242, 16, 18, 'K')
L.rect(248, 16, 248, 19)
L.put(245, 16, 'M')
L.put(244, 16, 'o'); L.put(246, 16, 'o')
# east door
L.rect(ROOF1, 16, ROOF1, 19)
L.vline(ROOF1, 12, 15, 'K')
# outside: stairs down to the exit
L.ground(ROOF1 + 1, ROOF1 + 2, 9)
L.ground(ROOF1 + 3, ROOF1 + 4, 6)
L.coins_arc(ROOF1 + 3, 10, 4, rise=2)
L.put(W - 2, G, 'Q')

signs.sort()
L.save("w19", "Ancient Root Temple Ruins", enemies="1=18 2=19 3=23 4=27 5=28 6=24 7=14", par=140,
       signs=[t for _, _, t in signs])
print("ok")
