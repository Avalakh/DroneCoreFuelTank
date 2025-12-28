using HarmonyLib;
using RimWorld;
using SaveOurShip2;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace DroneCoreFuelTank
{
    public static class FuelConsumptionHelper
    {
        public static void ConsumeFuelFromDroneCore(SpaceShipCache ship, float fuelNeeded, float fuelStored, List<CompEngineTrail> engines, bool atmospheric = false)
        {
            if (ship == null || fuelNeeded <= 0f)
                return;

            // Потребляем топливо сначала из двигателей
            float remainingNeeded = fuelNeeded;
            foreach (CompEngineTrail engine in engines)
            {
                if (remainingNeeded <= 0f)
                    break;

                float consume = fuelNeeded * engine.refuelComp.Fuel / fuelStored;
                if (engine.PodFueled)
                    consume *= 0.5f;
                
                float actualConsume = Mathf.Min(consume, engine.refuelComp.Fuel);
                engine.refuelComp.ConsumeFuel(actualConsume);
                remainingNeeded -= actualConsume;
            }

            // Если не хватает топлива из двигателей, потребляем из droneCore
            if (remainingNeeded > 0f)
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
    }

    // Патч для MinifiedThingShipMove не требуется, так как потребление топлива происходит в LaunchShip
}

