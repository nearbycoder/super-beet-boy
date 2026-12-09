import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
from levelkit import Level

# World 14 - Amethyst Crystal Mines. Crystal veins seal the tunnels (dash through them), and the
# rifts between the galleries are dash gaps. Mine entrance -> fruit-bat cavern -> first dash gap ->
# crusher tunnel -> mine-cart gears over a lava sump -> two-level crystal maze with a crystal gate ->
# the Geode Rift (twin dash gaps) -> the geode heart, where the last pane must be dashed through in mid-air.
# Medallion: sealed in the foreman's vault behind a Root Key gate (W19).
L = Level(260, 18)

# --- 1: Mine entrance (tunnel) ---------------------------------------------------------------
L.ground(0, 24, 3)
L.rect(0, 14, 24, 17)
L.put(3, 3, 'P')
L.put(6, 3, '!')                               # sign 0: crystal veins
L.row(8, 7, "?B?")
L.coins_arc(8, 4, 6, rise=1)
L.vline(15, 3, 5, 'c'); L.rect(15, 6, 15, 13)  # first crystal vein: dash through
L.coins_arc(17, 4, 4, rise=0)
L.put(21, 3, '5')                              # Dry-Root Skeleton miner
# --- 2: Fruit-bat cavern ----------------------------------------------------------------------
L.ground(25, 52, 2)
L.rect(25, 16, 52, 17)
L.ground(31, 32, 5)
L.ground(39, 41, 7)
L.coins_arc(27, 4, 5, rise=2); L.coins_arc(33, 6, 6, rise=2); L.coins_arc(42, 8, 6, rise=2)
L.put(40, 11, 'g')
L.put(36, 10, '1'); L.put(45, 11, '1')         # Amethyst Fruit-Bats
L.row(34, 12, "?H?")
L.put(47, 2, '!')                              # sign 1: dash gaps
# --- 3: ore lift, first dash gap, then the crusher tunnel ----------------------------------------
L.rect(50, 6, 50, 15)                          # lift shaft wall (you walk in under it)
L.put(52, 1, 'n')                              # ore lift 2 -> 8
L.vline(51, 9, 12, 'o')
L.ground(55, 58, 8)
L.put(56, 8, '@')
L.coins_arc(58, 10, 10, rise=2)                # gap 59..66 (dash makes it easy)
L.ground(67, 80, 8)
L.rect(67, 12, 80, 17)                         # low tunnel ceiling
L.put(70, 10, '3'); L.put(75, 10, '3')         # Grimstone Gourd crushers
L.row(69, 8, "o.o.o.o.o.o")
L.vline(79, 8, 10, 'c'); L.rect(79, 11, 79, 11) # crystal vein at the tunnel mouth
# --- 4: mine-cart gears over the lava sump -------------------------------------------------------
L.ground(81, 82, 5)
L.ground(83, 86, 3)
L.put(84, 3, '!')                              # sign 2: carts
L.ground(87, 104, 1)
L.hline(87, 104, 1, 'L')
L.put(90, 2, 'm'); L.put(101, 2, 'm')          # mine carts (gear platforms)
L.row(88, 4, "o.o.o.o.o.o.o.o.o")
L.rect(83, 13, 108, 17)                        # sump roof
L.rect(87, 6, 104, 12)                         # low rock overhang: no leaping, ride the carts
L.ground(105, 110, 3)
L.put(108, 3, '@')
# --- 5: three-lane crystal drift: east along lane 1, lift, west along lane 2, lift, east along lane 3 ----
L.ground(111, 140, 3)
L.rect(110, 6, 110, 17)                        # drift west wall (lane 1 entrance runs under it)
L.rect(113, 7, 133, 8)                         # lane 2 floor (surface 9)
L.rect(115, 13, 140, 14)                       # lane 3 floor (surface 15)
L.rect(116, 17, 140, 17)                       # lane 3 roof (no hopping over the gate)
L.rect(138, 3, 140, 12)                        # lane 1 dead-ends at the lift
# lane 1 (floor 3), eastbound
L.vline(117, 3, 5, 'c'); L.rect(117, 6, 117, 6)
L.row(119, 3, "ooo")
L.put(122, 3, '4')                             # Umbra Truffle
L.vline(126, 3, 5, 'c'); L.rect(126, 6, 126, 6)
L.put(130, 3, '2')                             # Cinder Mole
L.put(135, 2, 'n')                             # lift 1: lane 1 -> lane 2
# lane 2 (surface 9), westbound
L.row(124, 9, "o.o.o.o")
L.vline(121, 9, 11, 'c'); L.rect(121, 12, 121, 12)
L.put(118, 12, '1')                            # Fruit-Bat in the drift
L.put(116, 9, 'g')
L.put(113, 9, 'n')                             # lift 2: lane 2 -> lane 3
# lane 3 (surface 15), eastbound to the crystal gate
L.row(118, 15, "o.o.o.o.o")
L.put(127, 15, '5')
L.vline(133, 15, 16, 'Y')                      # crystal gate out of the drift
L.put(136, 15, 'g')
# --- 6: the Geode Rift (surface 9): three dash gaps ------------------------------------------------
L.ground(141, 149, 9)
L.put(142, 9, 'n')                             # return lift up to lane 3 (for the way back west)
L.put(147, 9, '@')
L.coins_arc(149, 12, 10, rise=2)               # gap 150..157
L.ground(158, 160, 9)
L.put(159, 9, '*')
L.coins_arc(160, 12, 10, rise=2)               # gap 161..168
L.ground(169, 171, 8)
L.hline(169, 171, 8, 'x')                      # crumbling pillar: don't linger
L.coins_arc(171, 12, 10, rise=2)               # gap 172..179
L.put(154, 14, '1'); L.put(165, 15, '1'); L.put(176, 14, '1')
L.ground(180, 186, 9)
L.put(183, 9, '5')
L.ground(187, 188, 6)                          # steps down into the geode
# --- 7: the geode heart -----------------------------------------------------------------------------
L.ground(189, 226, 3)
L.rect(189, 14, 226, 17)                       # geode roof
L.row(190, 7, "BBUBB")
L.vline(196, 3, 5, 'c'); L.rect(196, 6, 196, 13)
L.put(194, 10, '3')                            # crusher over the vault approach
# foreman's vault: a double Root Key door in a squat block; the path climbs over it
L.ground(198, 199, 5)                          # step up (the door nook sits just past it)
L.rect(201, 3, 208, 6)
L.clear(203, 3, 207, 4)
L.vline(201, 3, 4, 'K'); L.vline(202, 3, 4, 'K')
L.put(206, 3, 'M'); L.put(204, 3, 'o'); L.put(207, 3, 'g')
L.row(202, 7, "ooooo")
L.put(210, 3, '4')
L.clear(213, 0, 218, 2)                        # final gap 213..218, the landing lip is a crystal pane
L.coins_arc(212, 6, 8, rise=2)
L.vline(219, 3, 5, 'c'); L.rect(219, 6, 219, 13)
L.put(223, 3, '2')
# --- 8: daylight shaft: two lifts up through the maple roots ------------------------------------------
L.ground(227, 234, 3)
L.put(233, 2, 'n')                             # lift A 3 -> 9
L.ground(235, 244, 9)
L.row(236, 9, "o.o.o")
L.put(240, 9, '1')
L.put(243, 9, 'n')                             # lift B 10 -> 16
L.vline(241, 12, 15, 'o')
L.ground(246, 259, 15)
L.put(249, 15, '!')                            # sign 3: onward
L.put(256, 15, 'Q')

L.save("w14", "Amethyst Crystal Mines", enemies="1=16 2=24 3=19 4=23 5=18", par=150, signs=[  # ordered as the parser numbers them: bottom row first, then left to right
    "The rifts ahead are wider than any jump. Leap, then Dash at the top of your arc.",
    "Amethyst veins choke these old tunnels. Comet Dash straight into a vein to shatter it!",
    "Mine carts ride the rails over the lava sump. Wait for one to roll close, then hop aboard.",
    "Daylight! Up through the maple roots lies the Golden Maple Canopy.",
])
print("ok")
