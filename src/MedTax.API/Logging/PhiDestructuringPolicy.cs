using Serilog.Core;
using Serilog.Events;

namespace MedTax.API.Logging;

public sealed class PhiDestructuringPolicy : IDestructuringPolicy
{
    public bool TryDestructure(object value, ILogEventPropertyValueFactory propertyValueFactory, out LogEventPropertyValue result)
    {
        if (value is string s && s.Length == 13 && s.All(char.IsDigit))
        {
            result = new ScalarValue(MaskCnic(s));
            return true;
        }
        result = null!;
        return false;
    }

    private static string MaskCnic(string cnic) =>
        cnic.Length < 5 ? "*****" : $"{cnic[..5]}*******";
}