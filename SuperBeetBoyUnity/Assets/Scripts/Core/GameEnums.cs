using System;

namespace SuperBeetBoy
{
    // Gameplay enums (PowerType, GateType, WorldTileIndex, ...) live in the engine-free Sim assembly (Sim/SimTypes.cs).

    public enum GameState
    {
        Title,
        Playing,
        Dialogue,
        WorldMap,
        Paused,
        Victory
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
