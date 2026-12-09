import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
from levelkit import Level

# World 16 - Cloudtop Sky Orchard. Floating cloud islands over a bottomless sky: glide gap -> an updraft you
# must ride -> the orchard cloud (spring to the treetop cloud, a drifting cloud) -> the storm front, a long
# glide on two updrafts past Gale Albatrosses -> a crumbling wisp bridge -> the Stormwing Albatross's eyrie.
# Medallion: in the cloud cottage on the treetop cloud (spring up), behind a double Root Key door (W19).
W, H = 228, 18
L = Level(W, H)
_signs = []
def sign(x, y, text):
    L.put(x, y, '!'); _signs.append((y, x, text))

# --- start cloud -----------------------------------------------------------------------------------
L.rect(0, 0, 18, 3)
L.put(3, 4, 'P')
sign(6, 4, "Welcome to the Cloudtop Orchards! Hold Jump in mid-air to glide over the open sky.")
L.row(9, 8, "?o?")
L.coins_arc(12, 5, 6, rise=1)
# glide gap 19..28
L.coins_arc(19, 7, 10, rise=2)
L.put(24, 10, '1')                                  # Puff Dandelion
L.row(22, 1, "====")                                # low catch cloud: a short glide still ends on something
# --- island A (surface 4) ------------------------------------------------------------------------------
L.rect(29, 2, 38, 3)
sign(32, 4, "Rising warm air! Glide into an updraft and hold Jump to soar up to the high clouds.")
for ux in range(39, 44):
    L.vline(ux, 0, 14, '|')                         # the updraft you must ride (it also catches a slip)
L.vline(41, 9, 13, 'o')
# --- island B (surface 10): a cloud bank down to the floor of the sky ----------------------------------
L.ground(44, 58, 10)
L.put(52, 14, '4')                                  # Nectar Hornet
L.row(49, 14, "?H?")
L.coins_arc(45, 11, 6, rise=1)
# --- C: the orchard cloud (surface 6) ----------------------------------------------------------------
L.ground(61, 100, 6)
L.vline(59, 0, 9, '|'); L.vline(60, 0, 9, '|')     # a breath of updraft in the seam
L.put(64, 6, '@')
L.put(70, 9, '2')                                   # Volt Citron
L.coins_arc(66, 7, 8, rise=2)
L.put(72, 6, 'S')                                   # spring up to the treetop cloud (just west of its edge)
L.rect(74, 11, 89, 11)                              # treetop cloud (surface 12)
L.row(75, 12, "o.o.o")
L.put(70, 12, '3')                                  # Gale Albatross
# cloud cottage with the medallion, behind a double Root Key door (W19)
L.rect(82, 12, 89, 15)
L.clear(84, 12, 88, 13)
L.vline(82, 12, 13, 'K'); L.vline(83, 12, 13, 'K')
L.put(87, 12, 'M'); L.put(85, 12, 'g')
L.clear(91, 0, 96, 5)                               # a gap with a drifting cloud
L.ground(91, 96, 2)
L.put(93, 5, 'm')
L.coins_arc(90, 8, 8, rise=1)
L.put(98, 9, '2')
# --- D: the storm front: two glides between cloud banks, updraft lanes in the gaps -----------------------
for ux in range(101, 110):
    L.vline(ux, 0, 7, '|')
L.coins_arc(100, 8, 11, rise=3)
L.ground(110, 115, 7)                               # storm cloud bank (surface 7)
L.row(103, 3, "====")                               # low catch cloud inside the updraft lane
L.row(106, 7, "====")                               # wispy lip: rise through it, land on it (a missed glide isn't a fall)
L.put(112, 13, '3')
for ux in range(116, 124):
    L.vline(ux, 0, 7, '|')
L.coins_arc(115, 9, 10, rise=3)
L.put(121, 12, '1')
# --- E: landing bank (surface 8) -------------------------------------------------------------------
L.ground(124, 140, 8)
L.row(119, 8, "=====")                              # wispy lip before the landing bank
L.put(127, 8, '*')
L.put(134, 8, '4')
# --- F: crumbling wisp bridge, then down to the eyrie -----------------------------------------------------
L.hline(141, 152, 7, 'x')
for ux in range(141, 153):
    L.vline(ux, 0, 5, '|')                          # if a wisp gives way, the updraft below catches you
L.coins_arc(141, 9, 12, rise=1)
L.put(147, 12, '2')
L.ground(153, 165, 8)                               # cloud bank G (surface 8)
L.put(158, 8, '1')
L.row(157, 12, "?U?")
L.ground(166, 167, 5)
A, g = 176, 2
L.ground(168, A - 1, g)
L.put(169, g, '@')
sign(171, g, "The Stormwing Albatross nests ahead! Stomp it when it swoops low, and use the perches.")
L.rect(A - 4, g + 3, A - 1, g + 13)                # low eyrie doorway: you walk in on the floor
# --- Stormwing Albatross arena --------------------------------------------------------------------------
L.ground(A, A + 35, g)
L.put(A, g + 13, '['); L.put(A + 35, g + 13, ']')
L.rect(A - 2, g + 14, A + 37, g + 15)
L.row(A + 10, g + 4, "====="); L.row(A + 20, g + 4, "=====")
L.put(A + 25, g, 'Z')
# --- exit ---------------------------------------------------------------------------------------------
L.ground(A + 36, W - 1, g)
L.coins_arc(A + 38, g + 1, 6, rise=2)
sign(219, g, "The storm has passed! East, the Thunder-Citron Spire crackles on the horizon.")
L.put(224, g, 'Q')

L.save("w16", "Cloudtop Sky Orchard", enemies="1=5 2=22 3=25 4=11", par=170,
       signs=[t for (y, x, t) in sorted(_signs)])
print("ok")
