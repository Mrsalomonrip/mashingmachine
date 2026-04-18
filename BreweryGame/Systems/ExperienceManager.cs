namespace BreweryGame.Systems;

public class ExperienceManager
{
    // XP thresholds for levels 1–6
    private static readonly int[] LevelThresholds = { 0, 50, 150, 400, 1000, 2500 };

    public int TotalXp { get; private set; }

    public int Level
    {
        get
        {
            int level = 1;
            for (int i = LevelThresholds.Length - 1; i >= 0; i--)
            {
                if (TotalXp >= LevelThresholds[i])
                {
                    level = i + 1;
                    break;
                }
            }
            return level;
        }
    }

    public string LevelLabel => Level switch
    {
        1 => "Hobbysta",
        2 => "Amator",
        3 => "Półprofesjonalista",
        4 => "Profesjonalista",
        5 => "Ekspert",
        6 => "Mistrz Piwowarstwa",
        _ => "Nieznany"
    };

    public void AddXp(int amount)
    {
        if (amount > 0)
            TotalXp += amount;
    }

    public bool IsEquipmentUnlocked(int xpRequired) => TotalXp >= xpRequired;
}
