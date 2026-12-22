using System.Globalization;
using System.Numerics;

namespace MathGuide.Solving;

/// <summary>An exact fraction, so that 0.1 + 0.2 is 0.3 and 1/3 stays 1/3.</summary>
public readonly struct Rational : IEquatable<Rational>, IComparable<Rational>
{
    private readonly BigInteger _denominator;

    public Rational(BigInteger numerator, BigInteger denominator)
    {
        if (denominator.IsZero)
            throw new DivideByZeroException();
        var divisor = BigInteger.GreatestCommonDivisor(numerator, denominator);
        if (denominator.Sign < 0)
            divisor = -divisor;
        Numerator = numerator / divisor;
        _denominator = denominator / divisor;
    }

    public BigInteger Numerator { get; }
    /// <summary>Always positive. A default value is 0/1.</summary>
    public BigInteger Denominator => _denominator.IsZero ? BigInteger.One : _denominator;

    public static Rational Zero => default;
    public static Rational One => new(1, 1);
    public bool IsZero => Numerator.IsZero;
    public bool IsInteger => Denominator.IsOne;
    public int Sign => Numerator.Sign;

    public static implicit operator Rational(int value) => new(value, 1);
    public static Rational operator +(Rational a, Rational b) =>
        new(a.Numerator * b.Denominator + b.Numerator * a.Denominator, a.Denominator * b.Denominator);
    public static Rational operator -(Rational a, Rational b) => a + -b;
    public static Rational operator -(Rational a) => new(-a.Numerator, a.Denominator);
    public static Rational operator *(Rational a, Rational b) =>
        new(a.Numerator * b.Numerator, a.Denominator * b.Denominator);
    public static Rational operator /(Rational a, Rational b) =>
        new(a.Numerator * b.Denominator, a.Denominator * b.Numerator);
    public static bool operator ==(Rational a, Rational b) => a.Equals(b);
    public static bool operator !=(Rational a, Rational b) => !a.Equals(b);

    public double ToDouble()
    {
        if (IsZero)
            return 0;
        // Very large values do not fit in a double on their own, even when their ratio does.
        return BigInteger.Abs(Numerator) < Limit && Denominator < Limit
            ? (double)Numerator / (double)Denominator
            : Sign * Math.Exp(BigInteger.Log(BigInteger.Abs(Numerator)) - BigInteger.Log(Denominator));
    }

    private static readonly BigInteger Limit = BigInteger.Pow(10, 300);

    /// <summary>Reads "12", "-0.5", "0,5" or "3/4".</summary>
    public static bool TryParse(string text, out Rational value)
    {
        value = default;
        var parts = text.Split('/');
        if (parts.Length > 2 || !TryParseDecimal(parts[0], out var numerator))
            return false;
        if (parts.Length == 1)
        {
            value = numerator;
            return true;
        }
        if (!TryParseDecimal(parts[1], out var denominator) || denominator.IsZero)
            return false;
        value = numerator / denominator;
        return true;
    }

    private static bool TryParseDecimal(string text, out Rational value)
    {
        value = default;
        text = text.Trim().Replace(',', '.');
        var negative = text.StartsWith('-');
        if (negative || text.StartsWith('+'))
            text = text[1..];

        var point = text.IndexOf('.');
        var digits = point < 0 ? text : text.Remove(point, 1);
        if (digits.Length is 0 or > 200 || !digits.All(char.IsAsciiDigit) || point == 0 || point == text.Length - 1)
            return false;

        var number = BigInteger.Parse(digits, CultureInfo.InvariantCulture);
        value = new Rational(negative ? -number : number, BigInteger.Pow(10, point < 0 ? 0 : text.Length - point - 1));
        return true;
    }

    /// <summary>An integer, a short decimal ("0,25") or a fraction ("1/3").</summary>
    public override string ToString()
    {
        if (IsInteger)
            return Numerator.ToString(CultureInfo.InvariantCulture);
        for (var places = 1; places <= 6; places++)
        {
            var scaled = this * new Rational(BigInteger.Pow(10, places), 1);
            if (!scaled.IsInteger)
                continue;
            var digits = BigInteger.Abs(scaled.Numerator).ToString(CultureInfo.InvariantCulture).PadLeft(places + 1, '0');
            return $"{(Sign < 0 ? "-" : "")}{digits[..^places]},{digits[^places..]}";
        }
        return $"{Numerator}/{Denominator}";
    }

    /// <summary>Like <see cref="ToString()"/>, with a decimal approximation after a fraction.</summary>
    public string ToDisplay()
    {
        var text = ToString();
        return text.Contains('/') ? $"{text} ≈ {Approximate(ToDouble())}" : text;
    }

    public static string Approximate(double value) =>
        value.ToString("0.####", CultureInfo.InvariantCulture).Replace('.', ',');

    public bool Equals(Rational other) => Numerator == other.Numerator && Denominator == other.Denominator;
    public override bool Equals(object? obj) => obj is Rational other && Equals(other);
    public override int GetHashCode() => HashCode.Combine(Numerator, Denominator);
    public int CompareTo(Rational other) => (Numerator * other.Denominator).CompareTo(other.Numerator * Denominator);
}
