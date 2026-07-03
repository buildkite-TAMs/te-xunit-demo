using Calc;
using Xunit;

namespace Calculator.Tests;

public class CalculatorTests
{
    private readonly Calc.Calculator _calc = new();

    [Fact]
    public void Add_ReturnsSum()
    {
        Assert.Equal(5, _calc.Add(2, 3));
    }

    [Fact]
    public void Subtract_ReturnsDifference()
    {
        Assert.Equal(1, _calc.Subtract(4, 3));
    }

    [Fact]
    public void Multiply_ReturnsProduct()
    {
        Assert.Equal(12, _calc.Multiply(3, 4));
    }

    [Fact]
    public void Divide_ReturnsQuotient()
    {
        Assert.Equal(4, _calc.Divide(12, 3));
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(-2, 3, 1)]
    [InlineData(100, 200, 300)]
    public void Add_HandlesVariousInputs(int a, int b, int expected)
    {
        Assert.Equal(expected, _calc.Add(a, b));
    }

    [Fact]
    public void Divide_ByZero_Throws()
    {
        Assert.Throws<DivideByZeroException>(() => _calc.Divide(1, 0));
    }
}
