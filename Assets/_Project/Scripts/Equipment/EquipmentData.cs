using System;
using System.Collections.Generic;
using UnityEngine;

namespace HVACSalesAR.Equipment
{
    /// <summary>
    /// Base class for all HVAC equipment
    /// </summary>
    [Serializable]
    public abstract class EquipmentData
    {
        public string id;
        public string model;
        public string brand;
        public float width;  // inches
        public float height; // inches
        public float depth;  // inches
        public float weight; // pounds
        public string notes;

        public Vector3 DimensionsInches => new Vector3(width, height, depth);
        public Vector3 DimensionsMeters => DimensionsInches * 0.0254f; // Convert to meters for Unity
        
        public abstract string GetDisplayName();
        public abstract string GetSpecSummary();
    }

    /// <summary>
    /// Residential furnace data
    /// </summary>
    [Serializable]
    public class FurnaceData : EquipmentData
    {
        public int btuInput;      // BTU/h input
        public int btuOutput;     // BTU/h output (after efficiency loss)
        public float afue;        // Annual Fuel Utilization Efficiency (0-100)
        public string fuelType;   // Gas, Electric, Oil, Propane
        public float tonnage;     // Cooling tonnage (for AC coil matching)
        public int cfm;           // Cubic feet per minute airflow
        public string blowerType; // PSC, ECM, Variable Speed
        public bool twoStage;
        public bool modulating;
        
        // Installation specs
        public string ventType;   // PVC, Metal, Direct Vent
        public float gasPressure; // inches water column
        public int electricalAmps;
        public int voltage;       // 115V or 230V
        
        // Coil compatibility
        public List<string> compatibleCoilWidths; // e.g., "17.5", "21", "24.5"
        public string coilPosition; // "Top", "Bottom", or "Both"

        public override string GetDisplayName()
        {
            return $"{brand} {model} - {btuInput:N0} BTU {afue:F1}% AFUE";
        }

        public override string GetSpecSummary()
        {
            return $"{btuInput:N0} BTU Input\n" +
                   $"{btuOutput:N0} BTU Output\n" +
                   $"{afue:F1}% AFUE\n" +
                   $"{tonnage} Ton Capacity\n" +
                   $"{cfm} CFM\n" +
                   $"{width}W x {height}H x {depth}D inches";
        }

        /// <summary>
        /// Calculate actual output BTU based on input and AFUE
        /// </summary>
        public int CalculateOutputBTU()
        {
            return Mathf.RoundToInt(btuInput * (afue / 100f));
        }

        /// <summary>
        /// Check if this furnace is compatible with a coil width
        /// </summary>
        public bool IsCompatibleWithCoilWidth(float coilWidth)
        {
            if (compatibleCoilWidths == null || compatibleCoilWidths.Count == 0)
                return false;

            foreach (var widthStr in compatibleCoilWidths)
            {
                if (float.TryParse(widthStr, out float compatibleWidth))
                {
                    if (Mathf.Abs(compatibleWidth - coilWidth) < 0.5f)
                        return true;
                }
            }
            return false;
        }
    }

    /// <summary>
    /// Evaporator coil data
    /// </summary>
    [Serializable]
    public class CoilData : EquipmentData
    {
        public float tonnage;       // 2, 2.5, 3, 3.5, 4, 5 ton
        public string coilType;     // A-Coil, N-Coil, Slab, Uncased
        public string refrigerant;  // R-410A, R-32, R-454B
        public string metering;     // TXV, Piston, EEV
        public float seer;          // SEER rating
        public float seer2;         // SEER2 rating (new standard)
        
        // Pressure specs
        public int maxPressurePsi;
        public float flowRateGPM;
        
        // Installation
        public string orientation;   // Vertical, Horizontal, Multi-position
        public bool casingIncluded;
        public float drainConnectionInches;
        
        // Compatibility
        public List<string> compatibleFurnaceModels;
        public List<string> compatibleCondenserModels;

        public override string GetDisplayName()
        {
            return $"{brand} {model} - {tonnage} Ton {coilType}";
        }

        public override string GetSpecSummary()
        {
            return $"{tonnage} Ton Capacity\n" +
                   $"SEER {seer} / SEER2 {seer2}\n" +
                   $"{refrigerant}\n" +
                   $"{metering} Metering\n" +
                   $"{coilType}\n" +
                   $"{width}W x {height}H x {depth}D inches";
        }

        /// <summary>
        /// Calculate BTU capacity from tonnage
        /// </summary>
        public int GetBTUCapacity()
        {
            return Mathf.RoundToInt(tonnage * 12000f);
        }

        /// <summary>
        /// Check if compatible with furnace model
        /// </summary>
        public bool IsCompatibleWithFurnace(string furnaceModel)
        {
            if (compatibleFurnaceModels == null)
                return false;

            return compatibleFurnaceModels.Contains(furnaceModel) || 
                   compatibleFurnaceModels.Exists(m => furnaceModel.Contains(m));
        }
    }

    /// <summary>
    /// Aprilaire humidifier data
    /// </summary>
    [Serializable]
    public class HumidifierData : EquipmentData
    {
        public int capacityGallonsPerDay;
        public string type;              // Bypass, Fan-Powered, Steam
        public bool automaticControl;
        public int maxCFM;
        public int minCFM;
        
