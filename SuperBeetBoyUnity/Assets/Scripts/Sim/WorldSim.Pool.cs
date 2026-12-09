using System;

namespace SuperBeetBoy
{
    public sealed partial class WorldSim
    {
        /// <summary>
        /// Like <see cref="Clone"/> but reuses <paramref name="dst"/>'s arrays when it is a retired copy of the same
        /// world, so the planner's search allocates (almost) nothing per node. Falls back to a fresh clone otherwise.
        /// Must stay in sync with the copy constructor.
        /// </summary>
        public WorldSim CloneInto(WorldSim dst)
        {
            if (dst == null || dst == this || dst.level != level || dst.hooks != hooks) return Clone();
            dst.tiles = tiles;
            dst._tilesShared = true;
            _tilesShared = true;
            dst.p = p;
            dst.enemies = CopyArr(enemies, dst.enemies); dst.enemyCount = enemyCount;
            dst.projs = CopyArr(projs, dst.projs);
            dst.pickups = pickups; dst.pickupCount = pickupCount;
            dst._pickupsShared = true;
            _pickupsShared = true;
            dst.movers = CopyArr(movers, dst.movers); dst.moverCount = moverCount;
            dst.gates = CopyArr(gates, dst.gates); dst.gateCount = gateCount;
            dst.springs = CopyArr(springs, dst.springs); dst.springCount = springCount;
            dst.crumbles = CopyArr(crumbles, dst.crumbles); dst.crumbleCount = crumbleCount;
            dst.boss = boss; dst.hasBoss = hasBoss; dst.arenaLocked = arenaLocked; dst.bossCleared = bossCleared;
            dst.frame = frame; dst.rng = rng; dst.tileVersion = tileVersion; dst.exitDir = exitDir; dst.playerDead = playerDead;
            dst.lastCheckpoint = lastCheckpoint; dst.signsInside = signsInside;
            dst.medallionTaken = medallionTaken; dst.relicTaken = relicTaken; dst.keyTaken = keyTaken; dst.victory = victory;
            dst.statDamage = statDamage; dst.statHazard = statHazard; dst.statKills = statKills; dst.statStomps = statStomps;
            dst.statCoins = statCoins; dst.statJumps = statJumps; dst.statPowerUses = statPowerUses; dst.statBossHits = statBossHits;
            dst.statBlocks = statBlocks;
            dst.events = null;
            dst.recordEvents = false;
            return dst;
        }

        private static T[] CopyArr<T>(T[] src, T[] dst)
        {
            if (dst == null || dst.Length != src.Length) return (T[])src.Clone();
            Array.Copy(src, dst, src.Length);
            return dst;
        }
    }
}
