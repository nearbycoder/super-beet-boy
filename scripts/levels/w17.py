import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
from levelkit import Level

# World 17 - Thunder-Citron Spire: an updraft tower climb.
# Enter the storm courtyard from the west at the bottom, then climb five storeys of a hollow
# lightning tower. Storeys zig-zag east/west and are joined by roaring updraft shafts (hold Jump
# with the Maple Cape to ride them). Exit east across the rooftop at the very top.
# Medallion: sealed in the rooftop lightning-rod vault behind a Root Key gate (come back from W19).
W, H = 180, 58
L = Level(W, H)

def updraft(x0, x1, y0, y1):
    for x in range(x0, x1 + 1):
        for y in range(y0, y1 + 1):
            if L.get(x, y) == '.':
                L.put(x, y, '|')

def spikes(x0, x1, y):
    for x in range(x0, x1 + 1):
        if L.get(x, y) == '.' and L.get(x, y - 1) == '#':
            L.put(x, y, '^')

# ------------------------------------------------------------------ frame of the tower
WL, WR = 36, 141           # west wall x 36-37, east wall x 141-142; interior 38..140
S = [2, 13, 24, 35, 46]    # storey surfaces (slabs sit one row below)
TOP = H - 1               # walls run to the top row so nothing can glide over them
L.rect(WL, 0, WL + 1, TOP)
L.rect(WR, 0, WR + 1, TOP)
L.ground(WL, WR + 1, 2)
L.clear(WL, 2, WL + 1, 5)              # west door at the bottom
L.clear(WR, 46, WR + 1, 49)            # east door at the top
L.rect(38, 12, 138, 12)               # S1 slab (shaft A hole at 139-140)
L.rect(40, 23, 140, 23)               # S2 slab (shaft B hole at 38-39)
L.rect(38, 34, 138, 34)               # S3 slab (shaft C hole at 139-140)
L.rect(40, 45, 140, 45)               # S4 slab (shaft D hole at 38-39)
updraft(139, 140, 2, 14)              # shaft A  S0 -> S1
updraft(38, 39, 13, 25)               # shaft B  S1 -> S2
updraft(139, 140, 24, 36)             # shaft C  S2 -> S3
updraft(38, 39, 35, 47)               # shaft D  S3 -> S4


# ------------------------------------------------------------------ storm courtyard (x 0..35)
L.ground(0, 35, 2)
L.put(3, 2, 'P')
L.put(6, 2, '!')
L.coins_arc(9, 4, 5, rise=2)
L.row(13, 6, "?B?")
L.put(18, 2, '4')
# the updraft gate: a wall too tall to jump, with a vent on either side
L.ground(26, 30, 9)
updraft(24, 25, 2, 10)
updraft(31, 32, 2, 10)
L.coins_arc(26, 10, 5, rise=1)
L.put(28, 13, 'U')

# ------------------------------------------------------------------ S0 lobby (y=2, heading east)
s = S[0]
L.coins_arc(40, s + 1, 5, rise=1)
L.put(47, s, '3')
L.row(52, s + 4, "?B?B?")
L.put(56, s, '4')
# side vent to a shelf with a gem
updraft(62, 62, s, s + 6)
L.row(63, s + 6, "=====")
L.row(63, s + 7, "oogoo")
L.put(66, s, '@')
L.rect(72, s, 73, s + 1)
L.put(78, s, '3')
# first vent over spikes
spikes(84, 92, s)
updraft(87, 88, s + 1, s + 6)
L.coins_arc(83, s + 4, 11, rise=3)
L.put(97, s + 6, '1')
L.ground(100, 108, s + 3)
L.coins_arc(101, s + 4, 7, rise=1)
L.put(112, s + 4, '5')
L.put(118, s, '@')
L.row(122, s + 4, "?H?")
L.put(128, s, '3')
L.row(131, s + 1, "ooo")

# ------------------------------------------------------------------ S1 vent garden (y=13, heading west)
s = S[1]
L.row(132, s + 1, "ooo")
L.put(127, s, '!')
spikes(60, 122, s)
# elements from east to west
updraft(117, 118, s, s + 6)
L.rect(110, s, 111, s + 2)
L.row(110, s + 3, "oo")
updraft(103, 104, s, s + 7)
L.row(95, s + 3, "xxx")
updraft(88, 89, s, s + 6)
L.rect(80, s, 81, s + 3)
L.put(80, s + 4, 'g')
updraft(72, 73, s, s + 6)
L.rect(65, s, 66, s + 2)
L.row(98, s + 8, "ooooo")
L.row(76, s + 8, "ooooo")
L.put(108, s + 7, '1')
L.put(85, s + 7, '1')
L.put(96, s + 5, '2')
L.put(54, s, '@')
L.row(46, s + 4, "?B?")
L.put(50, s, '4')
L.coins_arc(40, s + 1, 4, rise=0)

