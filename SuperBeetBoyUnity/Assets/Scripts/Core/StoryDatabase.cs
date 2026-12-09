using System.Collections.Generic;

namespace SuperBeetBoy
{
    /// <summary>
    /// Complete 5-Act Storyline: "The Blight of the Starlight Citadel".
    /// Snappy, heartfelt Super Mario World x Metroidvania narrative beats,
    /// relic fanfares, world signposts, boss taunts, and ending celebration.
    /// </summary>
    public static class StoryDatabase
    {
        public static readonly DialogueLine[] OpeningIntro =
        {
            new DialogueLine("Elder Sprout", "Super Beet Boy! Wake up! The Great Harvest Crown atop Starlight Citadel has been shattered into 20 Starlight Medallions!"),
            new DialogueLine("Elder Sprout", "The jealous sorcerer Magi-Aubergine and his Iron Rutabaga Sentinel cast the Wither Hex — sealing all 20 biomes behind Elemental Gates!"),
            new DialogueLine("Super Beet Boy", "Not on my watch! I'll reclaim all 6 Elemental Relics, break every cursed gate, and restore the Harvest Kingdom!"),
            new DialogueLine("Elder Sprout", "Head east to Bramble Thicket Woods for your first Relic, and remember: press [M] anytime to check your World Map & fast-travel between shrines!")
        };

        public static readonly Dictionary<PowerType, DialogueLine[]> RelicDialogues = new Dictionary<PowerType, DialogueLine[]>
        {
            {
                PowerType.BriarWhip, new[]
                {
                    new DialogueLine("Relic Awakened!", "You claimed the BRIAR WHIP RELIC! Press [J/X] to lash thorny rose-vines, shred Bramble Gates, and swing across overhead Vine Hooks!", PowerType.BriarWhip),
                    new DialogueLine("Super Beet Boy", "Now I can swing across the Fungal Grotto chasms — and reopen that sealed shortcut back in Sunlit Garden Plains!", PowerType.BriarWhip)
                }
            },
            {
                PowerType.AcornDrill, new[]
                {
                    new DialogueLine("Relic Awakened!", "You claimed the IRON-ACORN DRILL RELIC! Press [J/X] to corkscrew-drill straight through Iron-Root Gates & armored foes, or hold Down to shield-tuck!", PowerType.AcornDrill),
                    new DialogueLine("Super Beet Boy", "Nothing buried underground can stop me now! Time to breach the Spice Dunes bunker and uncover hidden root caves!", PowerType.AcornDrill)
                }
            },
            {
                PowerType.DewdropAqua, new[]
                {
                    new DialogueLine("Relic Awakened!", "You claimed the DEWDROP AQUA RELIC! Dive freely underwater with 360° Hydro-Jet boosts ([J/X]) and shatter Flooded Abyssal Gates!", PowerType.DewdropAqua),
                    new DialogueLine("Super Beet Boy", "Bubble helmet locked and sealed! Next stop: the Abyssal Sunken Greenhouse beneath the lagoon!", PowerType.DewdropAqua)
                }
            },
            {
                PowerType.ChiliFlame, new[]
                {
                    new DialogueLine("Relic Awakened!", "You claimed the CHILI FLAME RELIC! Press [J/X] to hurl bouncing Super Fireballs that melt Frozen Ice Gates & light Haunted Manor braziers!", PowerType.ChiliFlame),
                    new DialogueLine("Super Beet Boy", "Spicy! Those Frozen Gates up on Frostmint Glacier Peaks won't stand a chance!", PowerType.ChiliFlame)
                }
            },
            {
                PowerType.CometDash, new[]
                {
                    new DialogueLine("Relic Awakened!", "You claimed the COMET JUICE DASH RELIC! Press [J/X] for an invincible crimson Air-Dash, or Down+[J/X] in midair for a Meteor Ground Slam that shatters Crystal Gates!", PowerType.CometDash),
                    new DialogueLine("Super Beet Boy", "Goggles down, juice charged! Let's smash right through the Amethyst Crystal Mines!", PowerType.CometDash)
                }
            },
            {
                PowerType.MapleCape, new[]
                {
                    new DialogueLine("Relic Awakened!", "You claimed the GOLDEN MAPLE CAPE! Hold [Jump] in midair to glide, ride Wind Updrafts past Sky Chasm Gates, and press [J/X] to Cape-Spin deflect!", PowerType.MapleCape),
                    new DialogueLine("Super Beet Boy", "Just like the legends of Dinosaur Land! Skyward to Cloudtop Orchard and the final ascent to Starlight Citadel!", PowerType.MapleCape)
                }
            }
        };

