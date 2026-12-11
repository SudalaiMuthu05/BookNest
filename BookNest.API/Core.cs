using System.Data;
using System.Security.Claims;
using BookNest.Contracts;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Data.SqlClient;

namespace BookNest.Api;

public sealed class LibraryException(int status, string message) : Exception(message)
{
    public int Status => status;
    public static LibraryException Missing(string message) => new(404, message);
    public static LibraryException Conflict(string message) => new(409, message);
    public static LibraryException Invalid(string message) => new(400, message);
}

public sealed class ApiErrors(ILogger<ApiErrors> logger, IHostEnvironment environment) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, detail) = exception switch
        {
            LibraryException error => (error.Status, error.Message),
            DbUpdateConcurrencyException => (409, "A record changed. Reload and try again."),
            DbUpdateException { InnerException: SqlException { Number: 2601 or 2627 or 1205 } } =>
                (409, "A record already exists or changed concurrently. Reload and try again."),
            DbUpdateException { InnerException: SqlException { Number: 547 } } =>
                (409, "The operation conflicted with database constraints and was rolled back."),
            _ when exception.GetBaseException() is SqlException { Number: 1205 } =>
                (409, "A concurrent change was detected. Try again."),
            _ => (500, "The operation could not be completed.")
        };
        if (status == 500)
        {
            if (environment.IsDevelopment()) logger.LogError(exception, "Request failed. Trace {TraceId}", context.TraceIdentifier);
            else logger.LogError("Request failed with {ErrorType}. Trace {TraceId}", exception.GetType().Name, context.TraceIdentifier);
        }
        await Results.Problem(statusCode: status, detail: detail).ExecuteAsync(context);
        return true;
    }
}

public sealed class LibraryClock(IConfiguration configuration)
{
    private readonly TimeZoneInfo zone = TimeZoneInfo.FindSystemTimeZoneById(configuration["Library:TimeZone"] ?? "Asia/Kolkata");
    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zone).DateTime);
    public int Limit(string role) => Math.Clamp(configuration.GetValue($"Library:{role}Limit", role == "Teacher" ? 8 : 4), 1, 100);
    public int Days(string role) => Math.Clamp(configuration.GetValue($"Library:{role}Days", role == "Teacher" ? 30 : 14), 1, 365);
}

public interface IFineService
{
    (decimal Fine, decimal Credit) Calculate(int overdueDays, int priorOnTimeReturns);
}

public sealed class FineService : IFineService
{
    private static readonly Func<int, int, (decimal Fine, decimal Credit)> Rule =
        (days, prior) => days > 0 ? (days * 15m, 0m) : (0m, prior >= 5 ? 100m : 0m);

    public (decimal Fine, decimal Credit) Calculate(int overdueDays, int priorOnTimeReturns)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(overdueDays);
        ArgumentOutOfRangeException.ThrowIfNegative(priorOnTimeReturns);
        return Rule(overdueDays, priorOnTimeReturns);
    }
}

public static class Records
{
    public static string Id(this ClaimsPrincipal user) => user.FindFirstValue("sub")!;
    public static string Role(this ClaimsPrincipal user) => user.FindFirstValue("role")!;
    public static BookDto ToDto(this Book book) => new(book.Id, book.Isbn, book.Title, book.Author,
        book.Category, book.Department, book.Description, book.Price, book.TotalCopies, book.AvailableCopies, book.AddedAt, book.IsActive);
    public static MemberDto ToDto(this Member member) => new(member.Id, member.UserId, member.User.UserName!,
        member.Name, member.Code, member.Department, member.AcademicYearOrDesignation, member.Email, member.Phone, member.Section,
        member.IsActive, member.ActiveBorrowings, member.TotalBorrowed, member.TotalReturned, member.OnTimeReturns, member.TotalFine, member.WalletBalance, member.PaidFine);
    public static LoanDto ToDto(this Loan loan, DateOnly today) => new(loan.Id, loan.UserId, loan.User.UserName!,
        loan.BookId, loan.Book.Title, loan.BorrowDate, loan.DueDate, loan.ReturnDate,
        loan.ReturnDate is null ? Math.Max(0, today.DayNumber - loan.DueDate.DayNumber) : loan.OverdueDays,
        loan.Fine, loan.Credit, loan.Classification);
    public static IQueryable<Member> Profiles(this Database db, string role) => role switch
    {
        "Teacher" => db.Teachers,
        "Student" => db.Students,
        _ => throw LibraryException.Invalid("Select Student or Teacher.")
    };
    public static async Task<Member> Profile(this Database db, string id, CancellationToken ct)
    {
        var student = await db.Students.Include(x => x.User).SingleOrDefaultAsync(x => x.UserId == id, ct);
        if (student is not null) return student;
        return await db.Teachers.Include(x => x.User).SingleOrDefaultAsync(x => x.UserId == id, ct)
            ?? throw LibraryException.Missing("Member profile was not found.");
    }
}

public sealed class Circulation(Database db, LibraryClock clock, IFineService fines)
{
    public async Task<int> RequestBook(string userId, int bookId, CancellationToken ct)
    {
        var book = await db.Books.FindAsync([bookId], ct) ?? throw LibraryException.Missing("Book was not found.");
        if (!book.IsActive || book.AvailableCopies == 0) throw LibraryException.Conflict("This book is unavailable.");
        if (await db.Transactions.AnyAsync(x => x.UserId == userId && x.BookId == bookId && x.ReturnDate == null, ct))
            throw LibraryException.Conflict("You already have an active copy.");
        var request = new BorrowRequest { UserId = userId, BookId = bookId };
        db.Add(request);
        await db.SaveChangesAsync(ct);
        return request.Id;
    }

