import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
from levelkit import Level

# World 3 - Bramble Thicket Woods: claim the Briar Whip.
# First half: woodland platforming over bramble carpets (no whip yet) up to the Briar Shrine.
# The shrine is a lock-and-key showcase: the only way on is a Briar gate right next to the relic.
# Second half develops the whip: thorn hedges to lash apart, a vine hook to zip up a cliff,
# a hook chain across the Thicket Chasm, and a climax over a bramble pit to the final gate.
# Medallion: at the bottom of the Mirror Pond under the first bridge (needs Dewdrop Aqua, W7).
W = 260
L = Level(W, 18)
G = 4  # base ground surface

# ---- A: woodland edge + the Mirror Pond ----------------------------------------------
L.ground(0, 21, G)
L.put(3, G, 'P')
L.put(6, G, '!')
L.coins_arc(9, G + 2, 4, rise=1)
L.row(13, G + 4, "?B?")
L.put(18, G, '1')                               # snap-pea hopper
# Mirror Pond: deep water under a plank bridge (medallion at the bottom)
L.rect(22, 0, 32, 2, 'w')
L.hline(22, 32, 3, '-')
L.put(27, 0, 'M')
L.put(24, 0, 'g')
L.coins_arc(23, G + 1, 9, rise=1)
L.ground(33, 38, G)
L.put(36, G, '2')                               # flytrap guarding the far bank
# little pit
L.coins_arc(38, G + 2, 7, rise=2)
L.ground(44, 60, G)
L.row(48, G + 4, "====")
L.row(48, G + 5, "oooo")
L.put(53, G, '5')
L.put(55, G, '1')
L.put(59, G, '@')
L.rect(58, G + 2, 60, G + 3)                    # leafy overhang: walk under the flag

# ---- B: canopy climb over the bramble carpet (pre-whip: stay on the branches) ------
L.ground(61, 92, G)
L.hline(63, 90, G, 't')                         # bramble carpet (hurts)
L.put(70, G + 2, 'm')                           # drifting log raft (top at s7)
L.row(66, G + 4, "o.o.o.o.o")
L.put(70, G + 6, 'g')
L.row(75, G + 3, "===")                         # stepping branch (act 1: a forgiving hop off the raft)
L.row(79, G + 4, "======")                      # s9
L.row(87, G + 2, "====")                        # s7
L.row(80, G + 5, "ooooo")
L.put(82, G + 8, 'H')

# ---- C: the Briar Shrine ------------------------------------------------------------
L.ground(93, 113, G)
L.put(94, G, '@')
L.put(100, G, '3')
L.put(98, G, '!')
# the relic rests on the Elder Bough: zig-zag up the branches to claim it
L.ground(102, 104, G + 1)                       # mossy stump
L.row(105, G + 3, "====")                       # s8
L.row(97, G + 6, "=====")                       # s11 (back west)
L.row(103, G + 9, "======")                     # s14: the Elder Bough
L.put(107, G + 9, '$')
L.row(98, G + 7, "ooo"); L.row(104, G + 10, "oo")
L.put(102, G + 6, 'o')
L.put(109, G, '4')                              # artichoke prickler: whip it, don't stomp it
# the bramble gate: an old oak trunk with a Briar door at its foot
L.rect(113, G, 115, 17)
L.vline(113, G, G + 4, 'V')
L.rect(114, G, 115, G + 4, '.')
L.rect(113, 0, 115, G - 1)

# ---- D: thorn hedge tunnel -------------------------------------------------------------
L.ground(114, 150, G)
L.rect(116, G + 5, 149, 17)                     # hedge roof
L.hline(119, 124, G + 4, 't')                   # thorny drips
L.rect(124, G, 125, G + 3, 't')                 # hedge wall 1 (two deep)
L.put(128, G, '1')
L.row(130, G + 2, "o.o.o")
L.vline(136, G, G + 4, 't')                     # hedge wall 2
L.put(132, G, '2')
L.vline(146, G, G + 4, 't')                     # hedge wall 3
L.put(148, G, 'o')

# ---- E: hook up the cliff, then the Thicket Chasm -------------------------------------
L.ground(150, 157, G)
L.put(151, G, '!')
L.put(155, G + 5, 'O')                          # first hook: zip up the cliff (safe floor below)
L.vline(155, G + 1, G + 3, 'o')
C = 10                                          # cliff-top surface
L.ground(158, 178, C)
L.put(163, C, '@')
L.row(167, C + 1, "ooo")
L.row(170, C + 4, "?U?")
L.put(175, C, '3')
# chasm 179..195, hooks every 5 tiles
for hx in (182, 187, 192):
    L.put(hx, C + 2, 'O')
    L.put(hx, C + 4, 'o')
L.coins_arc(179, C + 3, 17, rise=1)
L.ground(196, 204, C)
L.put(200, C, '4')
L.ground(205, 208, C - 3)
L.ground(209, 212, G + 1)

# ---- F: climax - hooks over the bramble pit, then the last gate --------------------------
L.ground(213, 230, 1)
L.hline(213, 230, 1, 't')                       # bramble pit floor (hurts; whip it to clear)
for hx in (216, 221, 226):
    L.put(hx, G + 4, 'O')
L.coins_arc(213, G + 5, 18, rise=1)
L.put(221, G + 9, '3')
L.row(219, G + 8, "=====")
L.ground(231, 233, G + 1)
L.put(232, G + 1, '*')
# under-root passage: drop in, lash the buried gate, zip up the far shaft
L.ground(234, 250, 2)
L.rect(237, 6, 246, 17)                         # great root mass
L.row(238, 3, "oo"); L.row(243, 3, "ooo")
L.vline(241, 2, 5, 'V')
L.put(245, 2, '1')
L.put(249, 7, 'O')
L.vline(249, 3, 5, 'o')
L.ground(251, W - 1, 8)
L.put(253, 8, '!')
L.row(252, 12, "?o?")
L.put(W - 4, 8, 'Q')

L.save("w03", "Bramble Thicket Woods", enemies="1=2 2=3 3=4 4=6 5=0", par=90, signs=[
    "Bramble Thicket Woods. The brambles bite! Keep to the boughs until you hold the Briar Whip.",
    "The Briar Shrine! Take the Whip and press Action to lash - bramble gates and thorns give way.",
    "Glowing vine hooks: jump toward one and press Action to zip. Lash again in the air to chain them!",
    "The Fungal Grotto glows to the east. Something big stomps around down there...",
])
print("ok")
