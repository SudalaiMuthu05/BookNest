using BookNest.Contracts;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BookNest.Api;

public static class Seed
{
    private static readonly string[] Departments = ["Information Technology", "Computer Science",
        "Electronics and Communication", "Electrical and Electronics", "Mechanical Engineering", "Civil Engineering"];

    public static async Task Initialize(IServiceProvider services, bool demo)
    {
        var db = services.GetRequiredService<Database>();
        var config = services.GetRequiredService<IConfiguration>();
        await db.Database.MigrateAsync();
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var users = services.GetRequiredService<UserManager<User>>();
        var logger = services.GetRequiredService<ILogger<Database>>();
        await using var tx = await db.Database.BeginTransactionAsync();
        foreach (var role in new[] { "Admin", "Student", "Teacher" })
            if (!await roles.RoleExistsAsync(role)) Members.Check(await roles.CreateAsync(new IdentityRole(role)));
        var adminName = demo ? "admin" : config["Setup:AdminUsername"];
        var password = demo ? "BookNest!2026" : config["Setup:AdminPassword"];
        var admin = await db.Admins.FirstOrDefaultAsync();
        if (admin is null)
        {
            if (string.IsNullOrWhiteSpace(adminName) || string.IsNullOrWhiteSpace(password))
                throw new InvalidOperationException("Set Setup:AdminUsername and Setup:AdminPassword before initializing.");
            var user = new User { UserName = adminName };
            Members.Check(await users.CreateAsync(user, password));
            Members.Check(await users.AddToRoleAsync(user, "Admin"));
            admin = new Admin { UserId = user.Id, Name = "Library Administrator" };
            db.Admins.Add(admin);
            await db.SaveChangesAsync();
        }
        if (demo && !await db.Books.AnyAsync() && !await db.Students.AnyAsync() && !await db.Teachers.AnyAsync())
        {
            var titleData = new string[]
            {
                "C# in Depth|Jon Skeet|Programming", "CLR via C#|Jeffrey Richter|Programming", "Code Complete|Steve McConnell|Software Engineering",
                "Designing Data-Intensive Applications|Martin Kleppmann|Data", "Database System Concepts|Abraham Silberschatz|Data",
                "Computer Networking|James Kurose|Networking", "Introduction to Algorithms|Thomas Cormen|Algorithms",
                "The Algorithm Design Manual|Steven Skiena|Algorithms", "Operating System Concepts|Abraham Silberschatz|Systems",
                "Computer Systems: A Programmer's Perspective|Randal Bryant|Systems", "Artificial Intelligence: A Modern Approach|Stuart Russell|AI",
                "Hands-On Machine Learning|Aurélien Géron|AI", "Deep Learning|Ian Goodfellow|AI",
                "Pattern Recognition and Machine Learning|Christopher Bishop|AI", "Practical Electronics for Inventors|Paul Scherz|Electronics",
                "Microelectronic Circuits|Adel Sedra|Electronics", "Digital Design|M. Morris Mano|Electronics",
                "Signals and Systems|Alan Oppenheim|Electronics", "Electric Machinery Fundamentals|Stephen Chapman|Electrical",
                "Power System Analysis|John Grainger|Electrical", "Modern Control Engineering|Katsuhiko Ogata|Electrical",
                "Engineering Thermodynamics|Yunus Çengel|Mechanical", "Fluid Mechanics|Frank White|Mechanical",
                "Shigley's Mechanical Engineering Design|Richard Budynas|Mechanical", "Manufacturing Engineering and Technology|Serope Kalpakjian|Mechanical",
                "Structural Analysis|Russell Hibbeler|Civil", "Design of Concrete Structures|Arthur Nilson|Civil",
                "Principles of Geotechnical Engineering|Braja Das|Civil", "Transportation Engineering|C. Jotin Khisty|Civil",
                "Engineering Mechanics: Statics|Russell Hibbeler|Civil"
            };
            var books = titleData.Select((raw, i) =>
            {
                var parts = raw.Split('|');
                return new Book { Isbn = $"DEMO-{i + 1:D4}", Title = parts[0], Author = parts[1], Category = parts[2],
                    Department = Departments[Math.Min(5, i / 5)], TotalCopies = 3, AvailableCopies = 3,
                    Price = 480 + i * 35, AddedAt = DateTimeOffset.UtcNow.AddDays(i - 30),
                    Description = $"A reference title in {parts[2]} for the college library." };
            }).ToArray();
            db.Books.AddRange(books);
            var profiles = new List<Member>();
            foreach (var role in new[] { "Student", "Teacher" })
            {
                for (var i = 1; i <= (role == "Student" ? 10 : 5); i++)
                {
                    var username = $"{role.ToLowerInvariant()}{i:D2}";
                    var user = new User { UserName = username };
                    Members.Check(await users.CreateAsync(user, password!));
                    Members.Check(await users.AddToRoleAsync(user, role));
                    Member member = role == "Student" ? new Student() : new Teacher();
                    member.UserId = user.Id;
                    member.Name = $"{(role == "Student" ? "Student" : "Faculty")} Demo {i:D2}";
                    member.Code = $"{role[..1]}{202600 + i}";
                    member.Department = Departments[(i - 1) % Departments.Length];
                    member.AcademicYearOrDesignation = role == "Student" ? $"Year {1 + (i - 1) % 4}" : "Assistant Professor";
                    member.Section = role == "Student" ? "A" : null;
                    db.Add(member);
                    profiles.Add(member);
                }
            }
            await db.SaveChangesAsync();
            var today = services.GetRequiredService<LibraryClock>().Today;
            for (var i = 0; i < 3; i++)
            {
                var member = profiles[i];
                for (var j = 0; j < 4 + i; j++)
                {
                    var due = today.AddDays(-14 - j * 3);
                    var credit = j >= 5 ? 100m : 0m;
                    db.Transactions.Add(new Loan { UserId = member.UserId, Book = books[j], IssuedByAdminId = admin.Id,
                        ReceivedByAdminId = admin.Id, BorrowDate = due.AddDays(-14), DueDate = due,
                        ReturnDate = j % 2 == 0 ? due.AddDays(-1) : due, Classification = j % 2 == 0 ? "Early" : "On time", Credit = credit });
                    member.TotalBorrowed++;
                    member.TotalReturned++;
                    member.OnTimeReturns++;
                    member.WalletBalance += credit;
                }
            }
            var lateMember = profiles[3];
            db.Transactions.Add(new Loan { UserId = lateMember.UserId, Book = books[9], IssuedByAdminId = admin.Id,
                ReceivedByAdminId = admin.Id, BorrowDate = today.AddDays(-35), DueDate = today.AddDays(-21),
                ReturnDate = today.AddDays(-16), Classification = "Late", OverdueDays = 5, Fine = 75 });
            lateMember.TotalBorrowed++;
            lateMember.TotalReturned++;
            lateMember.TotalFine = 75;
            for (var i = 0; i < 2; i++)
            {
                var borrower = profiles[i == 0 ? 1 : 10];
                var book = books[10 + i];
                var loan = new Loan { UserId = borrower.UserId, Book = book, IssuedByAdminId = admin.Id,
                    BorrowDate = today.AddDays(-20), DueDate = today.AddDays(i == 0 ? -6 : 10) };
                db.Transactions.Add(loan);
                borrower.TotalBorrowed++;
                borrower.ActiveBorrowings++;
                book.AvailableCopies--;
                if (i == 1) db.ReturnRequests.Add(new ReturnRequest { Transaction = loan, UserId = borrower.UserId });
            }
            db.BorrowRequests.Add(new BorrowRequest { UserId = profiles[0].UserId, Book = books[12] });
            await db.SaveChangesAsync();
            logger.LogInformation("Development demo catalogue and accounts created.");
        }
        await tx.CommitAsync();
    }
}
