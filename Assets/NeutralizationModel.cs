using System;

/// <summary>Ideal 0.100 M HCl/NaOH titration at 25 C. Volumes are additive.</summary>
public sealed class NeutralizationModel
{
    public const double InitialAcidMl = 25.0;
    public const double ConcentrationM = 0.100;
    public const int MaximumTenthsMl = 750;
    int addedTenthsMl;

    public double AddedBaseMl => addedTenthsMl / 10.0;
    public double TotalVolumeMl => InitialAcidMl + AddedBaseMl;
    public bool AtEquivalence => addedTenthsMl == 250;
    public bool CanAdd(int tenthsMl) => tenthsMl > 0 && tenthsMl <= MaximumTenthsMl - addedTenthsMl;

    public bool TryAdd(int tenthsMl)
    {
        if (!CanAdd(tenthsMl)) return false;
        addedTenthsMl += tenthsMl;
        return true;
    }

    public void Reset() => addedTenthsMl = 0;

    public double PH
    {
        get
        {
            // Charge balance and [H+][OH-] = 1e-14 give a quadratic.
            // Solve for the excess ion to avoid cancellation in basic solutions.
            double excess = ConcentrationM * (InitialAcidMl - AddedBaseMl) / TotalVolumeMl;
            double magnitude = Math.Abs(excess);
            double dominantIon = 0.5 * (magnitude + Math.Sqrt(magnitude * magnitude + 4e-14));
            return excess >= 0 ? -Math.Log10(dominantIon) : 14.0 + Math.Log10(dominantIon);
        }
    }
}
