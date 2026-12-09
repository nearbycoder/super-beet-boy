import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
from levelkit import Level

# World 12 - Haunted Pumpkin Manor (dark world). Shy Peekaboo Onions creep up whenever you turn your back.
# Pumpkin-patch porch -> creaking gallery (rotten crumble floorboards over spikes, under a low ceiling)
# -> two-tier grand hall where ghosts drift behind you -> library stacks climbing to the attic
# -> crypt (thorn hedge + cracked tomb wall) -> hook-swing over the spiked moat -> Phantom Shallot's ballroom.
# The Medallion hangs in the attic behind a crystal (Comet Dash, W13) gate: come back later.
L = Level(208, 18)

# --- Pumpkin-patch porch ---------------------------------------------------------------
L.ground(0, 24, 2)
L.put(3, 2, 'P')
L.put(6, 2, '!')                              # sign 0: shy ghosts
L.put(11, 2, '2')                             # Ooze Pumpkin in the patch
L.row(13, 6, "?B?B")
L.coins_arc(9, 3, 5, rise=2)
L.put(16, 2, '2')
L.put(20, 7, '1')                             # first Peekaboo Onion hovering at the door
L.ground(21, 24, 4)                           # porch steps
L.ground(23, 26, 5)
L.put(25, 5, 'o')
# manor front wall + low ceiling over the gallery
L.rect(25, 12, 66, 13)
L.rect(25, 9, 26, 11)                         # lintel over the front door
# --- Creaking gallery: rotten floorboards over spikes -------------------------------------
L.ground(27, 46, 1)
L.hline(27, 46, 1, '^')
L.hline(28, 33, 4, 'x')                       # rotten boards
L.coins_arc(28, 5, 6, rise=1)
L.row(35, 5, "===")
L.put(36, 6, 'g')
L.hline(39, 44, 4, 'x')
L.coins_arc(39, 5, 6, rise=1)
L.row(33, 9, "?H?")                           # chandelier blocks under the ceiling
L.put(44, 9, '1')                             # ghost drifting over the boards
# --- Two-tier grand hall ------------------------------------------------------------------
L.ground(45, 66, 3)
L.row(48, 7, "========")                      # balcony
L.coins_arc(49, 8, 6, rise=0)
L.put(52, 3, '2')
L.put(58, 3, '3')                             # Dry-Root Skeleton
L.row(57, 7, "=======")
L.put(62, 9, '1')
L.put(60, 3, '@')
L.put(64, 3, '!')                             # sign 1: attic + crypt
# --- Library stacks ------------------------------------------------------------------------
L.ground(67, 94, 3)
L.rect(70, 3, 70, 5)                          # bookcase pillars
L.rect(79, 3, 79, 6)
L.row(67, 6, "===")
L.row(71, 8, "=====")
L.row(75, 11, "====")
L.coins_arc(71, 9, 5, rise=0)
L.put(74, 3, '3')
L.row(81, 7, "BB?BB")
L.put(84, 3, '2')
L.row(86, 10, "=====")
L.put(88, 11, 'g')
L.put(90, 3, '3')
L.put(83, 12, '1')
# --- Attic medallion: up from the top shelves, behind a crystal gate (Comet Dash) ------------
L.rect(79, 14, 97, 14)                        # attic floor beam
L.clear(75, 14, 80, 14)                       # opening reached from the top shelf
L.rect(98, 14, 98, 17)                        # attic east wall
L.vline(88, 15, 17, 'Y')                      # crystal gate seals the inner attic
L.put(92, 15, 'M')
L.put(90, 15, 'o'); L.put(94, 15, 'o'); L.put(96, 15, 'g')
L.coins_arc(81, 15, 5, rise=0)
# --- Crypt: thorn hedge and a cracked tomb wall ------------------------------------------------
L.ground(95, 97, 3)
L.ground(98, 118, 1)
L.rect(95, 11, 120, 13)                       # crypt vault ceiling
L.row(100, 4, "ooo")
L.put(103, 1, '4')                            # Wisp Lantern orbiting the crypt
L.vline(106, 1, 3, 't')                       # thorn hedge (Briar Whip)
L.put(109, 1, '3')
L.coins_arc(107, 2, 5, rise=2)
L.row(110, 6, "?U?")
L.vline(114, 1, 3, 'r')                       # cracked tomb wall (Acorn Drill)
L.rect(114, 4, 114, 10)
L.put(116, 1, '4')
L.ground(119, 121, 3)
L.ground(120, 122, 5)
# --- Spiked moat with vine hooks ----------------------------------------------------------------
L.ground(123, 141, 1)
L.hline(123, 141, 1, '^')
L.put(126, 10, 'O')
L.put(132, 10, 'O')
L.put(138, 10, 'O')
L.row(128, 6, "==")                           # resting perches between hooks
L.row(134, 6, "==")
L.coins_arc(124, 7, 17, rise=2)
L.put(129, 11, '1')
L.put(135, 11, '1')
L.ground(142, 147, 5)
L.put(143, 5, '*')
L.put(145, 5, '!')                            # sign 2: boss warning
L.ground(148, 153, 2)
L.put(148, 2, '@')
L.rect(150, 5, 153, 15)                       # low ballroom doorway: you walk in on the floor
# --- Phantom Shallot's ballroom -------------------------------------------------------------------
A, g = 154, 2
L.ground(A, A + 35, g)
L.put(A, g + 13, '['); L.put(A + 35, g + 13, ']')
L.rect(A - 2, g + 14, A + 37, g + 15)
L.row(A + 10, g + 4, "====="); L.row(A + 20, g + 4, "=====")
L.put(A + 25, g, 'Z')
# --- Moonlit exit ---------------------------------------------------------------------------------
L.ground(A + 36, 207, 2)
L.coins_arc(A + 38, 3, 6, rise=2)
L.put(198, 2, '!')                            # sign 3: onward
L.put(204, 2, 'Q')

L.save("w12", "Haunted Pumpkin Manor", enemies="1=7 2=17 3=18 4=27", par=150, signs=[  # ordered as the parser numbers them: bottom row first, then left to right
    "Peekaboo Onions are shy: they only creep closer while your back is turned. Keep facing them!",
    "Moonlight at last! East lies the Clockwork Conservatory, where the Comet Dash awaits.",
    "A crystal seal locks the attic above the library. Below, thorns and a cracked tomb bar the crypt.",
    "The Phantom Shallot haunts the ballroom ahead. Use the perches to stay above its swoops!",
])
print("ok")
