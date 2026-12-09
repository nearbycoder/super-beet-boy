import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
from levelkit import Level

# World 8 - Abyssal Sunken Greenhouse (deep dive + boss: Tidecrusher Snapper).
# Leap off the wreck dock into the abyss, zig-zag down through the collapsed glass shelves,
# cruise the flooded planter hall (snappers, chompers, puffers), rest in an air dome, rise up the
# root vent into the dry boiler walk and face the Tidecrusher in a dry arena.
# Medallion: a frozen seed vault off the air dome, sealed by a Frozen gate (Chili Flame, W10).
W, H = 222, 30
S = 21                                    # sea surface (top row of water)
L = Level(W, H)

# ---------------------------------------------------------------- 0-17 wreck dock
L.ground(0, 17, S + 1)
L.put(3, S + 1, 'P')
L.put(6, S + 1, '!')
L.coins_arc(8, S + 3, 6, rise=2)
L.put(13, S + 1, '1')
L.row(10, S + 5, "?B?")

# ---------------------------------------------------------------- 18-50 the descent: zig-zag through broken glass shelves
L.ground(18, 50, 2)
L.rect(51, 9, 56, H - 1)                  # east wall of the shaft (the hall opens below it)
L.water(18, 2, 50, S, "w")
L.rect(18, 16, 43, 16)                    # shelf 1 (gap on the east)
L.rect(25, 10, 50, 10)                    # shelf 2 (gap on the west)
L.rect(18, 5, 41, 5)                      # shelf 3 (gap on the east)
L.row(22, S - 1, "o o o o")
L.vline(47, 12, 19, 'o')
L.row(28, 13, "o o o o o")
L.vline(21, 6, 9, 'o')
L.row(30, 7, "o o o")
L.put(35, 18, '2')                        # puffers hang in the lanes, not in the gaps
L.put(36, 12, '2')
L.put(30, 3, '1')                         # a snapper on the shaft floor
L.put(46, 7, 'g')
L.put(29, S + 3, '4')                     # a snap-pea leaping over the surface

# ---------------------------------------------------------------- 51-99 flooded planter hall (y=2..8)
L.ground(51, 99, 2)
L.water(51, 2, 99, 8, "w")
L.rect(57, 9, 99, H - 1)                  # glass roof (and solid bedrock above)
L.ground(60, 62, 4); L.put(61, 4, '3')    # planter with a chomper
L.row(59, 6, "o   o")
L.put(66, 2, '1')
L.put(64, 8, '?'); L.put(68, 8, 'H')      # bump from below while swimming
L.ground(72, 74, 4); L.row(72, 4, "ooo")
L.put(78, 5, '2')
# air dome (x 80-88): water to y=9, dry above with ledges and a checkpoint
L.clear(80, 9, 88, 15)
L.water(80, 9, 88, 10, "w")
L.rect(80, 10, 81, 10); L.rect(87, 10, 88, 10)
L.put(80, 11, '@')
L.row(83, 12, "ooo")
L.row(83, 14, "?U?")
# frozen seed vault (medallion) east of the dome
L.clear(89, 11, 95, 13)
L.rect(89, 10, 95, 10)
L.vline(89, 11, 13, 'F')
L.put(93, 11, 'M')
L.put(91, 11, 'o'); L.put(92, 11, 'o')
L.ground(91, 93, 4); L.put(92, 4, '3')
L.put(96, 2, '1')
L.row(90, 6, "o o")

# ---------------------------------------------------------------- 100-107 root vent: rise to the boiler walk
L.ground(100, 107, 2)
L.water(100, 2, 107, 11, "w")
L.rect(108, 0, 110, 11)
L.rect(100, 18, 107, H - 1)
L.rect(104, 6, 107, 6)                    # vent baffles: weave upward
L.rect(100, 9, 102, 9)
L.vline(102, 3, 5, 'o'); L.vline(105, 7, 10, 'o')
L.put(103, 13, 'o')

# ---------------------------------------------------------------- 108-151 boiler walk (dry)
G = 12
L.ground(108, 153, G)
L.rect(108, 22, 152, H - 1)               # pipe-choked ceiling
L.put(112, G, '!')
L.put(117, G, '1')
L.row(115, G + 4, "B?B?B")
L.clear(121, 2, 127, G - 1)               # a flooded sump pit
L.ground(121, 127, 6)
L.water(121, 6, 127, G - 1, "~")
L.put(124, 7, '2')
L.row(122, G + 3, "=====")
L.row(122, G + 4, "ooooo")
L.ground(130, 132, G + 2); L.put(131, G + 2, '3')
L.put(136, G, '4')
L.ground(139, 141, G + 2)
L.put(140, G + 2, '*')                    # a heart berry before the boss
L.put(144, G, '1')
L.put(149, G, '@')

# ---------------------------------------------------------------- 153-188 Tidecrusher arena (dry, validated template)
A = 154
L.ground(A, A + 35, G)
L.clear(A - 2, G, A + 37, G + 13)
L.put(A, G + 13, '['); L.put(A + 35, G + 13, ']')
L.rect(A - 2, G + 14, A + 37, G + 15)
L.rect(A - 2, G + 16, A + 37, H - 1)
L.row(A + 10, G + 4, "====="); L.row(A + 20, G + 4, "=====")
L.put(A + 25, G, 'Z')

# ---------------------------------------------------------------- 190-227 exit corridor
L.ground(A + 36, W - 1, G)
L.rect(A + 38, G + 10, W - 1, H - 1)
L.put(A + 40, G, '!')
L.coins_arc(A + 43, G + 2, 6, rise=2)
L.put(W - 6, G, 'Q')

# ---------------------------------------------------------------- spliced in at x=134: the pump room (whip-zip over a flooded tank)
CW = 36
C = Level(CW, H)
C.ground(0, CW - 1, G)
C.rect(0, 22, CW - 1, H - 1)
C.clear(4, 3, 31, G - 1); C.ground(4, 31, 3); C.water(4, 3, 31, G - 1, "w")
C.rect(10, 8, 11, G + 1); C.rect(18, 8, 19, G + 2); C.rect(25, 8, 26, G + 1)   # pipe stacks: swim under them if you fall
C.put(14, G + 7, 'O'); C.put(22, G + 8, 'O')
C.coins_arc(5, G + 2, 6, rise=2); C.coins_arc(12, G + 4, 6, rise=2); C.coins_arc(20, G + 4, 5, rise=2)
C.put(18, G + 3, '4')
C.row(17, G + 7, "?U")
C.put(15, 6, '2')
C.row(8, 4, "o o o"); C.put(22, 3, 'g')
C.put(33, G, '1')
for y in range(H):
    L.g[y][134:134] = C.g[y]
L.w += CW

L.save("w08", "Abyssal Sunken Greenhouse", enemies="1=13 2=14 3=3 4=2", par=150, signs=[
    "The old glasshouse sank beneath the lagoon. Dive in! Your Dewdrop Aqua lets you sink through the abyssal gloom.",
    "The boiler walk is dry. Something enormous clacks its claws behind the far doors. Stomp it when it's dizzy!",
    "The Tidecrusher is beaten! The tide is turning... onward to the icy Frostmint Peaks.",
])
print("ok")
