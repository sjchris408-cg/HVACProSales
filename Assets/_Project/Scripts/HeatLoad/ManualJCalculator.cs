using System;
using System.Collections.Generic;
using UnityEngine;
using HVACSalesAR.Core;

namespace HVACSalesAR.HeatLoad
{
    public class ManualJCalculator
    {
        private const float BTU_PER_TON = 12000f;
        private const float CFM_PER_TON_STANDARD = 400f;
        private const float CFM_PER_TON_DRY = 350f;

        public static HeatLoadResult Calculate(FloorPlanData floorPlan, CityConfig city, InsulationProfile insulation)
        {
            var result = new HeatLoadResult();
            
            float heatingTempDiff = 70f - city.WinterDesignTemp;
            float coolingTempDiff = city.SummerDesignTemp - 75f;

            // Wall loads
            float wallUFactor = 1f / insulation.wallRValue;
            result.heatingBTU += floorPlan.totalWallArea * wallUFactor * heatingTempDiff;
            result.coolingBTU += floorPlan.totalWallArea * wallUFactor * coolingTempDiff;

            // Ceiling loads
            float ceilingUFactor = 1f / insulation.ceilingRValue;
            result.heatingBTU += floorPlan.totalSquareFeet * ceilingUFactor * heatingTempDiff;
            result.coolingBTU += floorPlan.totalSquareFeet * ceilingUFactor * (coolingTempDiff + 40f);

            // Window loads
            result.heatingBTU += floorPlan.totalWindowArea * insulation.windowUFactor * heatingTempDiff * 24f;
            result.coolingBTU += floorPlan.totalWindowArea * insulation.windowUFactor * coolingTempDiff * 24f;

            // Solar gain
            float solarGain = 0f;
            foreach (var window in floorPlan.windows)
            {
                float intensity = window.orientation == "South" ? 180f : 100f;
                solarGain += window.area * intensity * insulation.windowSHGC;
            }
            result.coolingBTU += solarGain;

            // Infiltration
            float ach = 0.35f;
            result.heatingBTU += floorPlan.totalVolume * ach * 1.08f * heatingTempDiff;
            result.coolingBTU += floorPlan.totalVolume * ach * 1.1f * coolingTempDiff;

            // Internal gains
            result.coolingBTU += 2000f + (floorPlan.totalSquareFeet * 1.5f);

            // Duct losses
            float ductFactor = insulation.ductsInConditionedSpace ? 1.1f : 1.2f;
            result.heatingBTU *= ductFactor;
            result.coolingBTU *= ductFactor;

            // Altitude correction
            result.coolingBTU *= city.AirDensityCorrectionFactor();

            // Calculate equipment sizing
            result.recommendedTonnage = Mathf.Ceil((result.coolingBTU / BTU_PER_TON) * 2f) / 2f;
            float cfmPerTon = city.ClimateZone.EndsWith("B") ? CFM_PER_TON_DRY : CFM_PER_TON_STANDARD;
            result.recommendedCFM = Mathf.RoundToInt(result.recommendedTonnage * cfmPerTon);

            // Round
            result.heatingBTU = Mathf.Round(result.heatingBTU / 5000f) * 5000f;
            result.coolingBTU = Mathf.Round(result.coolingBTU / 1000f) * 1000f;

            return result;
        }
    }

    [Serializable]
    public class FloorPlanData
    {
        public float totalSquareFeet;
        public float totalWallArea;
        public float totalWindowArea;
        public float totalDoorArea;
        public float totalVolume;
        public float ceilingHeight;
        public int constructionYear;
        public List<WindowData> windows = new List<WindowData>();
    }

    [Serializable]
    public class WindowData
    {
        public float area;
        public string orientation;
    }

    [Serializable]
    public class InsulationProfile
    {
        public float wallRValue = 13f;
        public float ceilingRValue = 30f;
        public float floorRValue = 19f;
        public float windowUFactor = 0.5f;
        public float windowSHGC = 0.6f;
        public bool ductsInConditionedSpace = false;

        public static InsulationProfile CreateTypical() => new InsulationProfile();
    }

    [Serializable]
    public class HeatLoadResult
    {
        public float heatingBTU;
        public float coolingBTU;
        public float recommendedTonnage;
        public int recommendedCFM;

        public string GetSummary()
        {
            return $"Heating: {heatingBTU:N0} BTU/h\n" +
                   $"Cooling: {coolingBTU:N0} BTU/h\n" +
                   $"Recommended: {recommendedTonnage} ton\n" +
                   $"Airflow: {recommendedCFM} CFM";
        }
    }
}

