using System.Collections.Generic;
using System.Linq;

namespace BreweryGame.Systems;

public enum IngredientType { Slod, Chmiel, Drozde, Butelki, Dodatki }

public class InventoryManager
{
    private Dictionary<IngredientType, int> ingredients;
    private Dictionary<string, float> wort;  // Brzeczka w stanie przygotowania
    private Dictionary<string, float> finishedBeer;

    public InventoryManager()
    {
        ingredients = new Dictionary<IngredientType, int>();
        wort = new Dictionary<string, float>();
        finishedBeer = new Dictionary<string, float>();

        // Initialize all ingredient types to 0
        foreach (IngredientType type in System.Enum.GetValues(typeof(IngredientType)))
        {
            ingredients[type] = 0;
        }
    }

    public int GetIngredient(IngredientType type)
    {
        return ingredients.ContainsKey(type) ? ingredients[type] : 0;
    }

    public void AddIngredient(IngredientType type, int amount)
    {
        if (!ingredients.ContainsKey(type))
            ingredients[type] = 0;

        ingredients[type] += amount;
    }

    public bool ConsumeIngredient(IngredientType type, int amount)
    {
        if (!ingredients.ContainsKey(type))
            return false;

        if (ingredients[type] < amount)
            return false;

        ingredients[type] -= amount;
        return true;
    }

    public void AddFinishedBeer(string style, float liters)
    {
        if (!finishedBeer.ContainsKey(style))
            finishedBeer[style] = 0;

        finishedBeer[style] += liters;
    }

    public float GetFinishedBeer(string style)
    {
        return finishedBeer.ContainsKey(style) ? finishedBeer[style] : 0f;
    }

    public bool ConsumeFinishedBeer(string style, float liters)
    {
        if (!finishedBeer.ContainsKey(style))
            return false;

        if (finishedBeer[style] < liters)
            return false;

        finishedBeer[style] -= liters;
        return true;
    }

    // Wort (brzeczka) management
    public void AddWort(string style, float liters)
    {
        if (!wort.ContainsKey(style))
            wort[style] = 0;
        wort[style] += liters;
    }

    public float GetWort(string style)
    {
        return wort.ContainsKey(style) ? wort[style] : 0f;
    }

    public bool ConsumeWort(string style, float liters)
    {
        if (!wort.ContainsKey(style))
            return false;

        if (wort[style] < liters)
            return false;

        wort[style] -= liters;
        return true;
    }

    public IReadOnlyDictionary<string, float> AllWort => wort.AsReadOnly();

    public IReadOnlyDictionary<string, float> AllFinishedBeer => finishedBeer.AsReadOnly();
}
