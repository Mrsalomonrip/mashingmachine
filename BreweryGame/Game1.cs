using System;
using System.Collections.Generic;
using System.Text.Json;
using BreweryGame.Core;
using BreweryGame.Scenes;
using BreweryGame.Systems;
using BreweryGame.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace BreweryGame;

public class Game1 : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private SpriteBatch _spriteBatch = null!;
    private SceneManager _sceneManager = null!;
    private InputManager _inputManager = null!;

    private InventoryManager _inventoryManager = null!;
    private EconomyManager _economyManager = null!;
    private MarketSystem _marketSystem = null!;
    private ContractSystem _contractSystem = null!;
    private ExperienceManager _experienceManager = null!;

    private HudPanel? _hudPanel;
    private SpriteFont? _font;

    public Game1()
    {
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = 800,
            PreferredBackBufferHeight = 600
        };
        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    protected override void Initialize()
    {
        _inputManager = new InputManager();
        _sceneManager = new SceneManager();
        _inventoryManager = new InventoryManager();
        _economyManager = new EconomyManager();
        _experienceManager = new ExperienceManager();
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);

        // Load ingredient base prices from JSON
        var ingredientJson = System.IO.File.ReadAllText("Content/Data/ingredients.json");
        using var ingredientDoc = JsonDocument.Parse(ingredientJson);
        var ingredientRoot = ingredientDoc.RootElement;
        
        var ingredientBasePrices = new Dictionary<IngredientType, float>();
        if (ingredientRoot.ValueKind == System.Text.Json.JsonValueKind.Array)
        {
            foreach (var ingredient in ingredientRoot.EnumerateArray())
            {
                string type = ingredient.GetProperty("type").GetString() ?? "";
                float basePrice = ingredient.GetProperty("base_price").GetSingle();
                
                if (Enum.TryParse<IngredientType>(type, out var ingredientType))
                    ingredientBasePrices[ingredientType] = basePrice;
            }
        }

        // Load market config from JSON
        var marketJson = System.IO.File.ReadAllText("Content/Data/market.json");
        using var doc = JsonDocument.Parse(marketJson);
        var root = doc.RootElement;

        float saturationThreshold = root.GetProperty("saturation_threshold_liters").GetSingle();
        int saturationBaseDays = root.GetProperty("saturation_base_days").GetInt32();
        float elasticityCoefficient = root.GetProperty("elasticity_coefficient").GetSingle();
        float dailyPressureDecay = root.GetProperty("daily_pressure_decay").GetSingle();

        var beerBasePrices = new Dictionary<string, float>();
        foreach (var entry in root.GetProperty("beer_sell_prices").EnumerateObject())
            beerBasePrices[entry.Name] = entry.Value.GetSingle();

        var seasonModifiers = new Dictionary<string, Dictionary<string, float>>();
        foreach (var ingredient in root.GetProperty("season_modifiers").EnumerateObject())
        {
            var seasons = new Dictionary<string, float>();
            foreach (var season in ingredient.Value.EnumerateObject())
                seasons[season.Name] = season.Value.GetSingle();
            seasonModifiers[ingredient.Name] = seasons;
        }

        _marketSystem = new MarketSystem(
            saturationThreshold,
            saturationBaseDays,
            elasticityCoefficient,
            dailyPressureDecay,
            beerBasePrices,
            seasonModifiers,
            ingredientBasePrices);

        _contractSystem = new ContractSystem(_economyManager, _inventoryManager);
        
        // Load contracts from JSON and seed the system
        try
        {
            var contractsJson = System.IO.File.ReadAllText("Content/Data/contracts.json");
            using var contractsDoc = JsonDocument.Parse(contractsJson);
            var contractsRoot = contractsDoc.RootElement;
            
            var contracts = new List<Contract>();
            if (contractsRoot.ValueKind == System.Text.Json.JsonValueKind.Array)
            {
                int id = 0;
                foreach (var contractElem in contractsRoot.EnumerateArray())
                {
                    string beerStyle = contractElem.GetProperty("beer_style").GetString() ?? "";
                    float liters = contractElem.GetProperty("liters").GetSingle();
                    int deadline = contractElem.GetProperty("deadline_days").GetInt32();
                    float reward = contractElem.GetProperty("reward_money").GetSingle();
                    float penalty = contractElem.GetProperty("penalty_reputation").GetSingle();
                    
                    contracts.Add(new Contract($"contract_{id++}", beerStyle, liters, deadline, reward, penalty));
                }
            }
            _contractSystem.RefreshAvailable(contracts);
        }
        catch (Exception ex)
        {
            System.Console.WriteLine($"[Game1] Failed to load contracts: {ex.Message}");
        }

        _font = Content.Load<SpriteFont>("Fonts/default");
        _hudPanel = new HudPanel(_economyManager, _inventoryManager, _font);

        // Start at ExteriorScene to allow navigation to Brewery and Pub
        var scene = new ExteriorScene(GraphicsDevice, _inputManager,
            _inventoryManager, _economyManager, _marketSystem, _contractSystem, _experienceManager);
        _sceneManager.SetScene(scene, Content);
    }

    protected override void Update(GameTime gameTime)
    {
        _inputManager.Update();
        _sceneManager.Update(gameTime);
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(new Color(30, 30, 40));
        _sceneManager.Draw(_spriteBatch);
        _hudPanel?.Draw(_spriteBatch, GraphicsDevice);
        base.Draw(gameTime);
    }
}
