using System.Numerics;

namespace MathGuide.Solving;

/// <summary>Recursive-descent parser for + - * / ^, brackets, x and implicit multiplication.</summary>
internal sealed class ExpressionParser
{
    private const int MaxExponent = 50;
    private const long MaxBits = 4096;

    private readonly string _text;
    private int _position;

    private ExpressionParser(string text) => _text = text;

    /// <summary>Every operation between two numbers, in the order it is carried out.</summary>
    public List<string> Steps { get; } = [];

    public static Polynomial Parse(string text) => Parse(text, out _);

    public static Polynomial Parse(string text, out List<string> steps)
    {
        if (text.Length == 0)
            throw new MathInputException("Solver_Empty");
        var parser = new ExpressionParser(text);
        var result = parser.ParseSum();
        if (parser._position != text.Length)
            throw new MathInputException(text[parser._position] is '(' or ')' ? "Solver_Brackets" : "Solver_Syntax");
        steps = parser.Steps;
        return result;
    }

    private Polynomial ParseSum()
    {
        var result = ParseProduct();
        while (true)
        {
            if (TryRead('+'))
                result = Record(result, '+', ParseProduct(), (a, b) => a + b);
            else if (TryRead('-'))
                result = Record(result, '-', ParseProduct(), (a, b) => a - b);
            else
                return result;
        }
    }

    private Polynomial ParseProduct()
    {
        var result = ParseSigned();
        while (true)
        {
            if (TryRead('*'))
                result = Record(result, '·', ParseSigned(), (a, b) => a * b);
            else if (TryRead('/'))
            {
                var divisor = ParseSigned();
                if (!divisor.IsConstant)
                    throw new MathInputException("Solver_DivideByX");
                if (divisor[0].IsZero)
                    throw new MathInputException("Solver_DivideByZero");
                result = Record(result, ':', divisor, (a, b) => a.DivideBy(b[0]));
            }
            else if (_position < _text.Length && (_text[_position] is '(' or 'x' || char.IsAsciiDigit(_text[_position])))
                result = Record(result, '·', ParseSigned(), (a, b) => a * b);
            else
                return result;
        }
    }

    private Polynomial ParseSigned()
    {
        if (TryRead('+'))
            return ParseSigned();
        if (TryRead('-'))
            return new Polynomial() - ParseSigned();
        return ParsePower();
    }

    private Polynomial ParsePower()
    {
        var value = ParseAtom();
        if (!TryRead('^'))
            return value;

        var start = _position;
        while (_position < _text.Length && char.IsAsciiDigit(_text[_position]))
            _position++;
        if (start == _position)
            throw new MathInputException("Solver_Syntax");
        if (!int.TryParse(_text.AsSpan(start, _position - start), out var power) || power > MaxExponent)
            throw new MathInputException("Solver_TooComplex");
        if (power == 0 && value.IsConstant && value[0].IsZero)
            throw new MathInputException("Solver_ZeroPowerZero");

        var result = new Polynomial(1);
        for (var i = 0; i < power; i++)
            result = Guard(result * value);
        if (value.IsConstant)
            Steps.Add($"{Show(value)}^{power} = {result[0]}");
        return result;
    }

    private Polynomial ParseAtom()
    {
        if (TryRead('('))
        {
            var value = ParseSum();
            if (!TryRead(')'))
                throw new MathInputException("Solver_Brackets");
            return value;
        }
        if (TryRead('x'))
            return Polynomial.X;

        var start = _position;
        while (_position < _text.Length && (char.IsAsciiDigit(_text[_position]) || _text[_position] == '.'))
            _position++;
        if (start == _position || !Rational.TryParse(_text[start.._position], out var number))
            throw new MathInputException("Solver_Syntax");
        return new Polynomial(number);
    }

    private Polynomial Record(Polynomial left, char sign, Polynomial right, Func<Polynomial, Polynomial, Polynomial> operation)
    {
        var result = Guard(operation(left, right));
        if (left.IsConstant && right.IsConstant)
            Steps.Add($"{Show(left)} {sign} {Show(right)} = {result[0]}");
        return result;
    }

    private static string Show(Polynomial value)
    {
        var text = value[0].ToString();
        return value[0].Sign < 0 || text.Contains('/') ? $"({text})" : text;
    }

    private static Polynomial Guard(Polynomial value)
    {
        for (var power = 0; power <= value.Degree; power++)
            if (value[power].Numerator.GetBitLength() > MaxBits || value[power].Denominator.GetBitLength() > MaxBits)
                throw new MathInputException("Solver_TooComplex");
        return value;
    }

    private bool TryRead(char expected)
    {
        if (_position >= _text.Length || _text[_position] != expected)
            return false;
        _position++;
        return true;
    }
}