    public async Task<int> RequestReturn(string userId, int loanId, CancellationToken ct)
    {
        var loan = await db.Transactions.SingleOrDefaultAsync(x => x.Id == loanId && x.UserId == userId, ct)
            ?? throw LibraryException.Missing("Borrowing was not found.");
        if (loan.ReturnDate is not null) throw LibraryException.Conflict("This book was already returned.");
        var request = new ReturnRequest { UserId = userId, TransactionId = loanId };
        db.Add(request);
        await db.SaveChangesAsync(ct);
        return request.Id;
    }

    public async Task ReviewBorrow(string adminUserId, int requestId, string? rejection, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var admin = await db.Admins.SingleAsync(x => x.UserId == adminUserId, ct);
        var request = await db.BorrowRequests.Include(x => x.Book).SingleOrDefaultAsync(x => x.Id == requestId, ct)
            ?? throw LibraryException.Missing("Request was not found.");
        if (request.Status != "Pending") throw LibraryException.Conflict("This request was already reviewed.");
        request.ReviewedAt = DateTimeOffset.UtcNow;
        request.ReviewedByAdminId = admin.Id;
        if (rejection is not null)
        {
            request.Status = "Rejected";
            request.RejectionReason = rejection;
        }
        else
        {
            var member = await db.Profile(request.UserId, ct);
            var role = member is Teacher ? "Teacher" : "Student";
            if (!member.IsActive || !member.User.IsActive) throw LibraryException.Conflict("Borrower is inactive.");
            if (member.ActiveBorrowings >= clock.Limit(role)) throw LibraryException.Conflict("Borrowing limit reached.");
            if (!request.Book.IsActive || request.Book.AvailableCopies <= 0) throw LibraryException.Conflict("No copies are available.");
            if (await db.Transactions.AnyAsync(x => x.UserId == request.UserId && x.BookId == request.BookId && x.ReturnDate == null, ct))
                throw LibraryException.Conflict("Borrower already has an active copy.");
            var today = clock.Today;
            var loan = new Loan { UserId = member.UserId, Book = request.Book, BorrowDate = today,
                DueDate = today.AddDays(clock.Days(role)), IssuedByAdminId = admin.Id };
            request.Book.AvailableCopies--;
            member.TotalBorrowed++;
            member.ActiveBorrowings++;
            request.Status = "Approved";
            request.Transaction = loan;
            await db.SaveChangesAsync(ct);
            AddOutbox("BookBorrowed", loan, member);
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task ConfirmReturn(string adminUserId, int requestId, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var admin = await db.Admins.SingleAsync(x => x.UserId == adminUserId, ct);
        var request = await db.ReturnRequests.Include(x => x.Transaction).ThenInclude(x => x.Book)
            .SingleOrDefaultAsync(x => x.Id == requestId, ct) ?? throw LibraryException.Missing("Request was not found.");
        var loan = request.Transaction;
        if (request.Status != "Pending" || loan.ReturnDate is not null) throw LibraryException.Conflict("This return was already processed.");
        var member = await db.Profile(loan.UserId, ct);
        var today = clock.Today;
        if (today < loan.BorrowDate) throw LibraryException.Invalid("Return date precedes the borrowing date.");
        var overdue = Math.Max(0, today.DayNumber - loan.DueDate.DayNumber);
        var result = fines.Calculate(overdue, member.OnTimeReturns);
        await using (var command = db.Database.GetDbConnection().CreateCommand())
        {
            command.Transaction = tx.GetDbTransaction();
            command.CommandText = "SELECT FineAmount, LoyaltyCredit FROM dbo.fn_CalculateReturn(@days, @prior)";
            command.Parameters.Add(new SqlParameter("@days", overdue));
            command.Parameters.Add(new SqlParameter("@prior", member.OnTimeReturns));
            await using var reader = await command.ExecuteReaderAsync(ct);
            if (!await reader.ReadAsync(ct) || (reader.GetDecimal(0), reader.GetDecimal(1)) != result)
                throw new InvalidOperationException("C# and SQL fine rules differ.");
        }
        loan.OverdueDays = overdue;
        loan.Fine = result.Fine;
        loan.Credit = result.Credit;
        loan.Classification = today < loan.DueDate ? "Early" : overdue == 0 ? "On time" : "Late";
        loan.ReturnDate = today;
        loan.ReceivedByAdminId = admin.Id;
        loan.UpdatedAt = DateTimeOffset.UtcNow;
        loan.Book.AvailableCopies++;
        member.ActiveBorrowings--;
        member.TotalReturned++;
        if (overdue == 0) member.OnTimeReturns++;
        member.TotalFine += loan.Fine;
        member.WalletBalance += loan.Credit;
        request.Status = "Confirmed";
        request.ReviewedByAdminId = admin.Id;
        request.ReviewedAt = DateTimeOffset.UtcNow;
        AddOutbox("BookReturned", loan, member);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    private void AddOutbox(string type, Loan loan, Member member)
    {
        var message = new LibraryEvent(Guid.NewGuid(), type, loan.Id, member.UserId, member is Teacher ? "Teacher" : "Student",
            loan.Book.Id, loan.Book.Title, loan.BorrowDate, loan.DueDate, loan.ReturnDate, loan.OverdueDays, loan.Fine,
            loan.Credit, member.WalletBalance, loan.Classification, DateTimeOffset.UtcNow);
        db.OutboxEvents.Add(new OutboxEvent { Id = message.EventId, TransactionId = loan.Id,
            Type = type, Payload = System.Text.Json.JsonSerializer.Serialize(message) });
    }
}
