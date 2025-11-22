using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Newtonsoft.Json;

namespace HVACSalesAR.Equipment
{
    /// <summary>
    /// Equipment database - loads from JSON, provides search/filter
    /// Singleton pattern for global access
    /// </summary>
    public class EquipmentDatabase : MonoBehaviour
    {
        private static EquipmentDatabase instance;
        public static EquipmentDatabase Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("[EquipmentDatabase]");
                    instance = go.AddComponent<EquipmentDatabase>();
                    DontDestroyOnLoad(go);
                }
                return instance;
            }
        }

        [Header("Data Files")]
        [SerializeField] private TextAsset furnacesJSON;
        [SerializeField] private TextAsset coilsJSON;
        [SerializeField] private TextAsset humidifiersJSON;

        // In-memory databases
        private List<FurnaceData> furnaces = new List<FurnaceData>();
        private List<CoilData> coils = new List<CoilData>();
        private List<HumidifierData> humidifiers = new List<HumidifierData>();

        private bool isLoaded = false;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }

            instance = this;
            DontDestroyOnLoad(gameObject);

            LoadDatabase();
        }

        /// <summary>
        /// Load all equipment data from JSON files or create sample data
        /// </summary>
        public void LoadDatabase()
        {
            if (isLoaded)
                return;

            try
            {
                // For now, create sample data
                // TODO: Load from JSON files in StreamingAssets
                furnaces = CreateSampleFurnaces();
                coils = CreateSampleCoils();
                humidifiers = CreateSampleHumidifiers();

                isLoaded = true;
                Debug.Log($"[EquipmentDatabase] Loaded: {furnaces.Count} furnaces, {coils.Count} coils, {humidifiers.Count} humidifiers");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[EquipmentDatabase] Load error: {ex.Message}");
            }
        }

        // FURNACE QUERIES
        public List<FurnaceData> GetAllFurnaces() => furnaces;
        public FurnaceData GetFurnaceById(string id) => furnaces.Find(f => f.id == id);
        public List<FurnaceData> FilterFurnacesByBTU(int minBTU, int maxBTU) => 
            furnaces.Where(f => f.btuInput >= minBTU && f.btuInput <= maxBTU).ToList();

        // COIL QUERIES
        public List<CoilData> GetAllCoils() => coils;
        public List<CoilData> GetCompatibleCoils(FurnaceData furnace) =>
            coils.Where(c => c.IsCompatibleWithFurnace(furnace.model) &&
                            Mathf.Abs(c.tonnage - furnace.tonnage) < 0.5f).ToList();

        // HUMIDIFIER QUERIES
        public List<HumidifierData> GetAllHumidifiers() => humidifiers;
        public List<HumidifierData> GetCompatibleHumidifiers(FurnaceData furnace, float homeSquareFeet) =>
            humidifiers.Where(h => h.IsCompatibleWithCFM(furnace.cfm) &&
                                  h.IsCompatibleWithHomeSize(homeSquareFeet)).ToList();

        // SAMPLE DATA
        private List<FurnaceData> CreateSampleFurnaces()
        {
            return new List<FurnaceData>
            {
                new FurnaceData
                {
                    id = "goodman_gmvc960603bn",
                    model = "GMVC960603BN",
                    brand = "Goodman",
                    btuInput = 60000,
                    afue = 96f,
                    fuelType = "Natural Gas",
                    tonnage = 2.5f,
                    cfm = 1000,
                    width = 17.5f,
                    height = 33.5f,
                    depth = 28.5f,
                    weight = 140f,
                    blowerType = "Variable Speed ECM",
                    twoStage = true,
                    compatibleCoilWidths = new List<string> { "17.5", "21" },
                    coilPosition = "Top"
                }
            };
        }

        private List<CoilData> CreateSampleCoils()
        {
            return new List<CoilData>
            {
                new CoilData
                {
                    id = "goodman_capf3636c6",
                    model = "CAPF3636C6",
                    brand = "Goodman",
                    tonnage = 3f,
                    coilType = "A-Coil",
                    refrigerant = "R-410A",
                    metering = "TXV",
                    seer = 16f,
                    width = 21f,
                    height = 28f,
                    depth = 21f,
                    compatibleFurnaceModels = new List<string> { "GMVC96" }
                }
            };
        }

        private List<HumidifierData> CreateSampleHumidifiers()
        {
            return new List<HumidifierData>
            {
                new HumidifierData
                {
                    id = "aprilaire_720",
                    model = "720",
                    brand = "Aprilaire",
                    capacityGallonsPerDay = 18,
                    type = "Fan-Powered",
                    maxCFM = 2000,
                    minCFM = 800,
                    width = 11.5f,
                    height = 15.75f,
                    depth = 10.875f,
                    maxHomeSquareFeet = 4200
                }
            };
        }
    }
}

