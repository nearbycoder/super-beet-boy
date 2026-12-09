using System.Collections.Generic;

namespace SuperBeetBoy
{
    /// <summary>
    /// "The Wither Court" — the original five-act story of Super Beet Boy.
    /// The Harvest Crown's starlight was split into 19 Starlight Medallions when the Wither Court
    /// (a knight, a sorcerer and a fallen star) stole the Crown to drain the kingdom's colour.
    /// </summary>
    public static class StoryDatabase
    {
        public static readonly DialogueLine[] OpeningIntro =
        {
            new DialogueLine("Elder Sprout", "Beet! Wake up! Last night the Wither Court crept down from the Starlight Citadel and stole the Harvest Crown."),
            new DialogueLine("Elder Sprout", "Without its starlight the gardens are greying. The Crown's glow scattered into Starlight Medallions across all twenty lands."),
            new DialogueLine("Super Beet Boy", "Then I'll gather every one of them and march right up to that Citadel!"),
            new DialogueLine("Elder Sprout", "Six old Relics sleep along the eastern road. Each one opens a new kind of sealed door. Run east, little root. Run fast!")
        };

        public static readonly Dictionary<PowerType, DialogueLine[]> RelicDialogues = new Dictionary<PowerType, DialogueLine[]>
        {
            {
                PowerType.BriarWhip, new[]
                {
                    new DialogueLine("Relic: Briar Whip", "Press ACTION to lash. The whip tears through thorn walls and green Briar gates, breaks bricks, and latches onto glowing vine hooks to zip you across chasms.", PowerType.BriarWhip),
                    new DialogueLine("Super Beet Boy", "That sealed alcove back in the Garden Plains... I can open it now!", PowerType.BriarWhip)
                }
            },
            {
                PowerType.AcornDrill, new[]
                {
                    new DialogueLine("Relic: Acorn Drill", "Press ACTION to corkscrew forward, or hold DOWN in the air to drill straight down. Cracked rock and Iron-Root gates crumble before it.", PowerType.AcornDrill),
                    new DialogueLine("Super Beet Boy", "Nothing buried stays buried now.", PowerType.AcornDrill)
                }
            },
            {
                PowerType.DewdropAqua, new[]
                {
                    new DialogueLine("Relic: Dewdrop Aqua", "A bubble helmet! You can now dive into deep water, swim fast in any direction, and press ACTION to fire bubble shots.", PowerType.DewdropAqua),
                    new DialogueLine("Super Beet Boy", "The lagoon goes way deeper than it looks...", PowerType.DewdropAqua)
                }
            },
            {
                PowerType.ChiliFlame, new[]
                {
                    new DialogueLine("Relic: Chili Flame", "Press ACTION to throw bouncing fireballs. They melt ice blocks and frozen gates, and most foes hate the heat.", PowerType.ChiliFlame),
                    new DialogueLine("Super Beet Boy", "Spicy! Those frozen doors on the glacier won't hold me now.", PowerType.ChiliFlame)
                }
            },
            {
                PowerType.CometDash, new[]
                {
                    new DialogueLine("Relic: Comet Dash", "Press ACTION for an invincible burst of speed, even in mid-air. Dash straight through crystal walls and Crystal gates.", PowerType.CometDash),
                    new DialogueLine("Super Beet Boy", "Gaps that were too wide just got a lot shorter.", PowerType.CometDash)
                }
            },
            {
                PowerType.MapleCape, new[]
                {
                    new DialogueLine("Relic: Maple Cape", "Hold JUMP while falling to glide, and hold JUMP inside rising wind to soar. Press ACTION to spin and swat foes away.", PowerType.MapleCape),
                    new DialogueLine("Super Beet Boy", "The cloudtops are calling!", PowerType.MapleCape)
                }
            }
        };

        public static readonly DialogueLine[] RootKeyDialogue =
        {
            new DialogueLine("Root Key", "The Ancient Root Key hums with old garden magic. It opens the golden seals that guard the Starlight Citadel."),
            new DialogueLine("Super Beet Boy", "Wither Court... I'm coming for the Crown.")
        };

