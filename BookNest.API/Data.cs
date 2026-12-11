using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Api;

public sealed class User : IdentityUser
{
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class Admin
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Designation { get; set; } = "Librarian";
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public abstract class Member
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public User User { get; set; } = null!;
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";
    public string Department { get; set; } = "";
    public string AcademicYearOrDesignation { get; set; } = "";
    public string? Section { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public int ActiveBorrowings { get; set; }
    public int TotalBorrowed { get; set; }
    public int TotalReturned { get; set; }
    public int OnTimeReturns { get; set; }
    public decimal TotalFine { get; set; }
    public decimal PaidFine { get; set; }
    public decimal WalletBalance { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public byte[] RowVersion { get; set; } = [];
}

public sealed class Student : Member { }
public sealed class Teacher : Member { }

public sealed class Book
{
    public int Id { get; set; }
    public string Isbn { get; set; } = "";
    public string Title { get; set; } = "";
    public string Author { get; set; } = "";
    public string Category { get; set; } = "";
    public string Department { get; set; } = "";
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int TotalCopies { get; set; }
    public int AvailableCopies { get; set; }
    public DateTimeOffset AddedAt { get; set; } = DateTimeOffset.UtcNow;
    public bool IsActive { get; set; } = true;
    public byte[] RowVersion { get; set; } = [];
}

public sealed class Loan
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public User User { get; set; } = null!;
    public int BookId { get; set; }
    public Book Book { get; set; } = null!;
    public DateOnly BorrowDate { get; set; }
    public DateOnly DueDate { get; set; }
    public DateOnly? ReturnDate { get; set; }
    public int OverdueDays { get; set; }
    public decimal Fine { get; set; }
    public decimal Credit { get; set; }
    public string? Classification { get; set; }
    public int IssuedByAdminId { get; set; }
    public int? ReceivedByAdminId { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
    public byte[] RowVersion { get; set; } = [];
}

public sealed class BorrowRequest
{
    public int Id { get; set; }
    public int BookId { get; set; }
    public Book Book { get; set; } = null!;
    public string UserId { get; set; } = "";
    public User User { get; set; } = null!;
    public DateTimeOffset RequestedAt { get; set; } = DateTimeOffset.UtcNow;
    public string Status { get; set; } = "Pending";
    public string? RejectionReason { get; set; }
    public int? TransactionId { get; set; }
    public Loan? Transaction { get; set; }
    public int? ReviewedByAdminId { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public sealed class ReturnRequest
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public User User { get; set; } = null!;
    public int TransactionId { get; set; }
    public Loan Transaction { get; set; } = null!;
    public DateTimeOffset RequestedAt { get; set; } = DateTimeOffset.UtcNow;
    public string Status { get; set; } = "Pending";
    public int? ReviewedByAdminId { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public sealed class OutboxEvent
{
    public Guid Id { get; set; }
    public int TransactionId { get; set; }
    public string Type { get; set; } = "";
    public string Payload { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? PublishedAt { get; set; }
    public DateTimeOffset NextAttempt { get; set; } = DateTimeOffset.UtcNow;
    public int RetryCount { get; set; }
    public string? LastError { get; set; }
}

public sealed class NotificationLog
{
    public Guid EventId { get; set; }
    public int TransactionId { get; set; }
    public string UserId { get; set; } = "";
    public string Type { get; set; } = "";
    public string Status { get; set; } = "Pending";
    public int Attempts { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? SentAt { get; set; }
    public string? ProviderId { get; set; }
    public string? RecipientSuffix { get; set; }
    public string? Error { get; set; }
    public string? EmailStatus { get; set; }
    public DateTimeOffset? EmailSentAt { get; set; }
}

public sealed class FinePayment
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public User User { get; set; } = null!;
    public string RazorpayOrderId { get; set; } = "";
    public string? RazorpayPaymentId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "INR";
    public string Status { get; set; } = "Created";
    public string Receipt { get; set; } = "";
    public string? FailureReason { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? PaidAt { get; set; }
    public string? EmailStatus { get; set; }
    public DateTimeOffset? EmailSentAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public sealed class Database(DbContextOptions<Database> options) : IdentityDbContext<User>(options)
{
    public DbSet<Admin> Admins => Set<Admin>();
    public DbSet<Teacher> Teachers => Set<Teacher>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<Book> Books => Set<Book>();
    public DbSet<Loan> Transactions => Set<Loan>();
    public DbSet<BorrowRequest> BorrowRequests => Set<BorrowRequest>();
    public DbSet<ReturnRequest> ReturnRequests => Set<ReturnRequest>();
    public DbSet<OutboxEvent> OutboxEvents => Set<OutboxEvent>();
    public DbSet<NotificationLog> NotificationLogs => Set<NotificationLog>();
    public DbSet<FinePayment> FinePayments => Set<FinePayment>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        model.Entity<Member>().UseTpcMappingStrategy();
        model.Entity<Member>().Property(x => x.Code).HasMaxLength(50);
        model.Entity<Member>().Property(x => x.RowVersion).IsRowVersion();
        model.Entity<Member>().Property(x => x.TotalFine).HasPrecision(18, 2);
        model.Entity<Member>().Property(x => x.PaidFine).HasPrecision(18, 2);
        model.Entity<Member>().Property(x => x.WalletBalance).HasPrecision(18, 2);
        model.Entity<Member>().HasOne(x => x.User).WithOne().HasForeignKey<Member>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<Member>().HasIndex(x => x.Code).IsUnique();
        ConfigureMember<Student>("Students");
        ConfigureMember<Teacher>("Teachers");
        model.Entity<Admin>().HasOne<User>().WithOne().HasForeignKey<Admin>(x => x.UserId);
        model.Entity<Book>().ToTable("Books", table => table.HasCheckConstraint("CK_Books_Inventory",
            "Price > 0 AND AvailableCopies >= 0 AND AvailableCopies <= TotalCopies"));
        model.Entity<Book>().Property(x => x.Price).HasPrecision(18, 2);
        model.Entity<Book>().Property(x => x.Isbn).HasMaxLength(30);
        model.Entity<Book>().HasIndex(x => x.Isbn).IsUnique();
        model.Entity<Book>().Property(x => x.RowVersion).IsRowVersion();
        model.Entity<Loan>().ToTable("Transactions", table => table.HasCheckConstraint("CK_Loan_Return",
            "OverdueDays >= 0 AND Fine >= 0 AND Credit >= 0 AND DueDate >= BorrowDate AND (ReturnDate IS NULL OR ReturnDate >= BorrowDate)"));
        model.Entity<Loan>().Property(x => x.RowVersion).IsRowVersion();
        model.Entity<Loan>().Property(x => x.Fine).HasPrecision(18, 2);
        model.Entity<Loan>().Property(x => x.Credit).HasPrecision(18, 2);
        model.Entity<Loan>().HasIndex(x => new { x.UserId, x.BookId }).IsUnique().HasFilter("[ReturnDate] IS NULL");
        model.Entity<Loan>().HasOne<Admin>().WithMany().HasForeignKey(x => x.IssuedByAdminId);
        model.Entity<Loan>().HasOne<Admin>().WithMany().HasForeignKey(x => x.ReceivedByAdminId);
        model.Entity<BorrowRequest>().Property(x => x.RowVersion).IsRowVersion();
        model.Entity<BorrowRequest>().HasIndex(x => new { x.UserId, x.BookId }).IsUnique().HasFilter("[Status] = N'Pending'");
        model.Entity<BorrowRequest>().HasIndex(x => x.TransactionId).IsUnique();
        model.Entity<BorrowRequest>().HasOne<Admin>().WithMany().HasForeignKey(x => x.ReviewedByAdminId);
        model.Entity<ReturnRequest>().Property(x => x.RowVersion).IsRowVersion();
        model.Entity<ReturnRequest>().HasIndex(x => x.TransactionId).IsUnique();
        model.Entity<ReturnRequest>().HasOne<Admin>().WithMany().HasForeignKey(x => x.ReviewedByAdminId);
        model.Entity<OutboxEvent>().HasOne<Loan>().WithMany().HasForeignKey(x => x.TransactionId);
        model.Entity<OutboxEvent>().Property(x => x.Type).HasMaxLength(30);
        model.Entity<OutboxEvent>().HasIndex(x => new { x.TransactionId, x.Type }).IsUnique();
        model.Entity<OutboxEvent>().HasIndex(x => new { x.PublishedAt, x.NextAttempt });
        model.Entity<NotificationLog>().HasKey(x => x.EventId);
        model.Entity<NotificationLog>().Property(x => x.EmailStatus).HasMaxLength(40);
        model.Entity<NotificationLog>().HasOne<OutboxEvent>().WithOne().HasForeignKey<NotificationLog>(x => x.EventId);
        model.Entity<NotificationLog>().HasOne<User>().WithMany().HasForeignKey(x => x.UserId);
        model.Entity<NotificationLog>().HasOne<Loan>().WithMany().HasForeignKey(x => x.TransactionId);
        model.Entity<FinePayment>().ToTable("FinePayments", table => table.HasCheckConstraint("CK_FinePayments_Amount", "Amount > 0"));
        model.Entity<FinePayment>().Property(x => x.Amount).HasPrecision(18, 2);
        model.Entity<FinePayment>().Property(x => x.RazorpayOrderId).HasMaxLength(64);
        model.Entity<FinePayment>().Property(x => x.RazorpayPaymentId).HasMaxLength(64);
        model.Entity<FinePayment>().Property(x => x.Currency).HasMaxLength(10);
        model.Entity<FinePayment>().Property(x => x.Status).HasMaxLength(20);
        model.Entity<FinePayment>().Property(x => x.Receipt).HasMaxLength(50);
        model.Entity<FinePayment>().Property(x => x.FailureReason).HasMaxLength(300);
        model.Entity<FinePayment>().Property(x => x.EmailStatus).HasMaxLength(40);
        model.Entity<FinePayment>().Property(x => x.RowVersion).IsRowVersion();
        model.Entity<FinePayment>().HasIndex(x => x.RazorpayOrderId).IsUnique();
        model.Entity<FinePayment>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        foreach (var foreignKey in model.Model.GetEntityTypes().SelectMany(x => x.GetForeignKeys()))
            foreignKey.DeleteBehavior = DeleteBehavior.Restrict;

        void ConfigureMember<T>(string name) where T : Member =>
            model.Entity<T>().ToTable(name, table => table.HasCheckConstraint($"CK_{name}_Counters",
                "ActiveBorrowings >= 0 AND TotalReturned >= 0 AND TotalBorrowed = ActiveBorrowings + TotalReturned AND OnTimeReturns BETWEEN 0 AND TotalReturned AND TotalFine >= 0 AND PaidFine >= 0 AND PaidFine <= TotalFine AND WalletBalance >= 0"));
    }
}
