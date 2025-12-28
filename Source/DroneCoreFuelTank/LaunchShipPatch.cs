using HarmonyLib;
using RimWorld;
using SaveOurShip2;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace DroneCoreFuelTank
{
    [HarmonyPatch(typeof(ShipInteriorMod2), "LaunchShip")]
    public static class LaunchShipPatch
    {
        private static Dictionary<Building, float> originalFuelStored = new Dictionary<Building, float>();

        [HarmonyPrefix]
        public static void Prefix(Building core)
        {
            if (core == null || !(core is Building_ShipBridge))
                return;

            Building_ShipBridge bridge = (Building_ShipBridge)core;
            SpaceShipCache ship = bridge.Ship;
            if (ship == null)
                return;

            // Сохраняем оригинальное топливо из двигателей
            float fuelStored = 0f;
            foreach (CompEngineTrail engine in ship.Engines)
            {
                fuelStored += engine.refuelComp.Fuel;
                if (engine.PodFueled)
                {
                    fuelStored += engine.refuelComp.Fuel;
                }
            }
            originalFuelStored[core] = fuelStored;
        }

        [HarmonyPostfix]
        public static void Postfix(Building core)
        {
            if (core == null || !(core is Building_ShipBridge) || !originalFuelStored.ContainsKey(core))
                return;

            Building_ShipBridge bridge = (Building_ShipBridge)core;
            SpaceShipCache ship = bridge.Ship;
            if (ship == null)
            {
                originalFuelStored.Remove(core);
                return;
            }

            float originalFuel = originalFuelStored[core];
            
            // Вычисляем, сколько топлива было потреблено из двигателей
            float currentFuelStored = 0f;
            foreach (CompEngineTrail engine in ship.Engines)
            {
                currentFuelStored += engine.refuelComp.Fuel;
                if (engine.PodFueled)
                {
                    currentFuelStored += engine.refuelComp.Fuel;
                }
            }

            float consumedFromEngines = originalFuel - currentFuelStored;
            if (consumedFromEngines <= 0f)
            {
                originalFuelStored.Remove(core);
                return;
            }

            // Вычисляем необходимое топливо
            float fuelNeeded = ship.MassActual;
            bool sourceMapIsSpace = core.Map.IsSpace();
            
            // Применяем модификаторы (упрощенная версия, так как мы не знаем targetMap)
            if (sourceMapIsSpace)
            {
                fuelNeeded *= ShipInteriorMod2.pctFuelMap;
            }
            else
            {
                fuelNeeded *= ShipInteriorMod2.pctFuelSpace;
            }

            // Если потреблено меньше, чем нужно, потребляем из droneCore
            float remainingNeeded = fuelNeeded - consumedFromEngines;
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

            originalFuelStored.Remove(core);
        }
    }
}

