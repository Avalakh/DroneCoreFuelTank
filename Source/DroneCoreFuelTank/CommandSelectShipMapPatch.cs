using HarmonyLib;
using RimWorld;
using SaveOurShip2;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace DroneCoreFuelTank
{
    [HarmonyPatch(typeof(Command_SelectShipMap), "ProcessInput")]
    public static class CommandSelectShipMapPatch
    {
        private static Dictionary<Command_SelectShipMap, float> originalFuelStored = new Dictionary<Command_SelectShipMap, float>();

        [HarmonyPrefix]
        public static void Prefix(Command_SelectShipMap __instance)
        {
            // Патчим только случай стабилизации
            if (__instance.mode != SelectShipMapMode.stabilize)
                return;

            var mapComp = __instance.sourceMap?.GetComponent<ShipMapComp>();
            if (mapComp == null)
                return;

            // Сохраняем оригинальное топливо
            List<CompEngineTrail> engines = mapComp.MaxSalvageWeightOnMap(out int maxMass, out float fuel);
            originalFuelStored[__instance] = fuel;
        }

        [HarmonyPostfix]
        public static void Postfix(Command_SelectShipMap __instance)
        {
            // Патчим только случай стабилизации
            if (__instance.mode != SelectShipMapMode.stabilize || !originalFuelStored.ContainsKey(__instance))
                return;

            var mapComp = __instance.sourceMap?.GetComponent<ShipMapComp>();
            if (mapComp == null)
            {
                originalFuelStored.Remove(__instance);
                return;
            }

            float originalFuel = originalFuelStored[__instance];
            
            // Вычисляем, сколько топлива было потреблено
            List<CompEngineTrail> engines = mapComp.MaxSalvageWeightOnMap(out int maxMass, out float currentFuel);
            float consumedFromEngines = originalFuel - currentFuel;
            
            if (consumedFromEngines <= 0f)
            {
                originalFuelStored.Remove(__instance);
                return;
            }

            float fuelNeeded = __instance.targetMap.listerBuildings.allBuildingsNonColonist.Count + 
                               __instance.targetMap.listerBuildings.allBuildingsColonist.Count;
            float remainingNeeded = fuelNeeded - consumedFromEngines;

            // Если не хватает топлива из двигателей, потребляем из droneCore
            if (remainingNeeded > 0f)
            {
                foreach (SpaceShipCache ship in mapComp.ShipsOnMap.Values)
                {
                    List<Building_ShipBridge> droneCores = ship.Bridges.Where(b => b.def.defName == "Ship_DroneCore").ToList();
                    float totalDroneCoreFuel = 0f;
                    foreach (Building_ShipBridge droneCore in droneCores)
                    {
                        CompRefuelable refuelComp = droneCore.TryGetComp<CompRefuelable>();
                        if (refuelComp != null && refuelComp.Fuel > 0f)
                        {
                            totalDroneCoreFuel += refuelComp.Fuel;
                        }
                    }

                    if (totalDroneCoreFuel > 0f)
                    {
                        foreach (Building_ShipBridge droneCore in droneCores)
                        {
                            if (remainingNeeded <= 0f)
                                break;

                            CompRefuelable refuelComp = droneCore.TryGetComp<CompRefuelable>();
                            if (refuelComp != null && refuelComp.Fuel > 0f)
                            {
                                float consume = Mathf.Min(remainingNeeded * refuelComp.Fuel / totalDroneCoreFuel, refuelComp.Fuel);
                                refuelComp.ConsumeFuel(consume);
                                remainingNeeded -= consume;
                            }
                        }
                    }
                }
            }

            originalFuelStored.Remove(__instance);
        }
    }
}

