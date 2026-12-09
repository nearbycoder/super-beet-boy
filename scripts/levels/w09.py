import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
from levelkit import Level

# World 9 - Frostmint Glacier Peaks: the whole world is slippery (WorldInfo.slippery).
# Learn to feather the slide on the trailhead, hop the icicle pillars, skate the frozen pond's floes,
# climb the summit, then ride the Great Slide down and fly off its lip. A low ice cave with swooping
# bats and brittle brick walls leads to the exit. Medallion: a frost vault sealed with solid ice (Chili Flame, W10).
W, H = 252, 20   # +8 spliced = 260
G = 3
L = Level(W, H)

# ---------------------------------------------------------------- 0-33 trailhead and the frozen chimney (zig-zag up on slick ice)
L.ground(0, 33, G)
L.put(3, G, 'P')
L.put(6, G, '!')
L.coins_arc(7, G + 2, 3, rise=1)
L.rect(10, G + 3, 10, H - 1)              # chimney west wall (door at the bottom)
L.rect(11, G + 3, 22, G + 4)              # ice shelf 2 (open at the east end)
L.ground(25, 26, G + 2)                   # step
L.put(16, G, '4')
L.row(13, G + 1, "o o o")
L.rect(11, G + 7, 12, G + 7)              # perch
L.row(15, G + 5, "o o o")
L.put(19, G + 5, '4')
L.rect(14, G + 8, 26, G + 9)              # ice shelf 3
L.row(17, G + 13, "?B?")
L.rect(27, G, 27, H - 1)                  # chimney east wall...
L.clear(27, G + 10, 27, G + 12)           # ...with a window at the top
L.coins_arc(26, G + 11, 5, rise=1)
L.row(28, G + 2, "=="); L.row(29, G + 5, "=="); L.row(28, G + 8, "==")   # icicle ledges down the outside
L.ground(31, 33, 1)
L.water(31, 1, 33, G - 1)                 # slush puddle

# ---------------------------------------------------------------- 34-59 icicle pillars (land and stop on narrow ice)
L.ground(34, 59, G)
L.ground(36, 38, G + 2)
L.ground(42, 44, G + 4)
L.put(43, G + 4, '1')                     # broccoling lobbing snowballs from its perch
L.ground(48, 50, G + 6)
L.row(48, G + 7, "ooo")
L.ground(54, 56, G + 3)
L.put(46, G + 9, '2')
L.row(40, G + 8, "?H?")
L.hline(45, 47, G - 1, '^'); L.hline(51, 53, G - 1, '^')   # icicle beds between the pillars
L.put(58, G, '3')                         # a shellback: kick it and watch the shell skate

# ---------------------------------------------------------------- 60-86 frozen pond with ice floes
L.ground(60, 86, 1)
L.water(60, 1, 86, G - 1)
L.row(63, G + 1, "===")
L.row(69, G + 2, "===")
L.row(75, G + 1, "===")
L.row(81, G + 2, "===")
L.coins_arc(62, G + 3, 6, rise=2); L.coins_arc(74, G + 3, 6, rise=2)
L.put(71, G + 6, '2')
L.put(66, 1, 'g')

# ---------------------------------------------------------------- 87-118 summit climb
L.ground(87, 92, G + 2)
L.ground(93, 97, G + 5)
L.put(95, G + 5, '4')
L.ground(98, 102, G + 7)
L.ground(103, 118, G + 9)
L.row(99, G + 11, "BUB")
L.put(105, G + 9, '@')
L.put(108, G + 9, '!')
L.put(113, G + 9, '1')
L.coins_arc(109, G + 11, 4, rise=1)

# ---------------------------------------------------------------- 119-150 the Great Slide (a long icy staircase)
top = G + 9
x = 119
while top > G:
    top -= 1
    L.ground(x, x + 2, top)
    L.put(x + 1, top + 2, 'o')
    x += 3
