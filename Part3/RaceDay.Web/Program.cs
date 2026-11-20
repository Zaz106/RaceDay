using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using RaceDay.Web.Infrastructure;
using RaceDay.Web.Services;

// One culture everywhere so "42.2" posts and parses the same locally and in Docker.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    options.Filters.Add<ApiSessionExpiredFilter>();
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.Name = "RaceDay.Web.Session";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest; // plain HTTP inside Docker, HTTPS if you host it behind TLS
    options.IdleTimeout = TimeSpan.FromMinutes(30);
});

var apiBase = builder.Configuration["Api:BaseUrl"];
if (!Uri.TryCreate(apiBase, UriKind.Absolute, out var apiUri))
    throw new InvalidOperationException("Configure Api:BaseUrl (for example http://localhost:5248).");

builder.Services.AddTransient<ApiSessionHandler>();
builder.Services.AddHttpClient<RaceDayApiClient>(client =>
    {
        client.BaseAddress = apiUri;
        client.Timeout = TimeSpan.FromSeconds(30);
    })
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { UseCookies = false, AllowAutoRedirect = false })
    .AddHttpMessageHandler<ApiSessionHandler>();

var app = builder.Build();

// Friendly error pages in every environment: users never see stack traces or raw error text.
app.UseExceptionHandler("/Home/Error");
app.UseStatusCodePagesWithReExecute("/Home/Status/{0}");

app.UseStaticFiles();
app.Use(async (context, next) =>
{
    // Pages depend on who is signed in, so they must never be served from the browser cache (e.g. via Back after logout).
    context.Response.OnStarting(() =>
    {
        context.Response.Headers.CacheControl = "no-store";
        return Task.CompletedTask;
    });
    await next();
});
app.UseRouting();
app.UseSession();
app.UseAuthorization();

app.MapControllerRoute("areas", "{area:exists}/{controller=Home}/{action=Index}/{id?}");
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");

app.Run();

public partial class Program;
