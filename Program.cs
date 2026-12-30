using HazardMap.Models;
using HazardMap.Security;
using HazardMap.Services;
using System.Text.Json;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true);
// At most 30 requests per minute for each visitor
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("per-visitor", context => RateLimitPartition.GetFixedWindowLimiter(
        VisitorAddress(context.Request),
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 30, Window = TimeSpan.FromMinutes(1) }));

    options.OnRejected = async (context, token) =>
    {
        context.HttpContext.Response.StatusCode = 429;
        await context.HttpContext.Response.WriteAsJsonAsync(new { message = "Too many requests. Please wait a minute." }, token);
    };
});
var app = builder.Build();


QuestionLimit.CreateIfMissing();    

// The daily question limit: appsettings.json has 20, appsettings.Development.json (my laptop) has 100
int maxQuestionsPerDay = app.Configuration.GetValue("MaxQuestionsPerDay", 20);
int freePerVisitor = app.Configuration.GetValue("FreeQuestionsPerVisitor", 1);
int freeInTotal = app.Configuration.GetValue("FreeQuestionsInTotal", 50);

// The list of fingerprints from appsettings.json
string[] keyHashes = app.Configuration.GetSection("AccessKeyHashes").Get<string[]>() ?? [];

app.UseRateLimiter();
app.UseDefaultFiles();
// The browser may keep a copy, but it must ask first if the copy is still the newest
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = context => context.Context.Response.Headers.CacheControl = "no-cache"
});

// Open to everyone
app.MapGet("/api/hello", () => new { message = "Hello from the kitchen", version = typeof(Program).Assembly.GetName().Version?.ToString(3), time = DateTime.Now });
// For learning and testing: these exist only on my laptop
if (app.Environment.IsDevelopment())
{
    app.MapGet("/api/landslides/real", async (double latitude, double longitude) => new { reports = await LandslideReportTools.FindNearAsync(latitude, longitude), time = DateTime.Now });
    // Helper to make a new key (for me, the developer)
    app.MapGet("/api/newkey", () => { var key = KeyTools.NewKey(); return new { key, hash = KeyTools.Hash(key) }; });
}

// Locked: only with a valid key
app.MapGet("/api/secret", (HttpRequest request) =>
{
    string? key = request.Headers["X-Access-Key"];

    if (!KeyTools.IsValid(key, keyHashes))
        return Results.Unauthorized();   // 401: "who are you?"

    return Results.Ok(new { message = "Welcome. Your key is valid." });
});

// Locked: address in -> location out
app.MapGet("/api/geocode", async (string? address, HttpRequest request) =>
{
    string? key = request.Headers["X-Access-Key"];

    if (!KeyTools.IsValid(key, keyHashes))
        return Results.Unauthorized();   // 401

    if (string.IsNullOrWhiteSpace(address))
        return Results.BadRequest(new { message = "Please type an address." });   // 400
    if (address.Length > 100)
        return Results.BadRequest(new { message = "Please type only street, city, state and zip (at most 100 characters)." });   // 400
    try
    {
        GeocodeResult? place = await GeocodeTools.FindAsync(address);

        if (place == null)
            return Results.NotFound(new { message = "Address not found." });   // 404
        else if (!String.IsNullOrEmpty(place.State) && place.State != "WA")
            return Results.BadRequest(new { message = "This demo covers Washington only." });
        return Results.Ok(place);   // 200
    }
    catch (Exception)
    {
        // The Census service is down or too slow. Short safe message, no details.
        return Results.Json(new { message = "The address service did not answer. Try again." }, statusCode: 502);
    }
});

