using System;

namespace FinCore365.Plugins.Domain
{
    public sealed class Entitlement
    {
        public Entitlement(decimal gross, decimal tax)
        {
            Gross = gross;
            Tax = tax;
        }

        public decimal Gross { get; }
        public decimal Tax { get; }
        public decimal Net => Gross - Tax;
    }

    /// <summary>
    /// Cash dividend maths: gross = units x rate per unit, tax = gross x withholding %, net = gross - tax.
    /// Amounts are rounded to 2 decimal places, half away from zero, at each step so that
    /// gross - tax = net exactly on every statement.
    /// </summary>
    public static class EntitlementCalculator
    {
        public static Entitlement Calculate(decimal units, decimal ratePerUnit, decimal withholdingTaxPercent)
        {
            if (units <= 0) throw new ArgumentOutOfRangeException(nameof(units), "Units must be above zero.");
            if (ratePerUnit <= 0) throw new ArgumentOutOfRangeException(nameof(ratePerUnit), "Rate must be above zero.");
            if (withholdingTaxPercent < 0 || withholdingTaxPercent > 100)
            {
                throw new ArgumentOutOfRangeException(nameof(withholdingTaxPercent), "Tax must be between 0 and 100%.");
            }

            var gross = Round(units * ratePerUnit);
            var tax = Round(gross * withholdingTaxPercent / 100m);
            return new Entitlement(gross, tax);
        }

        private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
    }
}