L.put(124, G + 7, '3')                    # a shellback halfway down (stomp it and the shell races you)
L.put(133, G + 4, '4')
L.row(129, G + 9, "?o?")
# lip and jump over the crevasse
L.ground(x, x + 3, G + 1)                 # the lip
lip = x + 4
L.ground(lip, lip + 6, 1)
L.water(lip, 1, lip + 6, G - 1)
L.coins_arc(lip - 1, G + 3, 9, rise=3)
L.put(lip + 3, G + 8, 'U')
cave = lip + 7

# ---------------------------------------------------------------- ice cave: low roof, swooping bats, brick walls
L.ground(cave, cave + 40, G)
L.rect(cave + 2, G + 6, cave + 40, H - 1)  # cave roof (interior y=3..8)
L.put(cave + 1, G, '@')
L.put(cave + 7, G + 4, '5')
L.vline(cave + 11, G, G + 2, 'B')          # brittle brick wall: whip it
L.row(cave + 13, G, "o o o")
L.hline(cave + 17, cave + 18, G - 1, '^')  # icicle bed set into the floor
L.coins_arc(cave + 16, G + 1, 4, rise=1)
L.put(cave + 21, G + 4, '5')
L.put(cave + 24, G, '4')
L.vline(cave + 20, G, G + 1, 'B')
L.ground(cave + 27, cave + 29, G + 2)
L.row(cave + 27, G + 4, "?o?")
L.hline(cave + 31, cave + 32, G - 1, '^')
L.vline(cave + 35, G, G + 2, 'B')
L.put(cave + 37, G + 4, '5')
L.put(cave + 33, G + 1, 'g')
ex = cave + 41
# crumbling snow bridge over a crevasse
L.ground(ex, ex + 3, G)
L.ground(ex + 4, ex + 17, 1)
L.water(ex + 4, 1, ex + 17, G - 1)
L.hline(ex + 4, ex + 17, G - 1, 'x')
L.row(ex + 6, G + 3, "o o o o o")
L.put(ex + 11, G + 6, '2')
L.put(ex + 13, G + 3, 'U')
ex += 18

# ---------------------------------------------------------------- exit: frost vault + summit view
L.ground(ex, W - 1, G)
L.row(ex + 1, G + 1, "==")                 # snow steps up to the vault doorstep
L.row(ex + 4, G + 3, "===")                # doorstep ledge (surface G+4)
L.rect(ex + 7, G + 2, ex + 13, G + 3)      # thick vault floor (you can walk beneath it)
L.rect(ex + 7, G + 7, ex + 13, G + 7)      # vault roof
L.rect(ex + 13, G + 4, ex + 13, G + 6)     # back wall
L.vline(ex + 7, G + 4, G + 6, 'i')         # solid ice: melt it with the Chili Flame
L.put(ex + 11, G + 4, 'M')
L.put(ex + 9, G + 4, 'o'); L.put(ex + 10, G + 4, 'o')
L.put(ex + 2, G, '!')
L.put(ex + 15, G, '1')
L.coins_arc(ex + 17, G + 2, 5, rise=2)
L.put(ex + 23, G, '4')
L.put(W - 4, G, 'Q')

# ---------------------------------------------------------------- spliced in at x=87: snowball alley
CW = 8
C = Level(CW, H)
C.ground(0, CW - 1, G)
C.ground(4, 5, G + 2); C.put(5, G + 2, '1')
C.hline(1, 2, G - 1, '^')
C.coins_arc(0, G + 2, 4, rise=2)
C.put(7, G + 5, '2')
for y in range(H):
    L.g[y][87:87] = C.g[y]
L.w += CW

L.save("w09", "Frostmint Glacier Peaks", enemies="1=9 2=5 3=1 4=0 5=16", par=90, signs=[
    "Brrr! Every surface up here is slick ice. Let go of the stick early - you'll keep sliding!",
    "The Great Slide! Hold Run, ride the ice down and leap at the lip to clear the crevasse.",
    "A frost vault, sealed in solid ice. Only a blazing chili could melt it. The volcano smokes to the east...",
])
print("ok")