// Locked: location in -> earthquakes near it
app.MapGet("/api/earthquakes", async (double? latitude, double? longitude, HttpRequest request) =>
{
    if (latitude == null || longitude == null)
        return Results.BadRequest(new { message = "Please give a latitude and a longitude." });   // 400

    try
    {
        List<Earthquake> quakes = await EarthquakeTools.FindNearAsync(latitude.Value, longitude.Value);

        return Results.Ok(new { count = quakes.Count, earthquakes = quakes });   // 200
    }
    catch (Exception)
    {
        // The USGS service is down or too slow. Short safe message, no details.
        return Results.Json(new { message = "The earthquake service did not answer. Try again." }, statusCode: 502);
    }
}).RequireRateLimiting("per-visitor");

// Locked: location in -> reported landslides near it
app.MapGet("/api/landslides", async (double? latitude, double? longitude, HttpRequest request) =>
{
    if (latitude == null || longitude == null)
        return Results.BadRequest(new { message = "Please give a latitude and a longitude." });   // 400

    try
    {
        List<LandslideReport> reports = await LandslideReportTools.FindNearAsync(latitude.Value, longitude.Value);
        int closeCount = reports.Count(report => report.DistanceMiles <= 5);

        return Results.Ok(new { count = reports.Count, closeCount = closeCount, reports = reports });   // 200
    }
    catch (Exception)
    {
        // The landslide service is down or too slow. Short safe message, no details.
        return Results.Json(new { message = "The landslide service did not answer. Try again." }, statusCode: 502);
    }
}).RequireRateLimiting("per-visitor");

// Locked: question in -> Claude's answer out
app.MapPost("/api/ask", async (AskRequest body, HttpRequest request) =>
{
    string? key = request.Headers["X-Access-Key"];

    bool isGuest = string.IsNullOrEmpty(key);   // no key at all: a guest

    if (!isGuest && !KeyTools.IsValid(key, keyHashes))
        return Results.Unauthorized();   // 401: a key, but a wrong one

    if (string.IsNullOrWhiteSpace(body.Question))
        return Results.BadRequest(new { message = "Please type a question." });   // 400
    if (body.Question.Length > 500)
        return Results.BadRequest(new { message = "Please keep your question under 500 characters." });   // 400
    if (isGuest)
    {
        // Online, Caddy stands in front and writes the visitor's address into this header
        string visitor = VisitorAddress(request);

        if (!QuestionLimit.TryUse(KeyTools.Hash("guest " + visitor), freePerVisitor))
            return Results.Json(new { message = "You have used your free question for today. For more questions, please ask me for a free key." }, statusCode: 429);

        if (!QuestionLimit.TryUse("all guests", freeInTotal))
            return Results.Json(new { message = "Today's free questions are all used up. Please come back tomorrow, or ask me for a free key." }, statusCode: 429);
    }
    else if (!QuestionLimit.TryUse(KeyTools.Hash(key!), maxQuestionsPerDay))
        return Results.Json(new { message = "You have reached your question limit for today. Please come back tomorrow." }, statusCode: 429);

    // From here on we stream: one small JSON per line
    HttpResponse response = request.HttpContext.Response;
    response.ContentType = "application/x-ndjson";

    async Task SendLineAsync(object data)
    {
        await response.WriteAsync(JsonSerializer.Serialize(data, JsonSerializerOptions.Web) + "\n");
        await response.Body.FlushAsync();   // send it now, do not wait
    }

    try
    {
        AskResult result = await ClaudeTools.AskAsync(body.Question, line => SendLineAsync(new { step = line }));
        await SendLineAsync(result);   // the last line: the answer
    }
    catch (Exception ex)
    {
        // The full error is only for me, in the app's console window
        Console.WriteLine($"ASK ERROR: {ex.Message}");

        await SendLineAsync(new { message = "The AI service did not answer. Try again." });
    }

    return Results.Empty;   // everything is already sent
});

app.Run();
// Online, Caddy stands in front and writes the visitor's address into this header
static string VisitorAddress(HttpRequest request)
{
    string address = request.Headers["X-Forwarded-For"].ToString();
    if (address == "") address = request.HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
    return address;
}

// The shape of the JSON that the page sends: { "question": "..." }
public class AskRequest
{
    public string? Question { get; set; }
}