        public static readonly DialogueLine[] RootKeyDialogue =
        {
            new DialogueLine("Ancient Root Key Found!", "You recovered the ANCIENT ROOT SKELETON KEY from the Mayan Temple vault! The Grand Portal to World 20: Starlight Citadel can now be unsealed!"),
            new DialogueLine("Super Beet Boy", "Magi-Aubergine, your Wither Hex ends tonight. Onward to Starlight Citadel!")
        };

        public static readonly DialogueLine[] BossIntroDialogue =
        {
            new DialogueLine("Magi-Aubergine", "Heh-heh-heh! A tiny garden beetroot dares climb my Starlight Citadel?!", PowerType.Base, 20),
            new DialogueLine("Rutabaga Sentinel", "HALT, SPROUT! None pass the Astral Throne while my halberd stands!", PowerType.Base, 28),
            new DialogueLine("Super Beet Boy", "Give back the Great Harvest Crown and lift the Wither Hex — or get juiced!"),
            new DialogueLine("Magi-Aubergine", "Crush him, Sentinel! Let the three trials of the Citadel begin!", PowerType.Base, 20)
        };

        public static readonly DialogueLine[] BossPhase2Dialogue =
        {
            new DialogueLine("Magi-Aubergine", "Useless tin vegetable! Step aside — witness TRUE geometric sorcery!", PowerType.Base, 20)
        };

        public static readonly DialogueLine[] BossPhase3Dialogue =
        {
            new DialogueLine("Cosmic Starfruit", "ASTRAL OVERDRIVE ENGAGED! The shattered Crown's starlight answers only to the Citadel!", PowerType.Base, 29)
        };

        public static readonly DialogueLine[] VictoryDialogue =
        {
            new DialogueLine("Elder Sprout", "Huzzah!! The Wither Hex is broken! Sunlight and harmony are flooding back across all 20 biomes of the Harvest Kingdom!"),
            new DialogueLine("Super Beet Boy", "Every relic earned, every gate opened, and the Great Harvest Crown shines brighter than ever!"),
            new DialogueLine("Elder Sprout", "You can keep exploring all 20 worlds to hunt down any remaining Starlight Medallions (20 total) or celebrate your victory!")
        };

