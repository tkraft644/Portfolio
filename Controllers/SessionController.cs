using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using Portfolio.Models;
using Portfolio.Models.Settings;

namespace Portfolio.Controllers;

[ApiController]
[Route("api")]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class SessionController(IOptions<AdminSettings> options, IAntiforgery antiforgery) : ControllerBase
{
    private readonly AdminSettings _settings = options.Value;

    [HttpGet("session")]
    public IActionResult Session() =>
        Ok(new
        {
            adminEnabled = _settings.IsAvailable,
            isAdmin = _settings.IsAvailable && User.HasClaim("admin", "true")
        });

    [HttpGet("antiforgery")]
    public IActionResult Antiforgery() => Ok(new { token = antiforgery.GetAndStoreTokens(HttpContext).RequestToken });

    [AllowAnonymous]
    [HttpPost("admin/login")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("admin-login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        if (!_settings.IsAvailable)
        {
            return NotFound();
        }

        if (!FixedTimeEquals(request.Password, _settings.Password))
        {
            ModelState.AddModelError(nameof(request.Password), "Niepoprawne hasło.");
            return ValidationProblem(ModelState);
        }

        var claims = new[]
        {
            new Claim("admin", "true"),
            new Claim(ClaimTypes.Name, "admin")
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties
            {
                IsPersistent = true,
                IssuedUtc = DateTimeOffset.UtcNow
            });

        return NoContent();
    }

    [Authorize(Policy = "AdminOnly")]
    [HttpPost("admin/logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }

    private static bool FixedTimeEquals(string left, string right)
    {
        var leftBytes = Encoding.UTF8.GetBytes(left ?? string.Empty);
        var rightBytes = Encoding.UTF8.GetBytes(right ?? string.Empty);

        return leftBytes.Length == rightBytes.Length &&
               CryptographicOperations.FixedTimeEquals(leftBytes, rightBytes);
    }
}
