import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
from levelkit import Level

# World 7 - Coral Tidepool Lagoon (relic world: Dewdrop Aqua).
# Teach shallow swimming, tease an abyssal pool you can't dive yet, whip-zip the hook lagoon,
# lash through an urchin arch, climb the shell terraces, drill into the reef temple and claim the
# Dewdrop Aqua. The temple's only other exit is DOWN: a flooded shaft, a tunnel under the reef and a
# long coral cave. Medallion: on the shell terraces, sealed by a crystal gate (Comet Dash, W13).
W, H = 222, 22
G = 9                                     # beach surface height
L = Level(W, H)


def pool(x0, x1, bottom, surface, ch="~"):
    """Dig columns x0..x1 down to a floor at `bottom` and flood them up to y=surface (inclusive)."""
    L.clear(x0, bottom, x1, H - 1)
    L.ground(x0, x1, bottom)
    L.water(x0, bottom, x1, surface, ch)


# ---------------------------------------------------------------- 0-29 sunny beach start
L.ground(0, 29, G)
L.put(3, G, 'P')
L.put(6, G, '!')
L.coins_arc(9, G + 2, 5, rise=2)
L.row(13, G + 4, "?B?")
L.put(19, G, '1')
L.row(22, G + 3, "===")
L.row(22, G + 4, "ooo")
L.put(27, G, '3')                         # shellback radish: kick its shell at the crab

# ---------------------------------------------------------------- 30-43 shallow tidepool (learn to paddle)
pool(30, 43, 4, G - 1)
L.row(32, 5, "o o o")
L.row(38, 6, "o o")
L.put(36, 4, '2')                         # a puffer melon bobbing in the pool
L.put(34, G + 3, 'o'); L.put(40, G + 3, 'o')

# ---------------------------------------------------------------- 44-61 beach, crab ambush
L.ground(44, 61, G)
L.row(47, G + 4, "?U?")
L.put(52, G, '1')
L.ground(55, 57, G + 2)                   # a coral bump
L.coins_arc(54, G + 3, 5, rise=1)
L.put(59, G, '!')                         # abyssal-pool warning
L.put(61, G, '1')

# ---------------------------------------------------------------- 62-79 abyssal tease pool (can't dive yet)
pool(62, 79, 3, G - 1, "w")
L.put(70, 3, 'g')                         # a gem glinting on the abyssal floor (come back with the Aqua)
L.put(66, 3, 'o'); L.put(74, 3, 'o')
L.row(65, G + 2, "==")
L.row(70, G + 3, "===")
L.row(76, G + 2, "==")
L.row(70, G + 4, "ooo")
L.put(71, G + 7, '4')                     # dandelion drifting over the pool

# ---------------------------------------------------------------- 80-99 hook lagoon
L.ground(80, 84, G)
L.put(82, G, '@')
pool(85, 96, 4, G - 1)
L.put(90, 6, '2')
L.put(88, G + 5, 'O'); L.put(93, G + 5, 'O')
L.coins_arc(86, G + 3, 10, rise=3)

# ---------------------------------------------------------------- 97-112 urchin arch (Briar Whip)
L.ground(97, 140, G)
L.rect(104, G + 3, 111, H - 1)            # tall coral reef with a low passage
L.vline(107, G, G + 2, 't')               # sea-urchin thorns: lash them away
L.row(105, G, "o.....o")
L.put(109, G, 'o')
L.put(100, G, '3')

# ---------------------------------------------------------------- 112-128 shell terraces + medallion alcove
L.ground(114, 118, G + 2)
L.ground(119, 123, G + 4)
L.put(121, G + 4, '1')
L.row(116, G + 7, "?H?")
L.row(124, G + 6, "===")
L.rect(126, G + 7, 134, G + 7)            # medallion ledge (surface G+8)
L.rect(129, G + 11, 134, G + 11)          # alcove roof
L.rect(134, G + 8, 134, G + 10)           # alcove back wall
L.vline(129, G + 8, G + 10, 'Y')          # crystal gate (Comet Dash)
L.put(132, G + 8, 'M')
L.put(127, G + 8, 'o'); L.put(131, G + 8, 'g')
L.put(125, G + 10, '4')

# ---------------------------------------------------------------- 124-139 urchin dip, checkpoint
L.clear(125, G - 1, 129, G - 1)
L.hline(125, 129, G - 1, '^')             # urchin bed in a shallow dip
L.coins_arc(124, G + 1, 7, rise=3)
L.put(133, G, '1')
L.put(137, G, '@')