        /// <summary>Boss intro lines, indexed by boss id (1..5).</summary>
        public static readonly DialogueLine[][] BossIntros =
        {
            null,
            new[]
            {
                new DialogueLine("Thicket Titan", "ROOOT... TRESPASSER... THE GROTTO SLEEPS. YOU WILL TOO.", PowerType.Base, 0),
                new DialogueLine("Super Beet Boy", "Big, slow and grumpy. Stomp it when it stumbles!")
            },
            new[]
            {
                new DialogueLine("Tidecrusher Snapper", "Click-clack! This greenhouse is MY tide pool now!", PowerType.Base, 13),
                new DialogueLine("Super Beet Boy", "Watch the claws, hit the shell when it's flipped!")
            },
            new[]
            {
                new DialogueLine("Phantom Shallot", "Hee hee... you can't hit what you can't see, little root.", PowerType.Base, 7),
                new DialogueLine("Super Beet Boy", "Then I'll wait until you show yourself!")
            },
            new[]
            {
                new DialogueLine("Stormwing Albatross", "SKRAAAW! The sky belongs to the Wither Court!", PowerType.Base, 25),
                new DialogueLine("Super Beet Boy", "Keep clear of the feathers. When it skims the ground, jump on it!")
            },
            new[]
            {
                new DialogueLine("Rutabaga Sentinel", "HALT. The Crown rests with the Court. None pass my shield.", PowerType.Base, 28),
                new DialogueLine("Magi-Aubergine", "A vegetable with ambitions! How adorable. Sentinel, prune him.", PowerType.Base, 20),
                new DialogueLine("Super Beet Boy", "Shields have backs. And sorcerers have bad aim!")
            }
        };

        public static readonly DialogueLine[] FinalPhase2 =
        {
            new DialogueLine("Magi-Aubergine", "Useless tin turnip! Fine. I'll do it myself.", PowerType.Base, 20)
        };

        public static readonly DialogueLine[] FinalPhase3 =
        {
            new DialogueLine("Cosmic Starfruit", "I fell from the sky for this Crown. I will NOT give it back!", PowerType.Base, 29)
        };

        public static readonly DialogueLine[] VictoryDialogue =
        {
            new DialogueLine("Elder Sprout", "The Harvest Crown shines again! Colour is pouring back into every garden, cave and cloud."),
            new DialogueLine("Super Beet Boy", "And the Wither Court? They're welcome to come help with the harvest. Without the Crown, they're just vegetables like the rest of us."),
            new DialogueLine("Elder Sprout", "Keep exploring, hero. Any Starlight Medallions still out there will make the Crown shine brighter.")
        };

        public static readonly Dictionary<int, DialogueLine[]> ActEntryDialogues = new Dictionary<int, DialogueLine[]>
        {
            { 2, new[] { new DialogueLine("Elder Sprout", "Act II: Nectar, Sand and Tide. The Acorn Drill and the Dewdrop Aqua lie ahead. Listen for the Snapper beneath the lagoon...") } },
            { 3, new[] { new DialogueLine("Elder Sprout", "Act III: Fire, Frost and Phantoms. Melt the glacier's gates with the Chili Flame, then brave the manor where shy ghosts hide.") } },
            { 4, new[] { new DialogueLine("Elder Sprout", "Act IV: Gears, Gems and Golden Skies. The Comet Dash and the Maple Cape will carry you above the clouds.") } },
            { 5, new[] { new DialogueLine("Elder Sprout", "Act V: The Final Ascent. Find the Root Key in the old temple, then climb to the Citadel. The Court is waiting.") } },
        };

        public static string GetActTitle(int act)
        {
            switch (act)
            {
                case 1: return "Act I: The Greying Gardens";
                case 2: return "Act II: Nectar, Sand and Tide";
                case 3: return "Act III: Fire, Frost and Phantoms";
                case 4: return "Act IV: Gears, Gems and Golden Skies";
                default: return "Act V: The Final Ascent";
            }
        }
    }
}
