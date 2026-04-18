using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BreweryGame.Systems;

public class PlacedEquipment
{
    public int Id { get; init; }
    public EquipmentData Equipment { get; init; } = null!;
    public int GridX { get; set; }
    public int GridY { get; set; }
}

public class BuildingSystem
{
    private readonly List<PlacedEquipment> _placed = new();
    private bool[,] _grid;
    private int _nextId = 1;

    public RoomData CurrentRoom { get; private set; }
    public IReadOnlyList<PlacedEquipment> PlacedItems => _placed;

    public BuildingSystem(RoomData room)
    {
        CurrentRoom = room;
        _grid = new bool[room.GridW, room.GridH];
    }

    public bool CanPlace(EquipmentData equipment, int gridX, int gridY)
    {
        if (gridX < 0 || gridY < 0) return false;
        if (gridX + equipment.GridW > CurrentRoom.GridW) return false;
        if (gridY + equipment.GridH > CurrentRoom.GridH) return false;

        for (int x = gridX; x < gridX + equipment.GridW; x++)
            for (int y = gridY; y < gridY + equipment.GridH; y++)
                if (_grid[x, y]) return false;

        return true;
    }

    public bool Place(EquipmentData equipment, int gridX, int gridY, EconomyManager economy)
    {
        if (!CanPlace(equipment, gridX, gridY)) return false;
        if (!economy.SpendMoney(equipment.Cost)) return false;

        OccupyCells(equipment, gridX, gridY, true);
        _placed.Add(new PlacedEquipment
        {
            Id = _nextId++,
            Equipment = equipment,
            GridX = gridX,
            GridY = gridY
        });
        return true;
    }

    public bool Remove(int placedId, EconomyManager economy)
    {
        var item = _placed.FirstOrDefault(p => p.Id == placedId);
        if (item == null) return false;

        OccupyCells(item.Equipment, item.GridX, item.GridY, false);
        _placed.Remove(item);
        economy.AddMoney(item.Equipment.Cost / 2f);
        return true;
    }

    public bool Move(int placedId, int newGridX, int newGridY)
    {
        var item = _placed.FirstOrDefault(p => p.Id == placedId);
        if (item == null) return false;

        // Temporarily free cells to check new position
        OccupyCells(item.Equipment, item.GridX, item.GridY, false);
        bool canPlace = CanPlace(item.Equipment, newGridX, newGridY);

        if (!canPlace)
        {
            OccupyCells(item.Equipment, item.GridX, item.GridY, true);
            return false;
        }

        OccupyCells(item.Equipment, newGridX, newGridY, true);
        item.GridX = newGridX;
        item.GridY = newGridY;
        return true;
    }

    public bool UpgradeRoom(RoomData newRoom, EconomyManager economy, ExperienceManager xp)
    {
        if (!xp.IsEquipmentUnlocked(newRoom.XpRequired)) return false;
        if (!economy.SpendMoney(newRoom.Cost)) return false;

        var newGrid = new bool[newRoom.GridW, newRoom.GridH];
        // Copy existing occupancy (placed items retain positions if they fit)
        foreach (var item in _placed)
        {
            for (int x = item.GridX; x < item.GridX + item.Equipment.GridW; x++)
                for (int y = item.GridY; y < item.GridY + item.Equipment.GridH; y++)
                    if (x < newRoom.GridW && y < newRoom.GridH)
                        newGrid[x, y] = true;
        }

        CurrentRoom = newRoom;
        _grid = newGrid;
        return true;
    }

    public void SaveLayout(string path)
    {
        var dto = new LayoutDto(
            CurrentRoom.Id,
            _placed.Select(p => new PlacedItemDto(p.Id, p.Equipment.Id, p.GridX, p.GridY)).ToList()
        );

        var dir = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        var json = JsonSerializer.Serialize(dto, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            WriteIndented = true
        });
        File.WriteAllText(path, json);
    }

    public void LoadLayout(string path, EquipmentRegistry registry)
    {
        if (!File.Exists(path)) return;

        try
        {
            var json = File.ReadAllText(path);
            var dto = JsonSerializer.Deserialize<LayoutDto>(json, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
            });
            if (dto == null) return;

            var room = registry.GetRoomById(dto.Room);
            if (room != null)
            {
                CurrentRoom = room;
                _grid = new bool[room.GridW, room.GridH];
            }

            _placed.Clear();
            _nextId = 1;

            foreach (var item in dto.Placed)
            {
                var eq = registry.GetById(item.EquipmentId);
                if (eq == null) continue;

                if (!CanPlace(eq, item.GridX, item.GridY)) continue;

                OccupyCells(eq, item.GridX, item.GridY, true);
                _placed.Add(new PlacedEquipment
                {
                    Id = item.Id,
                    Equipment = eq,
                    GridX = item.GridX,
                    GridY = item.GridY
                });
                if (item.Id >= _nextId) _nextId = item.Id + 1;
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[BuildingSystem] Failed to load layout: {ex.Message}");
        }
    }

    private void OccupyCells(EquipmentData equipment, int gridX, int gridY, bool value)
    {
        for (int x = gridX; x < gridX + equipment.GridW; x++)
            for (int y = gridY; y < gridY + equipment.GridH; y++)
                if (x < CurrentRoom.GridW && y < CurrentRoom.GridH)
                    _grid[x, y] = value;
    }
}

// Internal DTOs for JSON serialization
file record LayoutDto(string Room, List<PlacedItemDto> Placed);
file record PlacedItemDto(int Id, string EquipmentId, int GridX, int GridY);
