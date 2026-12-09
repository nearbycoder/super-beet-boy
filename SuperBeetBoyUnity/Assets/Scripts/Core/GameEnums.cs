using System;

namespace SuperBeetBoy
{
    public enum PowerType
    {
        Base = 0,
        BriarWhip = 1,
        CometDash = 2,
        ChiliFlame = 3,
        DewdropAqua = 4,
        AcornDrill = 5,
        MapleCape = 6
    }

    public enum GateType
    {
        None = 0,
        BriarGate = 1,
        CrystalGate = 2,
        FrozenGate = 3,
        FloodedGate = 4,
        IronRootGate = 5,
        SkyChasmGate = 6,
        FinalCitadelGate = 7
    }

    public enum ItemIconIndex
    {
        BriarRelic = 0,
        CometRelic = 1,
        ChiliRelic = 2,
        AquaRelic = 3,
        DrillRelic = 4,
        CapeRelic = 5,
        RootKey = 6,
        StarlightMedallion = 7,
        BeetCoin = 8,
        HeartBerry = 9,
        SeedGem = 10,
        OneUpJar = 11,
        QuestionBlock = 12,
        MossyBrick = 13,
        WarpPipe = 14,
        SaveCrystal = 15
    }

    public enum WorldTileIndex
    {
        TopLeft = 0,
        TopCenter = 1,
        TopRight = 2,
        DeepFill = 3,
        FloatingIsland = 4,
        Slope45 = 5,
        Bridge = 6,
        SpringPad = 7,
        SemiSolid = 8,
        HazardSpikes = 9,
        SecretBlock = 10,
        LockedGate = 11,
        Prop0 = 12,
        Prop1 = 13,
        Prop2 = 14,
        Prop3 = 15,
        Prop4 = 16,
        Prop5 = 17
    }

    public enum EnemyBehaviorType
    {
        StomperCharger,
        ShellKoopa,
        HopperShooter,
        AmbushPlant,
        RangedToss,
        SkyDropper,
        SpikyRoller,
        ShyGhost,
        SwooperFlyer,
        InflateMine,
        DrySkeleton,
        ThwompSlam,
        TeleportWizard,
        BurrowMole,
        ArmoredSentinel,
        CosmicOrbiter
    }

    public enum BiomeMusicMood
    {
        GardenCheer,
        CavernGroove,
        AquaticWaltz,
        HauntedManor,
        VolcanoDrive,
        SkySoar,
        CitadelBoss,
        VictoryFanfare
    }

    public enum WeatherType
    {
        Petals,
        DustMotes,
        Fireflies,
        GlowingSpores,
        HoneySparkles,
        SandShimmer,
        Bubbles,
        Snowfall,
        RisingEmbers,
        HauntedMist,
        SteamPuffs,
        CrystalSparkles,
        AutumnLeaves,
        CloudWisps,
        StormSparks,
        SugarSprinkles,
        CosmicStars
    }

    public enum GameState
    {
        Title,
        Playing,
        Dialogue,
        WorldMap,
        Paused,
        Victory,
        GameOver
    }

    [Serializable]
    public struct DialogueLine
    {
        public string speaker;
        public string text;
        public PowerType portraitPower;
        public int portraitEnemyIndex; // -1 = hero/elder

        public DialogueLine(string speaker, string text, PowerType portraitPower = PowerType.Base, int portraitEnemyIndex = -1)
        {
            this.speaker = speaker;
            this.text = text;
            this.portraitPower = portraitPower;
            this.portraitEnemyIndex = portraitEnemyIndex;
        }
    }
}
