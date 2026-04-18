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
        base.Initialize();
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);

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
            seasonModifiers);

        _contractSystem = new ContractSystem(_economyManager, _inventoryManager);

        _font = Content.Load<SpriteFont>("Fonts/default");
        _hudPanel = new HudPanel(_economyManager, _inventoryManager, _font);

        // Start at ExteriorScene to allow navigation to Brewery and Pub
        var scene = new ExteriorScene(GraphicsDevice, _inputManager,
            _inventoryManager, _economyManager, _marketSystem, _contractSystem);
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
