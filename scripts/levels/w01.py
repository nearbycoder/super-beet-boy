import sys, os
sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
from levelkit import Level

# World 1 - Sunlit Garden Plains: the tutorial. Run, hop, stomp, shell-kick, spring, first checkpoint.
# A Starlight Medallion sits in a sealed alcove behind a Briar gate (come back with the whip from W3).
L = Level(232, 18)
L.ground(0, 39, 2)
L.put(3, 2, 'P')
L.put(6, 2, '!')
L.coins_arc(9, 4, 4, rise=1)
L.row(14, 6, "B?B?B")
L.put(22, 2, '1')
L.ground(26, 28, 4)                       # first little step
L.coins_arc(26, 5, 3, rise=0)
L.put(33, 2, '1'); L.put(37, 2, '1')
# pit 40..43 with a coin arc
L.coins_arc(39, 4, 6, rise=2)
L.ground(44, 67, 2)
L.row(47, 5, "=====")
L.row(47, 6, " ooo ")
L.row(53, 8, "====")
# sealed medallion alcove (needs Briar Whip)
L.rect(55, 11, 63, 11)                    # ledge floor
L.rect(57, 14, 63, 14)                    # roof
L.rect(63, 12, 63, 13)                    # back wall
L.vline(58, 12, 13, 'V')
L.put(61, 12, 'M')
L.put(60, 12, 'o'); L.put(62, 12, 'o')
L.put(50, 2, '!')
# shell-kick bowling lane
L.put(63, 2, '2')
L.ground(68, 68, 3)
L.ground(69, 79, 2)
L.put(72, 2, '1'); L.put(74, 2, '1'); L.put(76, 2, '1')
L.put(66, 2, '!')
L.ground(80, 80, 3)
# staircase to the plateau
L.ground(81, 81, 4); L.ground(82, 82, 5); L.ground(83, 95, 6)
L.row(86, 10, "BBHBB")
L.put(89, 6, '3')
L.put(93, 6, '@')
# spring garden
L.ground(96, 104, 2)
L.put(100, 2, 'S')
L.vline(99, 9, 13, 'o'); L.vline(101, 9, 13, 'o')
L.put(100, 15, 'U')
# wide pit with a stepping stone
L.ground(111, 118, 2)
L.put(114, 2, '3')
L.row(121, 4, "==")
L.coins_arc(119, 5, 6, rise=2)
L.ground(125, 140, 3)
L.put(129, 3, '1'); L.put(134, 3, '2')
L.row(130, 7, "?o?o?")
L.ground(141, 150, 2)
L.put(144, 2, '!')
# windmill meadow: first moving platform over a wide pit, coins mark the ride
L.ground(151, 164, 0)                     # tutorial: the first mover gap has a shallow floor, a miss is a short walk
L.row(153, 5, "m")
L.coins_arc(152, 6, 10, rise=2)
L.ground(165, 172, 2)
L.put(168, 2, '@')
# crumble bridge lesson: it falls a moment after you land, so keep moving
L.ground(174, 179, 0)                     # shallow trench: a fallen bridge just means a short hop out
L.row(174, 2, "xxxxxx")
L.row(174, 5, " ooo  ")
L.ground(180, 186, 2)
L.put(183, 2, '3')
# rolling hills with a reward row and a hidden gem shelf
L.ground(187, 190, 3); L.ground(191, 194, 4); L.ground(195, 198, 3)
L.row(189, 8, "?B?B?")
L.put(193, 4, '1')
L.ground(199, 202, 0)
L.ground(203, 210, 2)
L.put(206, 2, '2'); L.put(209, 2, '1')
L.row(204, 9, "==")
L.put(205, 10, 'g')
L.ground(211, 214, 4)
L.coins_arc(211, 6, 4, rise=1)
L.ground(215, 231, 2)
L.put(218, 2, '!')
L.put(226, 2, '*')
L.put(228, 2, 'Q')
L.save("w01", "Sunlit Garden Plains", enemies="1=0 2=1 3=2", par=95, signs=[
    "Welcome, Super Beet Boy! You sprint by default: hold Walk (Shift / Y) for careful steps, and hold Jump to leap higher.",
    "That glowing Medallion is sealed behind thorny vines. A Briar Whip could lash them open...",
    "Stomp the Shellback Radish, then bump its shell to send it bowling through the turnips!",
    "Ride the drifting leaf-raft over the gap, then dash across the crumbling bridge before it falls!",
    "Onward east: the Root Burrow Caverns. Every 4 Starlight Medallions grows you a new heart!",
])
print("ok")