# ---------------------------------------------------------------- 140-152 reef temple (relic)
L.rect(140, 16, 170, H - 1)               # massive reef: no way over the top
L.rect(140, G + 2, 140, 15)               # temple west wall...
L.vline(140, G, G + 1, 'r')               # ...cracked rock door (Acorn Drill)
L.ground(140, 147, G)
L.rect(151, 0, 152, 15)                   # temple east wall
L.put(145, G, '$')
L.row(143, G + 4, "o o o")
L.put(142, G, '!')                        # how to use the Aqua
L.clear(148, 2, 150, G - 1)               # the flooded shaft is the only way on
L.water(148, 2, 150, G - 1, "w")
L.put(149, 6, 'o'); L.put(149, 4, 'o')

# ---------------------------------------------------------------- 151-166 flooded tunnel under the reef
L.ground(148, 170, 2)
L.rect(151, 5, 166, 15)                   # tunnel roof
L.clear(151, 2, 166, 4)
L.water(151, 2, 166, 4, "w")
for x in range(153, 166, 3):
    L.put(x, 3, 'o')
L.put(158, 2, '#')                        # coral hump

# ---------------------------------------------------------------- 167-196 coral cave
L.ground(167, 196, 2)
L.water(167, 2, 196, G - 1, "w")
L.rect(167, 7, 194, 15)                   # reef roof: the cave runs y=2..6 beneath it
L.clear(178, 7, 181, 15); L.water(178, 7, 181, G - 1, "w")   # blowhole (optional surface pocket)
L.row(178, G + 2, "?U?")
L.put(179, G + 4, 'o'); L.put(180, G + 4, 'o')
L.put(180, G - 1, 'g')
L.rect(172, 5, 173, 6)                    # hanging coral tooth: duck under
L.row(170, 3, "o    o")
L.put(179, 4, '2')                        # puffer guarding the blowhole
L.ground(185, 187, 4)                     # coral mound: swim over
L.row(184, 5, "ooooo")
L.put(190, 2, '1')                        # reef snapper prowling the cave floor
L.put(195, 5, 'o'); L.put(195, 7, 'o')

# ---------------------------------------------------------------- 197-221 exit beach
L.ground(197, 221, G)
L.put(200, G, '@')
L.put(204, G, '!')
L.put(208, G, '1')
L.put(212, G, '3')
L.row(206, G + 4, "B?B")
L.coins_arc(213, G + 2, 4, rise=1)
L.put(218, G, 'Q')

# ---------------------------------------------------------------- spliced in at x=80: the sandbar hop
CH = 16
C = Level(CH, H)
C.ground(0, CH - 1, G)
C.clear(4, 5, 11, H - 1); C.ground(4, 11, 5); C.water(4, 5, 11, G - 1)
C.row(6, G + 2, "==="); C.row(6, G + 3, "ooo")
C.put(7, 5, '1')                          # a reef snapper patrolling the sandbar pool floor
C.row(1, G + 4, "?B?")
C.put(13, G, '3')
C.put(8, G + 7, '4')
for y in range(H):
    L.g[y][80:80] = C.g[y]
L.w += CH

# ---------------------------------------------------------------- spliced in at x=44: the coral stairs
C = Level(16, H)
C.ground(0, 15, G)
C.ground(3, 5, G + 2); C.ground(6, 9, G + 4); C.ground(10, 12, G + 2)
C.row(6, G + 8, "?H?")
C.coins_arc(2, G + 3, 12, rise=3)
C.put(8, G + 4, '1')
C.put(14, G, '3')
for y in range(H):
    L.g[y][44:44] = C.g[y]
L.w += 16

L.save("w07", "Coral Tidepool Lagoon", enemies="1=13 2=14 3=1 4=5", par=110, signs=[
    "Tidepools! In water, tap Jump to paddle up. Reef Snappers charge when they spot you - hop over them.",
    "This pool is abyssal: its current shoves you back up. Only the Dewdrop Aqua lets a beet dive deep.",
    "The Dewdrop Aqua! Now abyssal water lets you sink and swim. Action fires bubbles. The way on is down!",
    "Sunlight again! The Sunken Greenhouse lies beneath the waves to the east. Something huge snaps down there...",
])
print("ok")
