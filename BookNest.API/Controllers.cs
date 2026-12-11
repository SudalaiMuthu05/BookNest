using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using BookNest.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;

namespace BookNest.Api;

[ApiController, Route("api/auth")]
public sealed class AuthController(UserManager<User> users, SignInManager<User> signIn, SymmetricSecurityKey key) : ControllerBase
{
    [HttpPost("login"), EnableRateLimiting("login")]
    public async Task<ActionResult<SessionInfo>> Login([FromBody] Login input)
    {
        var user = await users.FindByNameAsync(input.Username.Trim());
        if (user is null || !user.IsActive || !(await signIn.CheckPasswordSignInAsync(user, input.Password, true)).Succeeded)
            return Problem(statusCode: 401, detail: "The username or password was not accepted.");
        var roles = await users.GetRolesAsync(user);
        if (roles.Count != 1 || roles[0] is not ("Admin" or "Teacher" or "Student"))
            return Problem(statusCode: 403, detail: "Account role is invalid.");
        var expires = DateTimeOffset.UtcNow.AddHours(2);
        var token = new JwtSecurityToken("BookNest.API", "BookNest",
            [new("sub", user.Id), new("name", user.UserName!), new("role", roles[0]), new("stamp", user.SecurityStamp!)],
            expires: expires.UtcDateTime, signingCredentials: new(key, SecurityAlgorithms.HmacSha256));
        return new SessionInfo(new JwtSecurityTokenHandler().WriteToken(token), user.Id, user.UserName!, roles[0], expires);
    }

    [Authorize, HttpGet("me")]
    public object Me() => new { UserId = User.Id(), Username = User.Identity!.Name, Role = User.Role() };
}

[ApiController, Authorize(Roles = "Admin"), Route("api/admin")]
public sealed class AdminController(Members members, LibraryQueries queries) : ControllerBase
{
    [HttpGet("dashboard")]
    public Task<Dashboard> Dashboard(CancellationToken ct) => queries.Dashboard(null, ct);
    [HttpGet("students")]
    public Task<MemberDto[]> Students(string? q, CancellationToken ct) => members.List("Student", q, ct);
    [HttpGet("teachers")]
    public Task<MemberDto[]> Teachers(string? q, CancellationToken ct) => members.List("Teacher", q, ct);
    [HttpPost("students")]
    public async Task<IActionResult> CreateStudent([FromBody] MemberInput input, CancellationToken ct)
        => StatusCode(201, await members.Save("Student", null, input, ct));
    [HttpPost("teachers")]
    public async Task<IActionResult> CreateTeacher([FromBody] MemberInput input, CancellationToken ct)
        => StatusCode(201, await members.Save("Teacher", null, input, ct));
    [HttpPut("students/{id:int}")]
    public Task<MemberDto> UpdateStudent(int id, [FromBody] MemberInput input, CancellationToken ct) => members.Save("Student", id, input, ct);
    [HttpPut("teachers/{id:int}")]
    public Task<MemberDto> UpdateTeacher(int id, [FromBody] MemberInput input, CancellationToken ct) => members.Save("Teacher", id, input, ct);
    [HttpPatch("students/{id:int}/status")]
    public async Task<IActionResult> StudentStatus(int id, [FromBody] StatusInput input, CancellationToken ct)
    { await members.SetStatus("Student", id, input.IsActive, ct); return NoContent(); }
    [HttpPatch("teachers/{id:int}/status")]
    public async Task<IActionResult> TeacherStatus(int id, [FromBody] StatusInput input, CancellationToken ct)
    { await members.SetStatus("Teacher", id, input.IsActive, ct); return NoContent(); }
    [HttpGet("transactions")]
    public Task<LoanDto[]> Transactions(string? userId, CancellationToken ct) => queries.Loans(userId, null, ct);
    [HttpGet("notifications")]
    public Task<NotificationDto[]> Notifications(CancellationToken ct) => queries.Notifications(null, ct);
    [HttpGet("payments")]
    public Task<FinePaymentDto[]> Payments(CancellationToken ct) => queries.FinePayments(null, ct);
}