        public static readonly string[] WorldSignposts =
        {
            "W1 Sunlit Garden Plains: Jump on grumpy turnips to bounce higher! Switch unlocked powers anytime with [1-6] or [Q/E].",
            "W2 Root Burrow Caverns: Watch out for spiky Artichokes and burrowing Cinder Moles! Iron-Root gates require the Acorn Drill.",
            "W3 Bramble Thicket Woods: Climb the mossy canopy to awaken the BRIAR WHIP RELIC and swing from glowing Vine Hooks!",
            "W4 Bioluminescent Fungal Grotto: Bounce sky-high on giant luminous mushroom springs — watch for Toadstool Thumpers!",
            "W5 Amber Honeycomb Hive: Dodge swooping Nectar Hornets to reach the Royal Wax Chamber holding the IRON-ACORN DRILL!",
            "W6 Sunkissed Spice Dunes: Drill past ancient sandstone barriers and beware Prickle Bandito's sombrero boomerang!",
            "W7 Coral Tidepool Lagoon: Leap across pearl-clam springs to claim the DEWDROP AQUA RELIC for underwater exploration!",
            "W8 Abyssal Sunken Greenhouse: Swim freely with Dewdrop Aqua! Watch out when Puffer Melons puff into spiky mines!",
            "W9 Frostmint Glacier Peaks: Slippery glacier ramps ahead! Return with the CHILI FLAME RELIC to melt the Frozen Ice Gate!",
            "W10 Chili Caldera Volcano: Ride iron-grate bridges above glowing magma to claim the blazing CHILI FLAME RELIC!",
            "W11 Bogberry Ooze Marsh: Hop over bubbling acid pools and watch Ooze Pumpkins split when stomped!",
            "W12 Haunted Pumpkin Manor: Boo-nions freeze & blush when you face them — never turn your back! Beware Umbra Truffles!",
            "W13 Clockwork Conservatory: Time your jumps across brass pendulums to unlock the COMET JUICE DASH RELIC!",
            "W14 Amethyst Crystal Mines: Smash glowing crystal barriers with Comet Dash or Ground Slam (Down + Action in midair)!",
            "W15 Golden Maple Canopy: Outrun Chargin' Cobs to claim the legendary GOLDEN MAPLE CAPE atop the autumn treetops!",
            "W16 Cloudtop Sky Orchard: Hold Jump with the Golden Maple Cape to soar across rainbow sky-bridges and Wind Updrafts!",
            "W17 Thunder-Citron Spire: Climb the crackling Tesla coils — deflect Volt Citron bolts with Cape Spin or Dash through!",
            "W18 Sugarberry Orchard Valley: Bounce off Jellyberry Blobs like gummy trampolines to snag this valley's hidden Medallion!",
            "W19 Ancient Root Temple Ruins: Time your dashes past slamming Grimstone Gourds and claim the ANCIENT ROOT KEY!",
            "W20 Starlight Citadel: The Astral Throne awaits! Defeat Rutabaga Sentinel, Magi-Aubergine & Cosmic Starfruit to save the kingdom!"
        };

        public static readonly Dictionary<int, DialogueLine[]> ActEntryDialogues = new Dictionary<int, DialogueLine[]>
        {
            {
                2, new[]
                {
                    new DialogueLine("Elder Sprout", "Act II begins! Beyond the Amber Hive lie the Spice Dunes, Coral Lagoon, and the Sunken Greenhouse."),
                    new DialogueLine("Super Beet Boy", "Two more Elemental Relics are hidden down these trails — time to dig and dive!")
                }
            },
            {
                3, new[]
                {
                    new DialogueLine("Elder Sprout", "Act III — Fire, Frost & Phantom Halls! Frostmint Peaks are frozen solid, and ghosts prowl Pumpkin Manor."),
                    new DialogueLine("Super Beet Boy", "If I claim the Chili Flame Relic from the Volcano, I'll thaw the glacier and light the dark halls!")
                }
            },
            {
                4, new[]
                {
                    new DialogueLine("Elder Sprout", "Act IV — Gears, Gems & Golden Skies! Only the Comet Dash and Golden Maple Cape remain unclaimed."),
                    new DialogueLine("Super Beet Boy", "Once I earn that Maple Cape, I'll soar straight above the clouds!")
                }
            },
            {
                5, new[]
                {
                    new DialogueLine("Elder Sprout", "Act V — The Final Ascent! Claim the Ancient Root Key in the Mayan Temple Ruins to unseal Starlight Citadel!"),
                    new DialogueLine("Super Beet Boy", "Hold on, Harvest Kingdom — Super Beet Boy is coming to finish this!")
                }
            }
        };

        public static string GetActTitle(int act)
        {
            return act switch
            {
                1 => "Act I — Awakening of the Sprout",
                2 => "Act II — Trails of Nectar, Sand & Tide",
                3 => "Act III — Fire, Frost & Phantom Halls",
                4 => "Act IV — Gears, Gems & Golden Skies",
                _ => "Act V — Ascent to Starlight Citadel"
            };
        }
    }
}
