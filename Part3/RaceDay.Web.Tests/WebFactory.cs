using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using RaceDay.Web.Models.Api;
using RaceDay.Web.Services;

namespace RaceDay.Web.Tests;

/// <summary>Hosts the real MVC application in memory. Only the outgoing HTTP handler is replaced, so every page, filter and session runs as normal.</summary>
public sealed partial class WebFactory : WebApplicationFactory<Program>
{
    public const string ApiCookie = "RaceDay.Session=jarred-api-session";
    public FakeApi Api { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(services =>
            services.AddHttpClient<RaceDayApiClient>().ConfigurePrimaryHttpMessageHandler(() => Api));
    }

    public static UserDto Jarred(string role) => new(7, "Jarred", "Tester", "jarred@raceday.co.za", role, null, null);

    /// <summary>A browser with its own cookie jar and a valid anti-forgery token, not signed in.</summary>
    public async Task<Visitor> VisitAsync()
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var html = await client.GetStringAsync("/Account/Login");
        var token = TokenPattern().Match(html);
        Assert.True(token.Success, "The login page did not render an anti-forgery token.");
        return new Visitor(client, token.Groups[1].Value);
    }

    /// <summary>Signs Jarred in through the real login form; the fake API answers like the Part 2 API does.</summary>
    public async Task<Visitor> LoginAsAsync(string role)
    {
        Api.On(HttpMethod.Post, "api/auth/login", _ =>
        {
            var response = FakeApi.Reply(HttpStatusCode.OK, Jarred(role));
            response.Headers.TryAddWithoutValidation("Set-Cookie", ApiCookie + "; path=/; httponly");
            return response;
        });
        var visitor = await VisitAsync();
        var login = await visitor.PostAsync("/Account/Login", ("Email", "jarred@raceday.co.za"), ("Password", "JarredPass123!"));
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        return visitor;
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex TokenPattern();
}

public sealed class Visitor(HttpClient client, string token) : IDisposable
{
    public HttpClient Client => client;
    public string Token => token;

    public Task<HttpResponseMessage> GetAsync(string url) => client.GetAsync(url);

    public Task<HttpResponseMessage> PostAsync(string url, params (string Key, string Value)[] fields) =>
        client.PostAsync(url, new FormUrlEncodedContent(fields.Select(f => KeyValuePair.Create(f.Key, f.Value))
            .Append(KeyValuePair.Create("__RequestVerificationToken", token))));

    public void Dispose() => client.Dispose();
}

public record ApiCall(HttpMethod Method, string Host, string Path, string Query, string? Body, string? Cookie);

/// <summary>Stands in for the Part 2 API. Unknown GETs return an empty list and other unknown calls return 204.</summary>
public sealed class FakeApi : HttpMessageHandler
{
    private readonly Dictionary<string, Func<HttpRequestMessage, HttpResponseMessage>> routes = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<ApiCall> calls = [];
    public bool Offline { get; set; }

    public IReadOnlyList<ApiCall> Calls { get { lock (calls) return calls.ToList(); } }

    public void On(HttpMethod method, string path, Func<HttpRequestMessage, HttpResponseMessage> respond) => routes[$"{method} {path}"] = respond;
    public void On(HttpMethod method, string path, HttpStatusCode status, object? body = null) => On(method, path, _ => Reply(status, body));

    public static HttpResponseMessage Reply(HttpStatusCode status, object? body = null) =>
        new(status) { Content = body is null ? null : JsonContent.Create(body) };

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var uri = request.RequestUri!;
        var path = uri.AbsolutePath.TrimStart('/');
        var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(ct);
        var cookie = request.Headers.TryGetValues("Cookie", out var values) ? string.Join("; ", values) : null;
        lock (calls) calls.Add(new ApiCall(request.Method, uri.Authority, path, uri.Query, body, cookie));

        if (Offline) throw new HttpRequestException("The RaceDay API is not running.");
        if (routes.TryGetValue($"{request.Method} {path}", out var respond)) return respond(request);
        return request.Method == HttpMethod.Get ? Reply(HttpStatusCode.OK, Array.Empty<object>()) : Reply(HttpStatusCode.NoContent);
    }
}
