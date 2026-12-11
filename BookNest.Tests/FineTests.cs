using System.Security.Cryptography;
using System.Text;
using BookNest.Api;
using Xunit;

namespace BookNest.Tests;

public sealed class FineTests
{
    [Theory]
    [InlineData(0, 0, 0, 0)]
    [InlineData(0, 4, 0, 0)]
    [InlineData(0, 5, 0, 100)]
    [InlineData(0, 8, 0, 100)]
    [InlineData(1, 0, 15, 0)]
    [InlineData(5, 5, 75, 0)]
    [InlineData(10, 20, 150, 0)]
    public void AppliesReturnPolicy(int days, int prior, int expectedFine, int expectedCredit)
    {
        Assert.Equal(((decimal)expectedFine, (decimal)expectedCredit), new FineService().Calculate(days, prior));
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    public void RejectsNegativeInputs(int days, int prior)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FineService().Calculate(days, prior));
    }

    [Fact]
    public void VerifiesRazorpayHmacSignature()
    {
        const string orderId = "order_BookNest123";
        const string paymentId = "pay_BookNest456";
        const string secret = "test_secret_key";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var valid = Convert.ToHexStringLower(hmac.ComputeHash(Encoding.UTF8.GetBytes($"{orderId}|{paymentId}")));

        Assert.True(RazorpayPayments.VerifySignature(orderId, paymentId, valid, secret));
        Assert.True(RazorpayPayments.VerifySignature(orderId, paymentId, valid.ToUpperInvariant(), secret));
        Assert.False(RazorpayPayments.VerifySignature(orderId, paymentId, "0" + valid[1..], secret));
        Assert.False(RazorpayPayments.VerifySignature(orderId, "pay_tampered", valid, secret));
        Assert.False(RazorpayPayments.VerifySignature(orderId, paymentId, "", secret));
    }
}
