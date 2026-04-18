using BreweryGame.Systems;

namespace BreweryGame.Tests.Systems;

public class ContractSystemTests
{
    private static Contract MakeContract(string id, string style = "IPA", float liters = 10f, int deadlineDays = 5, float reward = 100f, float penalty = 10f)
        => new Contract(id, style, liters, deadlineDays, reward, penalty);

    [Fact]
    public void AcceptContract_AddsToActive()
    {
        var inventory = new InventoryManager();
        var economy = new EconomyManager();
        var contracts = new ContractSystem(economy, inventory);

        var contract = MakeContract("c1");
        contracts.RefreshAvailable(new[] { contract });

        bool accepted = contracts.AcceptContract("c1");

        Assert.True(accepted);
        Assert.Single(contracts.Active);
        Assert.Empty(contracts.Available);
    }

    [Fact]
    public void FulfillContract_DeductsInventory()
    {
        var inventory = new InventoryManager();
        var economy = new EconomyManager();
        var contracts = new ContractSystem(economy, inventory);

        inventory.AddFinishedBeer("IPA", 20f);
        contracts.RefreshAvailable(new[] { MakeContract("c1", "IPA", 10f, 5, 100f, 10f) });
        contracts.AcceptContract("c1");

        bool fulfilled = contracts.FulfillContract("c1");

        Assert.True(fulfilled);
        Assert.Equal(10f, inventory.GetFinishedBeer("IPA"));
        // Starting wallet is 250, reward is 100 + early bonus
        Assert.True(economy.Wallet > 350f);
    }

    [Fact]
    public void FulfillEarly_AppliesBonus()
    {
        var inventory = new InventoryManager();
        var economy = new EconomyManager(startingWallet: 0f);
        var contracts = new ContractSystem(economy, inventory);

        inventory.AddFinishedBeer("Porter", 10f);
        // deadline = 5, daysElapsed = 0 → full early bonus
        contracts.RefreshAvailable(new[] { MakeContract("c1", "Porter", 10f, 5, 100f, 10f) });
        contracts.AcceptContract("c1");

        contracts.FulfillContract("c1");

        // earlyBonus = 100 * (5/5) * 0.3 = 30, total = 130
        Assert.True(economy.Wallet > 100f);
    }

    [Fact]
    public void ExpiredContract_PenalizesReputation()
    {
        var inventory = new InventoryManager();
        var economy = new EconomyManager(startingReputation: 50f);
        var contracts = new ContractSystem(economy, inventory);

        bool failedFired = false;
        contracts.OnContractFailed += _ => failedFired = true;

        contracts.RefreshAvailable(new[] { MakeContract("c1", "IPA", 10f, 3, 100f, 15f) });
        contracts.AcceptContract("c1");

        // Advance past deadline
        contracts.AdvanceDay();
        contracts.AdvanceDay();
        contracts.AdvanceDay();

        Assert.True(failedFired);
        Assert.Equal(35f, economy.Reputation, precision: 1); // 50 - 15
    }

    [Fact]
    public void MaxActiveContracts_RejectsThird()
    {
        var inventory = new InventoryManager();
        var economy = new EconomyManager();
        var contracts = new ContractSystem(economy, inventory);

        contracts.RefreshAvailable(new[]
        {
            MakeContract("c1"),
            MakeContract("c2"),
            MakeContract("c3")
        });

        contracts.AcceptContract("c1");
        contracts.AcceptContract("c2");
        bool result = contracts.AcceptContract("c3");

        Assert.False(result);
        Assert.Equal(2, contracts.Active.Count);
    }
}
