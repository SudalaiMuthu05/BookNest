using System.ComponentModel.DataAnnotations;

namespace BookNest.Contracts;

public record Login([Required, StringLength(100)] string Username, [Required, StringLength(128)] string Password);
public record SessionInfo(string Token, string UserId, string Username, string Role, DateTimeOffset ExpiresAt);
public record MemberInput(
    [Required, StringLength(100)] string Username,
    [StringLength(128, MinimumLength = 10)] string? Password,
    [Required, StringLength(120)] string Name,
    [Required, StringLength(50)] string Code,
    [Required, StringLength(100)] string Department,
    [Required, StringLength(100)] string AcademicYearOrDesignation,
    [EmailAddress, StringLength(150)] string? Email,
    [RegularExpression(@"^\+[1-9][0-9]{7,14}$")] string? Phone,
    [StringLength(30)] string? Section);
public record BookInput(
    [Required, StringLength(30)] string Isbn,
    [Required, StringLength(180)] string Title,
    [Required, StringLength(120)] string Author,
    [Required, StringLength(100)] string Category,
    [Required, StringLength(100)] string Department,
    [StringLength(2000)] string? Description,
    [Range(typeof(decimal), "0.01", "99999999")] decimal Price,
    [Range(0, 100000)] int TotalCopies);
public record BookDto(int Id, string Isbn, string Title, string Author, string Category, string Department,
    string? Description, decimal Price, int TotalCopies, int AvailableCopies, DateTimeOffset AddedAt, bool IsActive);
public record MemberDto(int Id, string UserId, string Username, string Name, string Code, string Department,
    string AcademicYearOrDesignation, string? Email, string? Phone, string? Section, bool IsActive,
    int ActiveBorrowings, int TotalBorrowed, int TotalReturned, int OnTimeReturns, decimal TotalFine, decimal WalletBalance,
    decimal PaidFine = 0);
public record LoanDto(int Id, string UserId, string Borrower, int BookId, string Title, DateOnly BorrowDate,
    DateOnly DueDate, DateOnly? ReturnDate, int OverdueDays, decimal Fine, decimal Credit, string? Classification);
public record RequestDto(int Id, string UserId, string Borrower, string Title, string Status,
    DateTimeOffset RequestedAt, int? TransactionId, string? RejectionReason);
public record StatusInput(bool IsActive);
public record BorrowInput([Range(1,int.MaxValue)] int BookId);
public record ReturnInput([Range(1,int.MaxValue)] int TransactionId);
public record RejectInput([Required, StringLength(300)] string Reason);
public record Recommendation(BookDto Book, string Reason);
public record RecommendationResult(string Source, IReadOnlyList<Recommendation> Items);
public record Page<T>(IReadOnlyList<T> Items, int PageNumber, int Total);
public record Metric(string Label, decimal Value);
public record Dashboard(IReadOnlyList<Metric> Metrics, IReadOnlyList<LoanDto> Loans, IReadOnlyList<BookDto> NewArrivals,
    MemberDto? Profile, IReadOnlyDictionary<string, Metric[]> Charts);
public record Defaulter(int TransactionId, string UserId, string Name, string Role, string Code, string Department,
    string Title, DateOnly BorrowDate, DateOnly DueDate, int OverdueDays, decimal EstimatedFine);
public record NotificationDto(Guid EventId, int TransactionId, string Type, string Status, int Attempts,
    DateTimeOffset CreatedAt, DateTimeOffset? SentAt, string? ProviderId,
    string? EmailStatus = null, DateTimeOffset? EmailSentAt = null);
public record LibraryEvent(Guid EventId, string EventType, int TransactionId, string UserId, string UserRole,
    int BookId, string BookTitle, DateOnly BorrowDate, DateOnly DueDate, DateOnly? ReturnDate, int OverdueDays,
    decimal FineAmount, decimal LoyaltyCredit, decimal WalletBalance, string? Classification, DateTimeOffset OccurredAt);
public record CreateFineOrderInput([Range(typeof(decimal), "1.00", "99999999")] decimal? Amount);
public record RazorpayOrderDto(int PaymentId, string OrderId, long AmountPaise, decimal Amount, string Currency,
    string KeyId, string MemberName, string? Email, string? Phone, string Description);
public record VerifyRazorpayPaymentInput(
    [Required, StringLength(64)] string RazorpayOrderId,
    [Required, StringLength(64)] string RazorpayPaymentId,
    [Required, StringLength(128)] string RazorpaySignature);
public record FailRazorpayPaymentInput(
    [Required, StringLength(64)] string RazorpayOrderId,
    [StringLength(64)] string? RazorpayPaymentId,
    [StringLength(300)] string? Reason);
public record FinePaymentDto(int Id, string UserId, string Borrower, string OrderId, string? PaymentId,
    decimal Amount, string Currency, string Status, string Receipt, DateTimeOffset CreatedAt, DateTimeOffset? PaidAt,
    string? FailureReason = null, string? EmailStatus = null, DateTimeOffset? EmailSentAt = null);
