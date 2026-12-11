using BookNest.Api;
using Microsoft.Data.SqlClient;
using Xunit;

namespace BookNest.Tests;

public sealed class SqlScenarioAttribute : FactAttribute
{
    public SqlScenarioAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("BOOKNEST_TEST_SQL")))
            Skip = "Set BOOKNEST_TEST_SQL to the seeded test database connection string.";
    }
}

public sealed class SqlTests
{
    [SqlScenario]
    public async Task SqlFunctionAndNetCalculationAgree()
    {
        await using var sql = await Open();
        foreach (var (days, prior) in new[] { (0, 4), (0, 5), (1, 9), (5, 0), (10, 20) })
        {
            await using var command = new SqlCommand("SELECT FineAmount, LoyaltyCredit FROM dbo.fn_CalculateReturn(@days,@prior)", sql);
            command.Parameters.Add(new SqlParameter("@days", days));
            command.Parameters.Add(new SqlParameter("@prior", prior));
            await using var reader = await command.ExecuteReaderAsync();
            Assert.True(await reader.ReadAsync());
            Assert.Equal(new FineService().Calculate(days, prior), (reader.GetDecimal(0), reader.GetDecimal(1)));
        }
    }

    [SqlScenario]
    public async Task InvalidBookInventoryIsRejectedByCheckConstraint()
    {
        await using var sql = await Open();
        var bookId = await new SqlCommand("SELECT TOP(1) Id FROM dbo.Books ORDER BY Id", sql).ExecuteScalarAsync();
        Assert.NotNull(bookId);
        await using var tx = (SqlTransaction)await sql.BeginTransactionAsync();
        await using var command = new SqlCommand("UPDATE dbo.Books SET AvailableCopies = -1 WHERE Id = @id", sql, tx);
        command.Parameters.Add(new SqlParameter("@id", bookId));
        var failure = await Assert.ThrowsAsync<SqlException>(() => command.ExecuteNonQueryAsync());
        Assert.Equal(547, failure.Number);
        await tx.RollbackAsync();
    }

    [SqlScenario]
    public async Task PaidFineExceedingTotalFineIsRejectedAndRolledBack()
    {
        await using var sql = await Open();
        var studentId = await new SqlCommand("SELECT TOP(1) Id FROM dbo.Students ORDER BY Id", sql).ExecuteScalarAsync();
        Assert.NotNull(studentId);
        await using var tx = (SqlTransaction)await sql.BeginTransactionAsync();
        await using var command = new SqlCommand("UPDATE dbo.Students SET PaidFine = TotalFine + 1 WHERE Id = @id", sql, tx);
        command.Parameters.Add(new SqlParameter("@id", studentId));
        var failure = await Assert.ThrowsAsync<SqlException>(() => command.ExecuteNonQueryAsync());
        Assert.Equal(547, failure.Number);
        await tx.RollbackAsync();
    }

    private static async Task<SqlConnection> Open()
    {
        var sql = new SqlConnection(Environment.GetEnvironmentVariable("BOOKNEST_TEST_SQL"));
        await sql.OpenAsync();
        return sql;
    }
}
