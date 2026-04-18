using BreweryGame.Systems;

namespace BreweryGame.Tests.Systems;

public class MarketSystemTests
{
    private static MarketSystem CreateMarket() => new MarketSystem(
        saturationThreshold:   20f,
        saturationBaseDays:    3,
        elasticityCoefficient: 0.05f,
        dailyPressureDecay:    0.15f,
        beerBasePrices: new() { ["Porter Ale"] = 4.5f, ["Lager"] = 3.0f },
        seasonModifiers: new()
        {
            ["Slod"]    = new() { ["Wiosna"] = 1.0f, ["Lato"] = 0.9f,  ["Jesien"] = 1.2f, ["Zima"] = 1.3f },
            ["Chmiel"]  = new() { ["Wiosna"] = 1.0f, ["Lato"] = 1.1f,  ["Jesien"] = 1.0f, ["Zima"] = 0.9f },
            ["Drozde"]  = new() { ["Wiosna"] = 1.0f, ["Lato"] = 1.0f,  ["Jesien"] = 1.0f, ["Zima"] = 1.0f },
            ["Butelki"] = new() { ["Wiosna"] = 1.0f, ["Lato"] = 1.0f,  ["Jesien"] = 1.0f, ["Zima"] = 1.0f },
            ["Dodatki"] = new() { ["Wiosna"] = 1.0f, ["Lato"] = 1.0f,  ["Jesien"] = 1.0f, ["Zima"] = 1.0f },
        });

    [Fact]
    public void BuyPrice_IncreasesAfterPurchase()
    {
        var market = CreateMarket();
        float priceBefore = market.GetBuyPrice(IngredientType.Slod);

        market.RegisterPurchase(IngredientType.Slod, 10);

        float priceAfter = market.GetBuyPrice(IngredientType.Slod);
        Assert.True(priceAfter > priceBefore,
            $"Expected price after purchase ({priceAfter}) to be greater than before ({priceBefore})");
    }

    [Fact]
    public void SellPrice_DecreasesAfterSale()
    {
        var market = CreateMarket();
        float priceBefore = market.GetSellPrice("Porter Ale");

        // Small amount — below saturation threshold of 20L
        market.RegisterSale("Porter Ale", 5f);

        float priceAfter = market.GetSellPrice("Porter Ale");
        Assert.True(priceAfter < priceBefore,
            $"Expected sell price after sale ({priceAfter}) to be less than before ({priceBefore})");
    }

    [Fact]
    public void SeasonModifier_AppliesCorrectly()
    {
        var market = CreateMarket();
        market.AdvanceSeason(Season.Jesien);

        // Base price for Slod is 2.0, Jesien modifier is 1.2, no pressure → 2.0 × 1.2 = 2.4
        float price = market.GetBuyPrice(IngredientType.Slod);
        Assert.Equal(2.4f, price, precision: 4);
    }

    [Fact]
    public void Saturation_BlocksSaleAfterLargeVolume()
    {
        var market = CreateMarket();

        // Register a sale of 20L or more (threshold = 20)
        market.RegisterSale("Lager", 20f);

        Assert.True(market.IsSaturated("Lager"), "Market should be saturated after large sale");
        Assert.Equal(0f, market.GetSellPrice("Lager"));
    }

    [Fact]
    public void Saturation_ClearsAfterDays()
    {
        var market = CreateMarket();

        // Saturate the market: 20L → 1 block × 3 days = 3 saturation days
        market.RegisterSale("Porter Ale", 20f);
        Assert.True(market.IsSaturated("Porter Ale"));

        // Advance 3 days — saturation should clear
        market.AdvanceDay();
        market.AdvanceDay();
        market.AdvanceDay();

        Assert.False(market.IsSaturated("Porter Ale"),
            $"Market should no longer be saturated after 3 days. Days remaining: {market.SaturationDaysRemaining("Porter Ale")}");
    }
}
