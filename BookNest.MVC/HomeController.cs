using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using BookNest.Contracts;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

public sealed class ServerTickets : ITicketStore
{
    private readonly ConcurrentDictionary<string, AuthenticationTicket> tickets = new();

    public Task<string> StoreAsync(AuthenticationTicket ticket)
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var expired in tickets.Where(item => item.Value.Properties.ExpiresUtc <= now))
            tickets.TryRemove(expired.Key, out _);
        var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        tickets[key] = ticket;
        return Task.FromResult(key);
    }

    public Task RenewAsync(string key, AuthenticationTicket ticket)
    {
        if (tickets.TryGetValue(key, out var previous)) tickets.TryUpdate(key, ticket, previous);
        return Task.CompletedTask;
    }

    public Task<AuthenticationTicket?> RetrieveAsync(string key) =>
        Task.FromResult(tickets.TryGetValue(key, out var ticket) && ticket.Properties.ExpiresUtc > DateTimeOffset.UtcNow ? ticket : null);

    public Task RemoveAsync(string key)
    {
        tickets.TryRemove(key, out _);
        return Task.CompletedTask;
    }
}

public sealed class ApiClient(HttpClient client)
{
    public Task<HttpResponseMessage> Login(Login input, CancellationToken ct) =>
        client.PostAsJsonAsync("api/auth/login", input, ct);

    public async Task<HttpResponseMessage> Send(string path, string method, string? token, Stream? body, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
        {
            request.Content = new StreamContent(body);
            request.Content.Headers.ContentType = new("application/json");
        }
        return await client.SendAsync(request, ct);
    }
}

[Authorize, ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class HomeController(ApiClient api) : Controller
{
    [HttpGet("/error"), AllowAnonymous]
    public IActionResult Error() => Problem(detail: "BookNest could not complete this request.");

    [HttpGet("/login"), AllowAnonymous]
    public IActionResult Login() => User.Identity?.IsAuthenticated == true ? Redirect("/") : View();

    [HttpPost("/login"), AllowAnonymous, RequestSizeLimit(8192)]
    public async Task<IActionResult> Login(string username, string password, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password) || username.Length > 100 || password.Length > 128)
        {
            ModelState.AddModelError("", "Enter a valid username and password.");
            return View();
        }
        try
        {
            using var response = await api.Login(new Login(username, password), ct);
            if (!response.IsSuccessStatusCode)
            {
                ModelState.AddModelError("", (int)response.StatusCode switch
                {
                    429 => "Too many attempts. Try again shortly.",
                    >= 500 => "The API could not sign you in. Check the API and database.",
                    _ => "The username or password was not accepted."
                });
                return View();
            }
            var account = await response.Content.ReadFromJsonAsync<SessionInfo>(ct);
            if (account is null || account.Role is not ("Admin" or "Student" or "Teacher"))
                return Problem(detail: "The API returned an invalid session.");
            var identity = new ClaimsIdentity(
                [new(ClaimTypes.NameIdentifier, account.UserId), new(ClaimTypes.Name, account.Username),
                    new(ClaimTypes.Role, account.Role)], CookieAuthenticationDefaults.AuthenticationScheme);
            var properties = new AuthenticationProperties { ExpiresUtc = account.ExpiresAt };
            properties.StoreTokens([new AuthenticationToken { Name = "access_token", Value = account.Token }]);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity), properties);
            return Redirect("/");
        }
        catch (Exception ex) when (!ct.IsCancellationRequested && ex is HttpRequestException or TaskCanceledException)
        {
            ModelState.AddModelError("", "The API is unreachable. Start BookNest.API and check the HTTPS certificate.");
            return View();
        }
    }

    [HttpPost("/logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync();
        return Redirect("/login");
    }

    [HttpGet("/")]
    public IActionResult Index() => Redirect(User.IsInRole("Admin") ? "/admin" : User.IsInRole("Teacher") ? "/teacher" : "/student");

    [HttpGet("/admin"), Authorize(Roles = "Admin")]
    public IActionResult Admin() => View("Workspace");

    [HttpGet("/teacher"), Authorize(Roles = "Teacher")]
    public IActionResult Teacher() => View("Workspace");

    [HttpGet("/student"), Authorize(Roles = "Student")]
    public IActionResult Student() => View("Workspace");

    [AcceptVerbs("GET", "POST", "PUT", "PATCH")]
    [Route("/data/{**resource}"), RequestSizeLimit(16384)]
    public async Task<IActionResult> Data(string resource, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(resource) || !Allowed(resource, Request.Method, User.FindFirstValue(ClaimTypes.Role)!)) return StatusCode(403);
        if (!HttpMethods.IsGet(Request.Method) && Request.ContentLength is > 0 &&
            !Request.HasJsonContentType()) return Problem(statusCode: 415, detail: "JSON content is required.");
        var token = await HttpContext.GetTokenAsync("access_token");
        if (token is null) return Unauthorized();
        try
        {
            using var response = await api.Send("api/" + resource + Request.QueryString, Request.Method, token,
                Request.ContentLength is > 0 ? Request.Body : null, ct);
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized) await HttpContext.SignOutAsync();
            if ((int)response.StatusCode == 204) return NoContent();
            if (response.Content.Headers.ContentType?.MediaType is not ("application/json" or "application/problem+json"))
                return Problem(statusCode: response.IsSuccessStatusCode ? 502 : (int)response.StatusCode,
                    detail: "The API did not return JSON.");
            Response.StatusCode = (int)response.StatusCode;
            return Content(await response.Content.ReadAsStringAsync(ct), response.Content.Headers.ContentType!.ToString());
        }
        catch (Exception ex) when (!ct.IsCancellationRequested && ex is HttpRequestException or TaskCanceledException)
        {
            return Problem(statusCode: 502, detail: "BookNest could not reach the API.");
        }
    }

    private static bool Allowed(string path, string method, string role)
    {
        var admin = role == "Admin";
        var group = role == "Student" ? "students" : "teachers";
        if (method == "GET")
        {
            if (Regex.IsMatch(path, @"^books(?:/\d+|/new-arrivals)?\z")) return true;
            return admin
                ? Regex.IsMatch(path, @"^(admin/(dashboard|students|teachers|transactions|notifications|payments)|borrow/requests|returns/requests|reports/(defaulters|fines|loyalty))\z")
                : Regex.IsMatch(path, $@"^({group}/me(?:/dashboard|/history|/wallet)?|borrow/(requests/me|active/me)|returns/(requests/me|history/me)|notifications/me|payments/me|recommendations/(me|recently-borrowed|new-arrivals))\z");
        }
        if (!admin) return method == "POST" && (path is "borrow/requests" or "returns/requests" or "payments/razorpay/order" or "payments/razorpay/verify" or "payments/razorpay/fail");
        return method switch
        {
            "POST" => Regex.IsMatch(path, @"^(books|admin/(students|teachers)|borrow/requests/\d+/(approve|reject)|returns/requests/\d+/confirm)\z"),
            "PUT" => Regex.IsMatch(path, @"^(books|admin/(students|teachers))/\d+\z"),
            "PATCH" => Regex.IsMatch(path, @"^(books|admin/(students|teachers))/\d+/status\z"),
            _ => false
        };
    }
}
