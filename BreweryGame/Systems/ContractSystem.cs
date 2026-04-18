using System;
using System.Collections.Generic;

namespace BreweryGame.Systems;

public enum ContractStatus { Available, Active, Completed, Failed }

public class Contract
{
    public string Id { get; }
    public string BeerStyle { get; }
    public float LitersRequired { get; }
    public int DeadlineDays { get; }
    public int DaysElapsed { get; private set; }
    public float RewardMoney { get; }
    public float PenaltyReputation { get; }
    public ContractStatus Status { get; internal set; }

    public Contract(string id, string beerStyle, float liters, int deadlineDays, float reward, float penalty)
    {
        Id = id;
        BeerStyle = beerStyle;
        LitersRequired = liters;
        DeadlineDays = deadlineDays;
        RewardMoney = reward;
        PenaltyReputation = penalty;
        Status = ContractStatus.Available;
    }

    internal void IncrementDaysElapsed()
    {
        DaysElapsed++;
    }
}

public class ContractSystem
{
    private readonly EconomyManager _economyManager;
    private readonly InventoryManager _inventoryManager;

    private readonly List<Contract> _available = new();
    private readonly List<Contract> _active = new();

    public IReadOnlyList<Contract> Available => _available;
    public IReadOnlyList<Contract> Active => _active;

    public event Action<Contract>? OnContractFailed;
    public event Action<Contract>? OnContractCompleted;

    public ContractSystem(EconomyManager economyManager, InventoryManager inventoryManager)
    {
        _economyManager = economyManager;
        _inventoryManager = inventoryManager;
    }

    public bool AcceptContract(string contractId)
    {
        if (_active.Count >= 2)
            return false;

        var contract = _available.Find(c => c.Id == contractId);
        if (contract == null)
            return false;

        _available.Remove(contract);
        contract.Status = ContractStatus.Active;
        _active.Add(contract);
        return true;
    }

    public bool FulfillContract(string contractId)
    {
        var contract = _active.Find(c => c.Id == contractId);
        if (contract == null)
            return false;

        float daysRemaining = contract.DeadlineDays - contract.DaysElapsed;
        float earlyBonus = daysRemaining > 0
            ? contract.RewardMoney * (daysRemaining / contract.DeadlineDays) * 0.3f
            : 0f;
        float totalReward = contract.RewardMoney + earlyBonus;

        if (!_inventoryManager.ConsumeFinishedBeer(contract.BeerStyle, contract.LitersRequired))
            return false;

        _economyManager.AddMoney(totalReward);
        contract.Status = ContractStatus.Completed;
        _active.Remove(contract);
        OnContractCompleted?.Invoke(contract);
        return true;
    }

    public void AdvanceDay()
    {
        // Iterate over a copy since we may remove items
        var snapshot = new List<Contract>(_active);
        foreach (var contract in snapshot)
        {
            contract.IncrementDaysElapsed();
            if (contract.DaysElapsed >= contract.DeadlineDays && contract.Status != ContractStatus.Completed)
            {
                contract.Status = ContractStatus.Failed;
                _active.Remove(contract);
                _economyManager.ChangeReputation(-contract.PenaltyReputation);
                OnContractFailed?.Invoke(contract);
            }
        }
    }

    public void RefreshAvailable(IEnumerable<Contract> newOffers)
    {
        _available.Clear();
        foreach (var offer in newOffers)
        {
            if (_available.Count >= 3)
                break;
            _available.Add(offer);
        }
    }
}
