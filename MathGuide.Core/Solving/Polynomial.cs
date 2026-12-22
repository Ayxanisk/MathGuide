using System.Text;

namespace MathGuide.Solving;

/// <summary>A polynomial in x with exact coefficients; index i holds the coefficient of x^i.</summary>
internal sealed class Polynomial
{
    private const int MaxDegree = 20;
    private readonly Rational[] _coefficients;

    public Polynomial(params Rational[] coefficients)
    {
        var length = coefficients.Length;
        while (length > 0 && coefficients[length - 1].IsZero)
            length--;
        if (length - 1 > MaxDegree)
            throw new MathInputException("Solver_TooComplex");
        _coefficients = coefficients[..length];
    }

    public static Polynomial X => new(0, 1);
    public int Degree => Math.Max(_coefficients.Length - 1, 0);
    public bool IsConstant => Degree == 0;
    public Rational this[int power] => power < _coefficients.Length ? _coefficients[power] : Rational.Zero;

    public static Polynomial operator +(Polynomial a, Polynomial b) => Combine(a, b, (x, y) => x + y);
    public static Polynomial operator -(Polynomial a, Polynomial b) => Combine(a, b, (x, y) => x - y);

    public static Polynomial operator *(Polynomial a, Polynomial b)
    {
        var result = new Rational[a.Degree + b.Degree + 1];
        for (var i = 0; i <= a.Degree; i++)
        for (var j = 0; j <= b.Degree; j++)
            result[i + j] += a[i] * b[j];
        return new Polynomial(result);
    }

    public Polynomial DivideBy(Rational divisor) => new(_coefficients.Select(c => c / divisor).ToArray());

    private static Polynomial Combine(Polynomial a, Polynomial b, Func<Rational, Rational, Rational> operation)
    {
        var result = new Rational[Math.Max(a.Degree, b.Degree) + 1];
        for (var i = 0; i < result.Length; i++)
            result[i] = operation(a[i], b[i]);
        return new Polynomial(result);
    }

    public override string ToString()
    {
        if (_coefficients.Length == 0)
            return "0";

        var text = new StringBuilder();
        for (var power = Degree; power >= 0; power--)
        {
            var coefficient = this[power];
            if (coefficient.IsZero)
                continue;

            var absolute = coefficient.Sign < 0 ? -coefficient : coefficient;
            text.Append(text.Length == 0 ? (coefficient.Sign < 0 ? "-" : "") : coefficient.Sign < 0 ? " - " : " + ");
            if (power == 0 || absolute != Rational.One)
            {
                var number = absolute.ToString();
                text.Append(power > 0 && number.Contains('/') ? $"({number})" : number);
            }
            text.Append(power switch { 0 => "", 1 => "x", 2 => "x²", 3 => "x³", _ => $"x^{power}" });
        }
        return text.ToString();
    }
}
