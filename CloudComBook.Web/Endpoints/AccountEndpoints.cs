using System.Net.Http.Json;
using System.Security.Claims;
using CloudComBook.Shared.DTOs.Auth;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace CloudComBook.Web.Services;

public static class AccountEndpoints
{
    public static void MapAccountEndpoints(this WebApplication app)
    {
        app.MapPost("/Account/DoLogin", async (
            HttpContext context,
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration) =>
        {
            var form = await context.Request.ReadFormAsync();
            var login = form["Login"].ToString();
            var password = form["Password"].ToString();
            var returnUrl = form["ReturnUrl"].ToString();

            // лише локальні адреси, щоб не було перенаправлення на сторонній сайт
            if (!IsLocalUrl(returnUrl))
                returnUrl = "/";

            var client = httpClientFactory.CreateClient();
            var apiBase = (configuration["ApiBaseUrl"] ?? "https://localhost:7079")
                .TrimEnd('/') + "/";
            client.BaseAddress = new Uri(apiBase);

            var response = await client.PostAsJsonAsync("api/auth/login",
                new LoginRequest(login, password));

            LoginResponse? result = null;
            if (response.IsSuccessStatusCode)
                result = await response.Content.ReadFromJsonAsync<LoginResponse>();

            if (result == null || !result.Success || string.IsNullOrWhiteSpace(result.Token))
            {
                return Results.Redirect($"/Account/Login?error=1&returnUrl={Uri.EscapeDataString(returnUrl)}");
            }

            // Беремо термін дії cookie напряму з exp у JWT (з запасом 1 хв)
            var tokenExp = JwtHelper.GetExpiration(result.Token);
            var cookieExp = tokenExp.HasValue
                ? tokenExp.Value.AddMinutes(-1)
                : DateTimeOffset.UtcNow.AddHours(8);

            if (cookieExp <= DateTimeOffset.UtcNow)
            {
                return Results.Redirect($"/Account/Login?error=1&returnUrl={Uri.EscapeDataString(returnUrl)}");
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, result.UserId.ToString()),
                new(ClaimTypes.Name, result.FullName ?? ""),
                new("Login", result.Login ?? ""),
                new("ShortName", result.ShortName ?? ""),
                new("AccessToken", result.Token),
                new("CommunityId", result.CommunityId?.ToString() ?? "")
            };

            // супер-адмін має обидві ролі, тож AuthorizeView Roles="admin" працює й для нього
            if (result.Role == "superadmin")
            {
                claims.Add(new Claim(ClaimTypes.Role, "superadmin"));
                claims.Add(new Claim(ClaimTypes.Role, "admin"));
            }
            else
            {
                claims.Add(new Claim(ClaimTypes.Role, result.Role ?? ""));
            }

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await context.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties
                {
                    IsPersistent = true,
                    AllowRefresh = false,
                    ExpiresUtc = cookieExp
                });

            return Results.Redirect(returnUrl);
        });

        app.MapGet("/Account/Logout", async (HttpContext context) =>
        {
            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            context.Response.Cookies.Delete("community_id");
            return Results.Redirect("/Account/Login");
        });

        app.MapGet("/Account/SetCommunity", (HttpContext context, string? id, string? returnUrl) =>
        {
            // Змінювати вибір громади може лише супер-адмін
            if (context.User.IsInRole("superadmin"))
            {
                if (int.TryParse(id, out var communityId) && communityId > 0)
                {
                    context.Response.Cookies.Append(
                        "community_id",
                        communityId.ToString(),
                        new CookieOptions
                        {
                            HttpOnly = true,
                            Secure = true,
                            SameSite = SameSiteMode.Lax,
                            Expires = DateTimeOffset.UtcNow.AddDays(30)
                        });
                }
                else
                {
                    // Порожній id або відсутність id — усі громади
                    context.Response.Cookies.Delete("community_id");
                }
            }

            return Results.Redirect(
                IsLocalUrl(returnUrl) ? returnUrl! : "/");
        }).RequireAuthorization();
    }

    private static bool IsLocalUrl(string? url) =>
        !string.IsNullOrEmpty(url)
        && url[0] == '/'
        && (url.Length == 1 || (url[1] != '/' && url[1] != '\\'));
}