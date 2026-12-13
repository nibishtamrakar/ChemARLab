/// <summary>Stages a dose without changing the mixture, then commits it once after a successful pour.</summary>
public sealed class DoseSelection
{
    public int TenthsMl { get; private set; }
    public double VolumeMl => TenthsMl / 10.0;
    public bool IsPouring { get; private set; }

    public bool CanIncrease(NeutralizationModel model, int amount) => !IsPouring && amount > 0 &&
        amount <= NeutralizationModel.MaximumTenthsMl - TenthsMl && model.CanAdd(TenthsMl + amount);

    public bool TryIncrease(NeutralizationModel model, int amount)
    {
        if (!CanIncrease(model, amount)) return false;
        TenthsMl += amount;
        return true;
    }

    public bool TryBegin(NeutralizationModel model)
    {
        if (IsPouring || !model.CanAdd(TenthsMl)) return false;
        IsPouring = true;
        return true;
    }

    public bool Complete(NeutralizationModel model, bool success)
    {
        if (!IsPouring) return false;
        IsPouring = false;
        if (!success || !model.TryAdd(TenthsMl)) return false;
        TenthsMl = 0;
        return true;
    }

    public void Clear() { if (!IsPouring) TenthsMl = 0; }
    public void Reset() { IsPouring = false; TenthsMl = 0; }
}
