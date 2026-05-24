using System.Globalization;

namespace well_fresh_pharma.Helpers
{
    public static class CurrencyHelper
    {
        public static string ToTaka(decimal amount)
        {
            var culture = new CultureInfo("en-BD");
            return $"Tk {amount.ToString("N2", culture)}";
        }
    }
}