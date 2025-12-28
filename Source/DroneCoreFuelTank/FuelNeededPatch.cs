using HarmonyLib;
using RimWorld;
using SaveOurShip2;
using System.Linq;
using Verse;

namespace DroneCoreFuelTank
{
    [HarmonyPatch(typeof(SpaceShipCache), "FuelNeeded")]
    public static class FuelNeededPatch
    {
        [HarmonyPostfix]
        public static void Postfix(ref float __result, SpaceShipCache __instance, bool atmospheric)
        {
            // Добавляем топливо из всех droneCore на корабле
            foreach (Building_ShipBridge bridge in __instance.Bridges.Where(b => b.def.defName == "Ship_DroneCore"))
            {
                CompRefuelable refuelComp = bridge.TryGetComp<CompRefuelable>();
                if (refuelComp != null && refuelComp.Fuel > 0f)
                {
                    __result += refuelComp.Fuel;
                }
            }
        }
    }
}

