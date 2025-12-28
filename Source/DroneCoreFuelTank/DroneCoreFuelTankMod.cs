using HarmonyLib;
using RimWorld;
using Verse;

namespace DroneCoreFuelTank
{
    public class DroneCoreFuelTankMod : Mod
    {
        private static DroneCoreFuelTankMod _instance;
        public static DroneCoreFuelTankMod Instance
        {
            get { return _instance; }
        }

        public DroneCoreFuelTankMod(ModContentPack content) : base(content)
        {
            var harmony = new Harmony("DroneCoreFuelTank.Mod");
            harmony.PatchAll();

            _instance = this;
        }
    }
}

