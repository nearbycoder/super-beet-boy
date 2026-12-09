import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
from levelkit import Level

# World 15 - Golden Maple Canopy (vertical). Climb a giant maple, tier by tier, zig-zagging along its limbs:
#   T0 forest floor -> spring up to T1 (whip hook over a broken limb, crumbling bark) -> hook-swing to T2
#   (crumble bridge, thumpers) -> gear lift to T3 (moving bough over a gap, dandelions) -> leaf stair to T4,
#   where the Maple Cape waits. Then ride the warm updrafts and glide across the crown to the east bough.
# Westbound (no Cape needed): drop off the east bough into the hollow and walk back through the root tunnel.
# Medallion: in the root vault down in the hollow, behind a Root Key gate (W19).
OX = 36                                            # the climb sits east of a forest-floor intro
W, H = 124 + OX, 50

class Shifted(Level):
    ox = 0
    def put(self, x, y, ch): Level.put(self, x + self.ox, y, ch)
    def get(self, x, y): return Level.get(self, x + self.ox, y)

L = Shifted(W, H)

def sign(x, y, text, _s=[]):
    L.put(x, y, '!'); _s.append((y, x + L.ox, text)); return _s

# --- forest-floor intro (unshifted) ----------------------------------------------------------------
L.ground(0, 35, 2)
L.put(3, 2, 'P')
sign(6, 2, "The Golden Maple! Its limbs climb above the clouds. Spring up, swing on the vines, keep climbing.")
L.coins_arc(9, 3, 4, rise=1)
L.ground(13, 15, 4)                                # fallen log
L.coins_arc(12, 5, 5, rise=1)
L.put(20, 2, '2')
L.row(22, 6, "?B?")
L.ground(26, 27, 3)
L.put(31, 2, '4')
L.coins_arc(28, 3, 6, rise=2)
L.rect(38, 6, 40, 49)                              # the maple's western flank (you walk in under its roots)
L.ox = OX                                          # everything below is placed relative to the climb
# --- T0: forest floor ------------------------------------------------------------------------------
L.ground(0, 54, 2)
L.coins_arc(9, 3, 6, rise=2)
L.put(16, 2, '2')                                  # Snap-Pea Hopper
L.row(20, 6, "?B?")
L.put(27, 2, '4')                                  # Acorn Bomber
L.coins_arc(30, 3, 6, rise=2)
L.put(38, 2, '2')
L.put(48, 2, 'S')                                  # spring up to T1
L.vline(48, 5, 9, 'o')
# the giant trunk, with a root tunnel through its base (the way back west)
L.rect(55, 0, 62, 40)
L.clear(55, 2, 62, 4)
L.row(56, 2, "oooooo")
# --- T1 (surface 12), westbound ---------------------------------------------------------------------
L.rect(8, 10, 46, 11)
L.rect(51, 10, 54, 11)
L.put(38, 15, '1')                                 # Nectar Hornet
sign(44, 12, "A vine hook! Press Power near it with the Briar Whip to zip up, then jump off.")
L.clear(30, 10, 35, 11)                            # broken limb: zip across on the vine hook
L.put(32, 17, 'O')
L.coins_arc(29, 13, 8, rise=2)
L.clear(18, 10, 24, 10)                            # rotten bark: a crumbling stretch
L.hline(18, 24, 11, 'x')
L.put(14, 12, '2')
L.row(12, 15, "?H?")
L.put(11, 17, 'O')                                 # vine hook up to T2
# --- T2 (surface 20), eastbound ----------------------------------------------------------------------
L.rect(14, 18, 50, 19)
L.put(16, 20, '@')
L.put(24, 20, '3')                                 # Toadstool Thumper
L.clear(28, 18, 33, 19)                            # crumble-leaf bridge over a gap
L.hline(28, 33, 19, 'x')
L.coins_arc(28, 21, 6, rise=1)
L.row(36, 24, "?o?")
L.put(41, 20, '4')
L.put(48, 20, 'n')                                 # gear-free maple lift: T2 -> T3
# --- T3 (surface 28), westbound -----------------------------------------------------------------------
L.rect(10, 26, 44, 27)
L.put(40, 28, '3')
L.clear(22, 26, 32, 27)                            # gap with a moving bough
L.put(27, 27, 'm')
L.coins_arc(22, 30, 11, rise=2)
L.put(29, 33, '5')                                 # Puff Dandelion
L.put(18, 28, '2')
L.row(11, 30, "====")                              # leaf stair up to T4 (surfaces 31, 34)
L.row(12, 33, "====")
L.coins_arc(11, 35, 4, rise=0)
# --- T4 (surface 36): the Maple Cape -------------------------------------------------------------------
L.rect(16, 34, 44, 35)
L.put(18, 36, '*')
sign(21, 36, "The Maple Cape! Hold Jump in the air to glide. Inside warm updrafts, hold Jump to rise.")
L.rect(25, 36, 27, 36)                             # pedestal
L.put(26, 37, '$')
L.coins_arc(30, 37, 8, rise=1)
L.put(38, 36, '1')
# updraft up to the crown, then glide east
for ux in (45, 46, 47):
    L.vline(ux, 21, 47, '|')                       # warm-air chimney up to the crown
L.rect(48, 30, 54, 44)                             # crown A (surface 45): its wall stops you gliding past
L.coins_arc(48, 46, 6, rise=0)
L.coins_arc(55, 47, 16, rise=2)                    # glide line over the trunk top
L.rect(72, 40, 78, 41)                             # mid bough (surface 42)
L.put(75, 42, '1')
for ux in (80, 81, 82):
    L.vline(ux, 3, 48, '|')                        # second updraft, from the hollow floor (recovery) to the sky
L.coins_arc(80, 46, 12, rise=1)
L.row(64, 35, "=" * 27)                           # leaf net (surface 36): a missed glide lands here, by the updraft
L.put(97, 44, '5')
# --- east bough and the hollow below ------------------------------------------------------------------
L.rect(92, 38, 112, 39)                            # east bough (surface 40)
L.rect(113, 0, 123, 41)                            # east crown block
sign(104, 40, "Glide on! Above the maple crown lie the Cloudtop Sky Orchards.")
L.put(120, 42, 'Q')
L.ground(63, 112, 2)                               # the hollow floor (westbound way home)
L.put(80, 2, '4')
L.coins_arc(66, 3, 8, rise=2)
# root vault: double Root Key door
L.rect(105, 2, 112, 6)
L.clear(107, 2, 111, 4)
L.vline(105, 2, 4, 'K'); L.vline(106, 2, 4, 'K')
L.put(110, 2, 'M'); L.put(108, 2, 'o'); L.put(111, 2, 'g')

texts = [t for (y, x, t) in sorted(sign.__defaults__[0])]
L.save("w15", "Golden Maple Canopy", enemies="1=11 2=2 3=10 4=4 5=5", par=150, signs=texts)
print("ok")