# ------------------------------------------------------------------ S2 gear gallery (y=24, heading east)
s = S[2]
L.put(48, s, '3')
L.coins_arc(50, s + 1, 6, rise=2)
spikes(60, 92, s)
L.rect(68, s, 69, s + 1); L.rect(84, s, 85, s + 1)
L.put(63, s + 1, 'm')
L.put(77, s + 1, 'm')
L.put(90, s + 1, 'm')
L.put(72, s + 5, '5')
L.put(87, s + 5, '5')
L.row(74, s + 6, "ooooo")
L.vline(100, s, s + 8, 'c')            # crystal seal: Comet Dash
L.put(98, s, '@')
L.put(108, s, '4')
L.row(112, s + 4, "?B?")
# vertical lift to a gem nook near the ceiling
L.put(118, s, 'n')
L.row(120, s + 7, "===")
L.row(120, s + 8, "ogo")
L.put(126, s, '3')
L.coins_arc(129, s + 1, 6, rise=1)

# ------------------------------------------------------------------ S3 storm cistern (y=35, heading west)
s = S[3]
L.row(132, s + 1, "ooo")
L.put(128, s, '@')
# thorn hedge doorway (Briar Whip)
L.rect(118, s + 3, 119, s + 9)
L.rect(118, s, 119, s + 2, 't')
L.put(112, s, '3')
# tall wall crossed with updraft vents on both sides
L.rect(98, s, 99, s + 6)
updraft(100, 101, s, s + 8)
updraft(96, 97, s, s + 8)
L.row(98, s + 7, "oo")
# lava cistern with crumble stepping stones
for x in range(60, 89):
    L.put(x, s, 'L')
L.row(62, s + 3, "xxx")
L.row(70, s + 4, "xxx")
L.row(78, s + 3, "xxx")
L.row(85, s + 3, "xx")
L.coins_arc(63, s + 6, 22, rise=2)
L.put(74, s + 8, '1')
L.put(82, s + 7, '2')
L.put(54, s, '@')
L.row(46, s + 4, "?H?")
L.put(48, s, '4')

# ------------------------------------------------------------------ S4 lightning crown (y=46, heading east)
s = S[4]
L.put(42, s, '!')
L.coins_arc(44, s + 1, 5, rise=1)
L.put(50, s + 6, '5')
spikes(58, 128, s)
L.rect(64, s, 65, s + 2)
updraft(70, 71, s, s + 9)
L.rect(78, s, 79, s + 3)
L.put(78, s + 4, 'g')
updraft(85, 86, s, s + 8)
L.rect(94, s, 95, s + 2)
updraft(101, 102, s, s + 9)
L.rect(110, s, 111, s + 3)
updraft(117, 118, s, s + 8)
L.rect(124, s, 125, s + 2)
L.put(76, s + 8, '1'); L.put(92, s + 8, '1'); L.put(108, s + 8, '1')
L.put(98, s + 6, '2')
L.row(80, s + 10, "ooooo"); L.row(104, s + 10, "ooooo")
L.vline(134, s, s + 3, 'i')           # ice plug (Chili Flame)
L.put(131, s, '@')
L.row(136, s + 1, "ooo")

# ------------------------------------------------------------------ rooftop (x 143.., y=46)
L.rect(143, 45, 158, 45)              # sky bridge
L.rect(159, 0, W - 1, 45)             # storm-cloud cliff
L.coins_arc(144, s + 1, 5, rise=1)
L.put(150, s, '!')
L.put(156, s, '4')
# lightning-rod vault floating above the walkway: ride the vent, then the double Root Key door
updraft(161, 162, s, s + 8)
L.rect(163, 51, 173, 51)              # vault floor (ledge at 163)
L.rect(164, 55, 173, 56)              # vault roof
L.rect(173, 52, 173, 54)              # back wall
L.vline(164, 52, 54, 'K')
L.vline(165, 52, 54, 'K')
L.put(169, 52, 'M')
L.put(167, 52, 'o'); L.put(171, 52, 'o')
L.coins_arc(166, s + 1, 6, rise=1)
L.put(W - 4, s, 'Q')

L.save("w17", "Thunder-Citron Spire", enemies="1=22 2=25 3=15 4=21 5=27", par=120, signs=[
    "The Spire hums with storm wind. Step into a crackling updraft and HOLD Jump: your Maple Cape rides it up!",
    "The vent garden: ride vent to vent over the spikes. Volt Citrons spark overhead, so keep your eyes up.",
    "Lightning crown above! Hop the vents, melt the ice plug with Chili Flame, and the rooftop is yours.",
    "Rooftop at last. The lightning-rod vault only opens for the Ancient Root Key. Sugarberry Orchard Valley lies east.",
])
print("ok")