[ApiController, Authorize(Roles = "Teacher,Student"), Route("api/{role:regex(^students$|^teachers$)}/me")]
public sealed class MemberController(Database db, LibraryQueries queries) : ControllerBase
{
    private void MatchRole(string role)
    {
        if (!string.Equals(role, User.Role() + "s", StringComparison.OrdinalIgnoreCase))
            throw new LibraryException(403, "This dashboard belongs to another role.");
    }

    [HttpGet, HttpGet("wallet")]
    public async Task<MemberDto> Profile(string role, CancellationToken ct)
    { MatchRole(role); return (await db.Profile(User.Id(), ct)).ToDto(); }
    [HttpGet("dashboard")]
    public Task<Dashboard> Dashboard(string role, CancellationToken ct)
    { MatchRole(role); return queries.Dashboard(User.Id(), ct); }
    [HttpGet("history")]
    public Task<LoanDto[]> History(string role, CancellationToken ct)
    { MatchRole(role); return queries.Loans(User.Id(), null, ct); }
}

[ApiController, Authorize, Route("api/books")]
public sealed class BooksController(Catalogue catalogue) : ControllerBase
{
    [HttpGet]
    public Task<Page<BookDto>> Search(string? q, string? category, string? department, bool available = false,
        string? sort = null, int page = 1, CancellationToken ct = default)
        => catalogue.Search(User.IsInRole("Admin"), q, category, department, available, sort, page, ct);
    [HttpGet("{id:int}")]
    public async Task<BookDto> Details(int id, CancellationToken ct) => (await catalogue.Find(id, User.IsInRole("Admin"), ct)).ToDto();
    [HttpGet("new-arrivals")]
    public Task<BookDto[]> Arrivals(CancellationToken ct) => catalogue.Arrivals(ct);
    [HttpPost, Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([FromBody] BookInput input, CancellationToken ct)
    {
        var book = await catalogue.Save(null, input, ct);
        return CreatedAtAction(nameof(Details), new { id = book.Id }, book);
    }
    [HttpPut("{id:int}"), Authorize(Roles = "Admin")]
    public Task<BookDto> Update(int id, [FromBody] BookInput input, CancellationToken ct) => catalogue.Save(id, input, ct);
    [HttpPatch("{id:int}/status"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Status(int id, [FromBody] StatusInput input, CancellationToken ct)
    { await catalogue.SetStatus(id, input.IsActive, ct); return NoContent(); }
}

[ApiController, Authorize, Route("api/borrow")]
public sealed class BorrowController(Circulation circulation, LibraryQueries queries) : ControllerBase
{
    [HttpPost("requests"), Authorize(Roles = "Teacher,Student")]
    public async Task<IActionResult> Create([FromBody] BorrowInput input, CancellationToken ct)
        => StatusCode(201, new { Id = await circulation.RequestBook(User.Id(), input.BookId, ct) });
    [HttpGet("requests/me"), Authorize(Roles = "Teacher,Student")]
    public Task<RequestDto[]> Own(CancellationToken ct) => queries.BorrowRequests(User.Id(), ct);
    [HttpGet("active/me"), Authorize(Roles = "Teacher,Student")]
    public Task<LoanDto[]> Active(CancellationToken ct) => queries.Loans(User.Id(), "active", ct);
    [HttpGet("requests"), Authorize(Roles = "Admin")]
    public Task<RequestDto[]> All(CancellationToken ct) => queries.BorrowRequests(null, ct);
    [HttpPost("requests/{id:int}/approve"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Approve(int id, CancellationToken ct)
    { await circulation.ReviewBorrow(User.Id(), id, null, ct); return NoContent(); }
    [HttpPost("requests/{id:int}/reject"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Reject(int id, [FromBody] RejectInput input, CancellationToken ct)
    { await circulation.ReviewBorrow(User.Id(), id, input.Reason, ct); return NoContent(); }
}

[ApiController, Authorize, Route("api/returns")]
public sealed class ReturnsController(Circulation circulation, LibraryQueries queries) : ControllerBase
{
    [HttpPost("requests"), Authorize(Roles = "Teacher,Student")]
    public async Task<IActionResult> Create([FromBody] ReturnInput input, CancellationToken ct)
        => StatusCode(201, new { Id = await circulation.RequestReturn(User.Id(), input.TransactionId, ct) });
    [HttpGet("requests/me"), Authorize(Roles = "Teacher,Student")]
    public Task<RequestDto[]> Own(CancellationToken ct) => queries.ReturnRequests(User.Id(), ct);
    [HttpGet("history/me"), Authorize(Roles = "Teacher,Student")]
    public Task<LoanDto[]> History(CancellationToken ct) => queries.Loans(User.Id(), "returned", ct);
    [HttpGet("requests"), Authorize(Roles = "Admin")]
    public Task<RequestDto[]> All(CancellationToken ct) => queries.ReturnRequests(null, ct);
    [HttpPost("requests/{id:int}/confirm"), Authorize(Roles = "Admin")]
    public async Task<IActionResult> Confirm(int id, CancellationToken ct)
    { await circulation.ConfirmReturn(User.Id(), id, ct); return NoContent(); }
}

[ApiController, Authorize(Roles = "Teacher,Student"), Route("api/recommendations")]
public sealed class RecommendationsController(Recommendations recommendations, LibraryQueries queries, Catalogue catalogue) : ControllerBase
{
    [HttpGet("me")]
    public Task<RecommendationResult> Get(CancellationToken ct) => recommendations.Get(User.Id(), ct);
    [HttpGet("recently-borrowed")]
    public async Task<LoanDto[]> Recent(CancellationToken ct) => (await queries.Loans(User.Id(), null, ct)).Take(5).ToArray();
    [HttpGet("new-arrivals")]
    public Task<BookDto[]> Arrivals(CancellationToken ct) => catalogue.Arrivals(ct);
}

[ApiController, Authorize(Roles = "Admin"), Route("api/reports")]
public sealed class ReportsController(ReportService reports, LibraryQueries queries) : ControllerBase
{
    [HttpGet("defaulters")]
    public Task<Defaulter[]> Defaulters(string? role, string? department, string? userId, DateOnly? from, DateOnly? to, CancellationToken ct)
        => reports.Defaulters(role, department, userId, from, to, ct);
    [HttpGet("fines")]
    public Task<LoanDto[]> Fines(CancellationToken ct) => queries.Loans(null, "fines", ct);
    [HttpGet("loyalty")]
    public Task<LoanDto[]> Loyalty(CancellationToken ct) => queries.Loans(null, "loyalty", ct);
}

[ApiController, Authorize(Roles = "Teacher,Student"), Route("api/notifications")]
public sealed class NotificationsController(LibraryQueries queries) : ControllerBase
{
    [HttpGet("me")]
    public Task<NotificationDto[]> Get(CancellationToken ct) => queries.Notifications(User.Id(), ct);
}

[ApiController, Authorize(Roles = "Teacher,Student"), Route("api/payments")]
public sealed class PaymentsController(RazorpayPayments payments, LibraryQueries queries) : ControllerBase
{
    [HttpGet("me")]
    public Task<FinePaymentDto[]> Mine(CancellationToken ct) => queries.FinePayments(User.Id(), ct);
    [HttpPost("razorpay/order")]
    public Task<RazorpayOrderDto> CreateOrder([FromBody] CreateFineOrderInput? input, CancellationToken ct)
        => payments.CreateOrder(User.Id(), input?.Amount, ct);
    [HttpPost("razorpay/verify")]
    public Task<FinePaymentDto> Verify([FromBody] VerifyRazorpayPaymentInput input, CancellationToken ct)
        => payments.VerifyPayment(User.Id(), input, ct);
    [HttpPost("razorpay/fail")]
    public Task<FinePaymentDto> Fail([FromBody] FailRazorpayPaymentInput input, CancellationToken ct)
        => payments.MarkFailed(User.Id(), input, ct);
}
