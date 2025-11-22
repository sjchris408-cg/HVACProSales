using System;
using System.Collections.Generic;
using UnityEngine;

namespace HVACSalesAR.Core
{
    /// <summary>
    /// City-specific configuration including climate zone and utility provider
    /// </summary>
    [Serializable]
    public class CityConfig
    {
        [SerializeField] private string cityId;
        [SerializeField] private string cityName;
        [SerializeField] private string state;
        [SerializeField] private string utilityProvider;
        [SerializeField] private string climateZone;
        [SerializeField] private float latitude;
        [SerializeField] private float longitude;

        // Design temperatures for Manual J calculations
        [SerializeField] private float winterDesignTemp; // °F
        [SerializeField] private float summerDesignTemp; // °F
        [SerializeField] private int heatingDegreeDays;
        [SerializeField] private int coolingDegreeDays;

        // Altitude for air density calculations
        [SerializeField] private int elevationFeet;

        public string CityId => cityId;
        public string CityName => cityName;
        public string State => state;
        public string UtilityProvider => utilityProvider;
        public string ClimateZone => climateZone;
        public float Latitude => latitude;
        public float Longitude => longitude;
        public float WinterDesignTemp => winterDesignTemp;
        public float SummerDesignTemp => summerDesignTemp;
        public int HeatingDegreeDays => heatingDegreeDays;
        public int CoolingDegreeDays => coolingDegreeDays;
        public int ElevationFeet => elevationFeet;

        /// <summary>
        /// Get all supported cities
        /// </summary>
        public static List<CityConfig> GetSupportedCities()
        {
            return new List<CityConfig>
            {
                CreateSaltLakeCity(),
                CreateDenver(),
                CreateBoise()
            };
        }

        /// <summary>
        /// Salt Lake City configuration
        /// </summary>
        private static CityConfig CreateSaltLakeCity()
        {
            return new CityConfig
            {
                cityId = "salt_lake_city",
                cityName = "Salt Lake City",
                state = "Utah",
                utilityProvider = "Dominion Energy",
                climateZone = "5B", // Cold - Dry
                latitude = 40.7608f,
                longitude = -111.8910f,
                winterDesignTemp = 2f, // 99% design temp
                summerDesignTemp = 97f, // 1% design temp
                heatingDegreeDays = 6052,
                coolingDegreeDays = 1205,
                elevationFeet = 4226
            };
        }

        /// <summary>
        /// Denver configuration
        /// </summary>
        private static CityConfig CreateDenver()
        {
            return new CityConfig
            {
                cityId = "denver",
                cityName = "Denver",
                state = "Colorado",
                utilityProvider = "Xcel Energy",
                climateZone = "5B", // Cold - Dry
                latitude = 39.7392f,
                longitude = -104.9903f,
                winterDesignTemp = -2f,
                summerDesignTemp = 93f,
                heatingDegreeDays = 6128,
                coolingDegreeDays = 696,
                elevationFeet = 5280
            };
        }

        /// <summary>
        /// Boise configuration
        /// </summary>
        private static CityConfig CreateBoise()
        {
            return new CityConfig
            {
                cityId = "boise",
                cityName = "Boise",
                state = "Idaho",
                utilityProvider = "Idaho Power",
                climateZone = "5B", // Cold - Dry
                latitude = 43.6150f,
                longitude = -116.2023f,
                winterDesignTemp = 7f,
                summerDesignTemp = 96f,
                heatingDegreeDays = 5809,
                coolingDegreeDays = 948,
                elevationFeet = 2730
            };
        }

        /// <summary>
        /// Get city by ID
        /// </summary>
        public static CityConfig GetCityById(string id)
        {
            var cities = GetSupportedCities();
            return cities.Find(c => c.cityId == id);
        }

        /// <summary>
        /// Auto-detect city based on GPS coordinates
        /// </summary>
        public static CityConfig DetectCity(float latitude, float longitude)
        {
            var cities = GetSupportedCities();
            CityConfig closest = null;
            float minDistance = float.MaxValue;

            foreach (var city in cities)
            {
                float distance = Vector2.Distance(
                    new Vector2(latitude, longitude),
                    new Vector2(city.latitude, city.longitude)
                );

                if (distance < minDistance)
                {
                    minDistance = distance;
                    closest = city;
                }
            }

            return closest;
        }

        /// <summary>
        /// Air density correction factor based on elevation
        /// Used for CFM calculations
        /// </summary>
        public float AirDensityCorrectionFactor()
        {
            // Standard air density at sea level: 0.075 lb/ft³
            // Decreases with elevation
            return 1.0f - (elevationFeet / 100000f);
        }

        public override string ToString()
        {
            return $"{cityName}, {state} - {utilityProvider} (Zone {climateZone})";
        }
    }
}