        // Water specs
        public float waterPressureMinPSI;
        public float waterPressureMaxPSI;
        public float waterFlowRateGPH;
        
        // Installation
        public string mountingLocation;  // Supply Plenum, Return Plenum, Duct
        public bool requiresBypass;
        public float bypassDuctDiameter; // inches
        
        // Electrical
        public int voltage;
        public int watts;
        public bool requiresTransformer;
        
        // Coverage
        public int maxHomeSquareFeet;

        public override string GetDisplayName()
        {
            return $"{brand} Model {model} - {capacityGallonsPerDay} GPD";
        }

        public override string GetSpecSummary()
        {
            return $"{capacityGallonsPerDay} Gallons/Day\n" +
                   $"{type}\n" +
                   $"Max {maxHomeSquareFeet:N0} sq ft\n" +
                   $"{minCFM}-{maxCFM} CFM Range\n" +
                   $"{width}W x {height}H x {depth}D inches";
        }

        /// <summary>
        /// Check if humidifier is compatible with furnace CFM
        /// </summary>
        public bool IsCompatibleWithCFM(int furnaceCFM)
        {
            return furnaceCFM >= minCFM && furnaceCFM <= maxCFM;
        }

        /// <summary>
        /// Check if home size is within coverage
        /// </summary>
        public bool IsCompatibleWithHomeSize(float squareFeet)
        {
            return squareFeet <= maxHomeSquareFeet;
        }
    }

    /// <summary>
    /// Complete HVAC system configuration
    /// </summary>
    [Serializable]
    public class HVACSystemConfig
    {
        public FurnaceData furnace;
        public CoilData evaporatorCoil;
        public HumidifierData humidifier; // Optional
        
        public bool hasHumidifier => humidifier != null;

        /// <summary>
        /// Validate entire system compatibility
        /// </summary>
        public List<string> ValidateCompatibility()
        {
            var issues = new List<string>();

            if (furnace == null)
            {
                issues.Add("No furnace selected");
                return issues;
            }

            if (evaporatorCoil == null)
            {
                issues.Add("No evaporator coil selected");
                return issues;
            }

            // Check coil width compatibility
            if (!furnace.IsCompatibleWithCoilWidth(evaporatorCoil.width))
            {
                issues.Add($"Coil width ({evaporatorCoil.width}\") not compatible with furnace");
            }

            // Check tonnage match (within 0.5 ton)
            if (Mathf.Abs(furnace.tonnage - evaporatorCoil.tonnage) > 0.5f)
            {
                issues.Add($"Tonnage mismatch: Furnace {furnace.tonnage} ton, Coil {evaporatorCoil.tonnage} ton");
            }

            // Check CFM if coil specifies it
            if (furnace.cfm < 350 * evaporatorCoil.tonnage || furnace.cfm > 450 * evaporatorCoil.tonnage)
            {
                issues.Add($"Warning: CFM ({furnace.cfm}) may be outside optimal range for {evaporatorCoil.tonnage} ton coil");
            }

            // Check humidifier compatibility
            if (hasHumidifier)
            {
                if (!humidifier.IsCompatibleWithCFM(furnace.cfm))
                {
                    issues.Add($"Humidifier CFM range ({humidifier.minCFM}-{humidifier.maxCFM}) doesn't match furnace CFM ({furnace.cfm})");
                }
            }

            return issues;
        }

        /// <summary>
        /// Get total system dimensions (for space check)
        /// </summary>
        public Vector3 GetTotalDimensionsInches()
        {
            float maxWidth = furnace.width;
            float totalHeight = furnace.height;
            float maxDepth = furnace.depth;

            if (evaporatorCoil != null)
            {
                totalHeight += evaporatorCoil.height;
                maxWidth = Mathf.Max(maxWidth, evaporatorCoil.width);
                maxDepth = Mathf.Max(maxDepth, evaporatorCoil.depth);
            }

            if (hasHumidifier)
            {
                maxWidth = Mathf.Max(maxWidth, maxWidth + humidifier.width);
                maxDepth = Mathf.Max(maxDepth, humidifier.depth);
            }

            return new Vector3(maxWidth, totalHeight, maxDepth);
        }

        public float GetTotalWeight()
        {
            float total = furnace.weight;
            if (evaporatorCoil != null)
                total += evaporatorCoil.weight;
            if (hasHumidifier)
                total += humidifier.weight;
            return total;
        }

        public string GetSystemSummary()
        {
            string summary = "=== HVAC System Configuration ===\n\n";
            
            summary += "FURNACE:\n" + furnace.GetSpecSummary() + "\n\n";
            
            if (evaporatorCoil != null)
            {
                summary += "EVAPORATOR COIL:\n" + evaporatorCoil.GetSpecSummary() + "\n\n";
            }
            
            if (hasHumidifier)
            {
                summary += "HUMIDIFIER:\n" + humidifier.GetSpecSummary() + "\n\n";
            }

            var issues = ValidateCompatibility();
            if (issues.Count > 0)
            {
                summary += "COMPATIBILITY ISSUES:\n";
                foreach (var issue in issues)
                {
                    summary += "⚠ " + issue + "\n";
                }
            }
            else
            {
                summary += "✓ All components compatible\n";
            }

            return summary;
        }
    }
}

