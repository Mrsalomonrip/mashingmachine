using System;
using System.Collections.Generic;

namespace BreweryGame.Systems;

public enum Season { Wiosna, Lato, Jesien, Zima }

public class MarketSystem
{
    private readonly float _saturationThreshold;
    private readonly int _saturationBaseDays;
    private readonly float _elasticityCoefficient;
    private readonly float _dailyPressureDecay;
    private readonly Dictionary<string, float> _beerBasePrices;
    private readonly Dictionary<string, Dictionary<string, float>> _seasonModifiers;
    private readonly Dictionary<IngredientType, float> _ingredientBasePrices;

    private readonly Dictionary<IngredientType, float> _buyPressure = new();
    private readonly Dictionary<string, float> _sellPressure = new();
    private readonly Dictionary<string, int> _saturationDays = new();

    private Season _currentSeason = Season.Wiosna;

    // Base buy prices per ingredient type (placeholder — real values come from callers or json)
    private static readonly Dictionary<IngredientType, float> DefaultBaseBuyPrices = new()
    {
        [IngredientType.Slod]    = 2.0f,
        [IngredientType.Chmiel]  = 5.0f,
        [IngredientType.Drozde]  = 3.0f,
        [IngredientType.Butelki] = 1.0f,
        [IngredientType.Dodatki] = 4.0f,
    };

    public MarketSystem(
        float saturationThreshold,
        int saturationBaseDays,
        float elasticityCoefficient,
        float dailyPressureDecay,
        Dictionary<string, float> beerBasePrices,
        Dictionary<string, Dictionary<string, float>> seasonModifiers,
        Dictionary<IngredientType, float>? ingredientBasePrices = null)
    {
        _saturationThreshold    = saturationThreshold;
        _saturationBaseDays     = saturationBaseDays;
        _elasticityCoefficient  = elasticityCoefficient;
        _dailyPressureDecay     = dailyPressureDecay;
        _beerBasePrices         = beerBasePrices;
        _seasonModifiers        = seasonModifiers;
        _ingredientBasePrices   = ingredientBasePrices ?? DefaultBaseBuyPrices;
    }

    // buyPrice = baseBuyPrice × seasonalModifier(ingredient, currentSeason) × (1 + buyPressure[ingredient])
    public float GetBuyPrice(IngredientType type)
    {
        float basePrice = _ingredientBasePrices.TryGetValue(type, out float bp) ? bp : 1.0f;
        float seasonal  = GetSeasonalModifier(type);
        float pressure  = _buyPressure.TryGetValue(type, out float p) ? p : 0f;
        return basePrice * seasonal * (1f + pressure);
    }

    // sellPrice = baseSellPrice × (1 - sellPressure), clamped to ≥ 0; returns 0 when saturated
    public float GetSellPrice(string beerStyle)
    {
        if (IsSaturated(beerStyle))
            return 0f;

        float basePrice = _beerBasePrices.TryGetValue(beerStyle, out float bp) ? bp : 0f;
        float pressure  = _sellPressure.TryGetValue(beerStyle, out float p) ? p : 0f;
        return Math.Max(0f, basePrice * (1f - pressure));
    }

    // Increases buy pressure
    public void RegisterPurchase(IngredientType type, int amount)
    {
        if (!_buyPressure.ContainsKey(type))
            _buyPressure[type] = 0f;
        _buyPressure[type] += amount * _elasticityCoefficient;
    }

    // Increases sell pressure + tracks saturation
    public void RegisterSale(string beerStyle, float liters)
    {
        if (!_sellPressure.ContainsKey(beerStyle))
            _sellPressure[beerStyle] = 0f;
        _sellPressure[beerStyle] += liters * _elasticityCoefficient;

        // Saturation: if liters >= threshold, add saturation days
        if (liters >= _saturationThreshold)
        {
            int blocks = (int)Math.Floor(liters / _saturationThreshold);
            if (!_saturationDays.ContainsKey(beerStyle))
                _saturationDays[beerStyle] = 0;
            _saturationDays[beerStyle] += blocks * _saturationBaseDays;
        }
    }

    public void AdvanceSeason(Season season)
    {
        _currentSeason = season;
    }

    // Decay pressures and decrement saturation days
    public void AdvanceDay()
    {
        float retainFactor = 1f - _dailyPressureDecay;

        foreach (var key in new List<IngredientType>(_buyPressure.Keys))
            _buyPressure[key] *= retainFactor;

        foreach (var key in new List<string>(_sellPressure.Keys))
            _sellPressure[key] *= retainFactor;

        foreach (var key in new List<string>(_saturationDays.Keys))
            _saturationDays[key] = Math.Max(0, _saturationDays[key] - 1);
    }

    public bool IsSaturated(string beerStyle)
        => _saturationDays.TryGetValue(beerStyle, out int days) && days > 0;

    public int SaturationDaysRemaining(string beerStyle)
        => _saturationDays.TryGetValue(beerStyle, out int days) ? days : 0;

    private float GetSeasonalModifier(IngredientType type)
    {
        string ingredientKey = type.ToString();
        string seasonKey     = _currentSeason.ToString();

        if (_seasonModifiers.TryGetValue(ingredientKey, out var seasons) &&
            seasons.TryGetValue(seasonKey, out float modifier))
            return modifier;

        return 1.0f;
    }
}
