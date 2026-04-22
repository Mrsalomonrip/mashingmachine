namespace BreweryGame.Systems;

public class EconomyManager
{
    public float Wallet { get; private set; }
    public float Reputation { get; private set; }

    public EconomyManager(float startingWallet = 1_000_000f, float startingReputation = 50f)
    {
        Wallet = startingWallet;
        Reputation = System.Math.Clamp(startingReputation, 0f, 100f);
    }

    public void AddMoney(float amount)
    {
        Wallet += amount;
    }

    public bool SpendMoney(float amount)
    {
        if (Wallet < amount)
            return false;

        Wallet -= amount;
        return true;
    }

    public void ChangeReputation(float delta)
    {
        Reputation = System.Math.Clamp(Reputation + delta, 0f, 100f);
    }
}
