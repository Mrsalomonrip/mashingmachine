using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BreweryGame.Systems;

public class EquipmentRegistry
{
    private readonly List<EquipmentData> _equipment;
    private readonly List<RoomData> _rooms;

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        WriteIndented = false,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    public IReadOnlyList<EquipmentData> AllEquipment => _equipment;
    public IReadOnlyList<RoomData> AllRooms => _rooms;

    public EquipmentRegistry(string equipmentJsonPath, string roomsJsonPath)
    {
        try
        {
            var eqJson = File.ReadAllText(equipmentJsonPath);
            _equipment = JsonSerializer.Deserialize<List<EquipmentData>>(eqJson, JsonOpts)
                         ?? new List<EquipmentData>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[EquipmentRegistry] Failed to load equipment: {ex.Message}");
            _equipment = new List<EquipmentData>();
        }

        try
        {
            var rmJson = File.ReadAllText(roomsJsonPath);
            _rooms = JsonSerializer.Deserialize<List<RoomData>>(rmJson, JsonOpts)
                     ?? new List<RoomData>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[EquipmentRegistry] Failed to load rooms: {ex.Message}");
            _rooms = new List<RoomData>();
        }
    }

    public EquipmentData? GetById(string id) =>
        _equipment.Find(e => e.Id == id);

    public RoomData? GetRoomById(string id) =>
        _rooms.Find(r => r.Id == id);
}
