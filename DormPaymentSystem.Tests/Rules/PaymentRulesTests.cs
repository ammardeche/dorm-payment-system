using DormPaymentSystem.Core.Rules;

namespace DormPaymentSystem.Tests;

public class PaymentRulesTests
{
    [Fact]
    // Method_condition_expectedResult
    public void ShouldReminder_NeverReminded_ReturnsTrue()
    {
        // Arrang : prepare the input 
        DateTime? lastSent = null;

        var today = new DateTime(2026, 12, 3);

        // Act : call the real method only one time 

        var result = PaymentRules.ShouldSendReminder(lastSent, today, 7);

        // Assert : say what we expect if it is different the test turns red 

        Assert.True(result);


    }
    // [InlineDate] line is one run (daysAgo , expected )
    // [Theory] = the SAME test , run many times with different data 

    [Theory]
    [InlineData(0, false)]
    [InlineData(2, false)]
    [InlineData(6, false)]
    [InlineData(7, true)]
    [InlineData(30, true)]

    public void ShouldSendReminder_AfterReminder_DependsOnDays(int daysAgo, bool expected)
    {
        // Arrange: build lastSent FROM today, so the difference is always daysAgo
        var today = new DateTime(2026, 12, 3);
        var lastSent = today.AddDays(-daysAgo);

        // Act
        var result = PaymentRules.ShouldSendReminder(lastSent, today, 7);

        // Assert: compare with the value from InlineData
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(0)]    // below the minimum
    [InlineData(3)]    // above the maximum
    public void GetMonthlyRate_InvalidCapacity_Throws(int capacity)
    {
        // Arrange
        decimal singleRate = 1000m;
        decimal doubleRate = 650m;

        // Act + Assert together:
        // the method must throw, so we cannot call it on a normal line
        Assert.Throws<ArgumentOutOfRangeException>(
            () => PaymentRules.GetMonthlyRate(capacity, doubleRate, singleRate));
    }

    [Theory]
    [InlineData(1, 1000)]   // single room → single rate
    [InlineData(2, 650)]    // double room → double rate
    public void GetMonthlyRate_ValidCapacity_ReturnsRightRate(int capacity, decimal expected)
    {
        // Arrange
        decimal singleRate = 1000m;
        decimal doubleRate = 650m;

        // Act
        var result = PaymentRules.GetMonthlyRate(capacity, doubleRate: doubleRate, singleRate: singleRate);

        // Assert
        Assert.Equal(expected, result);
    }
}
