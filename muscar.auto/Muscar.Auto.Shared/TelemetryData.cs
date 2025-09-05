using System;
using System.Text.Json;

namespace Muscar.Auto.Shared
{
    /// <summary>
    /// Represents telemetry data from a vehicle
    /// </summary>
    public class TelemetryData
    {
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public int Speed { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public string VehicleId { get; set; } = string.Empty;

        /// <summary>
        /// Converts telemetry data to JSON string
        /// </summary>
        public string ToJson()
        {
            return JsonSerializer.Serialize(this, new JsonSerializerOptions 
            { 
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase 
            });
        }

        /// <summary>
        /// Creates telemetry data from JSON string
        /// </summary>
        public static TelemetryData? FromJson(string json)
        {
            try
            {
                return JsonSerializer.Deserialize<TelemetryData>(json, new JsonSerializerOptions 
                { 
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase 
                });
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Creates telemetry data from legacy format string
        /// </summary>
        public static TelemetryData? FromLegacyFormat(string legacyData)
        {
            try
            {
                // Parse: "Latitude: 45.123456, Longitude: 123.789012, Speed: 65"
                var parts = legacyData.Split(',');
                if (parts.Length != 3) return null;

                var latPart = parts[0].Trim().Replace("Latitude:", "").Trim();
                var lonPart = parts[1].Trim().Replace("Longitude:", "").Trim();
                var speedPart = parts[2].Trim().Replace("Speed:", "").Trim();

                return new TelemetryData
                {
                    Latitude = double.Parse(latPart),
                    Longitude = double.Parse(lonPart),
                    Speed = int.Parse(speedPart),
                    VehicleId = "SIMULATOR-001"
                };
            }
            catch
            {
                return null;
            }
        }

        public override string ToString()
        {
            return $"Vehicle: {VehicleId}, Lat: {Latitude:F6}, Lon: {Longitude:F6}, Speed: {Speed} km/h";
        }
    }
}
