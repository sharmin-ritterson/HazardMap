using HazardMap.Models;
using System.Text;
using System.Text.Json;

namespace HazardMap.Services;

// Sends questions to Claude and returns the answer
public static class ClaudeTools
{
    // One HttpClient for the whole app
    private static readonly HttpClient client = new HttpClient();

    // Claude's JSON uses names like "stop_reason", C# uses names like StopReason
    private static readonly JsonSerializerOptions options = new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
    };

    // The rules for Claude. They are sent with every request.
    private const string systemPrompt =
        "You answer questions about earthquakes and landslides in Washington State. " +
        "Use only facts from the tool results. Do not add facts from general knowledge. " +
        "If a tool returns no data, say clearly that our app has no data for it. " +
        "Start with the main point. Do not repeat the address or the coordinates. Keep the answer to at most 6 short sentences. " +
        "For landslides, give the number within 20 miles and within 5 miles, and name only the closest one. " +
        "For earthquakes, give the total number and name only the strongest one, which is the first in the list. " +
        "The page already shows the other ones in a list, so do not list them unless the user asks for them. " +
        "Never give a landslide risk level like high, medium or low, because the data does not have one. " +
        "Never say that an address is safe or not at risk, because the list has only reported landslides, and some landslides are never reported. " +
        "If the user asks whether a place is safe or at risk, start with this: our data cannot answer that, because it shows past events and not the ground under the house, and a licensed geologist can check the place. Then give the facts. " +
        "If the user names a place without a street address, like a mountain or a city, you may use its approximate coordinates. Do not write that the location is approximate, because our app adds this sentence. " + "Write in plain text, in short and simple sentences. Do not use Markdown.";
    // Added to every answer by my code, not by Claude
    private const string safetyNote =
    "Recent small earthquakes do not tell you the long-term risk: strong earthquakes are possible in Washington. " +
    "The landslide data has only reported landslides, so some may be missing. " +
    "These are facts from public data, not a professional opinion. Before you decide about a home, please ask a licensed geologist.";
    // The menu: the tools that Claude can ask for
    private static readonly object[] tools = new object[]
    {
        new
        {
            name = "geocode_address",
            description = "This tool gets a full street address in Washington State, with a house number, like 600 4th Ave, Seattle, WA 98104, and gives back the latitude and longitude of that address.",
            input_schema = new
            {
                type = "object",
                properties = new
                {
                    address = new { type = "string", description = "A US street address, for example 600 4th Ave, Seattle, WA 98104" }
                },
                required = new[] { "address" }
            }
        },
         new
        {
            name = "get_earthquakes",
            description = "This tool finds real earthquakes from USGS near a location that happened at the last 30 days, and also make sure that the earthquake happened within 60 miles of types address where magnitude is 1.5 or more and gives back the magnitude, place, time and depth.",
            input_schema = new
            {
                type = "object",
                properties = new
                {
                    latitude = new { type = "number", description = "The latitude, for example 47.6033" },
                    longitude = new { type = "number", description = "The longitude, for example -122.3303" }
                },
                required = new[] { "latitude", "longitude" }
            }
        },
        new
        {
            name = "get_landslide_areas",
            description = "This tool finds real landslide reports near a location in Washington State. " +
                          "It gives back the number of reports within 20 miles and within 5 miles, and the 5 closest reports. " +
                          "Each report has the place, date, damage, distance in miles, and who reported it. " +
                          "The data does not have a risk level. The tool needs a latitude and a longitude.",
            input_schema = new
            {
                type = "object",
                properties = new
                {
                    latitude = new { type = "number", description = "The latitude, for example 47.6033" },
                    longitude = new { type = "number", description = "The longitude, for example -122.3303" }
                },
                required = new[] { "latitude", "longitude" }
            }
        }
    };

    // The names of the tools, taken from the menu
    private static readonly string toolNames = string.Join(", ",
        JsonSerializer.SerializeToElement(tools).EnumerateArray().Select(tool => tool.GetProperty("name").GetString()));

    // The kitchen: runs the tool that Claude asked for and returns the result as JSON text
    private static async Task<string> RunToolAsync(string? name, JsonElement input, AskResult askResult, Func<string, Task> report)
    {
        if (name == "geocode_address")
        {
            string address = input.GetProperty("address").GetString() ?? "";
            await report("[Our app] Asking the US Census Geocoder for the location.");
            GeocodeResult? place = await GeocodeTools.FindAsync(address);

            if (place == null)
            {
                await report("[Our app] Address not found. Please check the house number and the street name.");
                return "Address not found.";
            }
            if (place.State != "WA")
            {
                await report("[Our app] This demo covers Washington only.");
                return "This demo covers Washington only.";
            }
            await report($"[Our app] Found: {place.Latitude:F4}, {place.Longitude:F4}. It is in Washington.");
            askResult.Place = place;
            askResult.Sources.Add("Address location: US Census Geocoder");
            return JsonSerializer.Serialize(place);
        }

        if (name == "get_earthquakes")
        {
            double latitude = input.GetProperty("latitude").GetDouble();
            double longitude = input.GetProperty("longitude").GetDouble();
            askResult.ApproximatePlace ??= new GeocodeResult { MatchedAddress = "approximate location", Latitude = latitude, Longitude = longitude };
            List<Earthquake> quakes = await EarthquakeTools.FindNearAsync(latitude, longitude);
            quakes = quakes.OrderByDescending(quake => quake.Magnitude).ToList();   // strongest first; in a tie, the newest first
            await report($"[Our app] USGS sent {quakes.Count} earthquakes. Sorted, strongest first.");
            askResult.Sources.Add("Earthquakes: USGS Earthquake Catalog (last 30 days, within 60 miles)");
            return JsonSerializer.Serialize(new { count = quakes.Count, strongestEarthquakes = quakes.Take(10) });
        }

        if (name == "get_landslide_areas")
        {
            double latitude = input.GetProperty("latitude").GetDouble();
            double longitude = input.GetProperty("longitude").GetDouble();
            askResult.ApproximatePlace ??= new GeocodeResult { MatchedAddress = "approximate location", Latitude = latitude, Longitude = longitude };
            List<LandslideReport> reports = await LandslideReportTools.FindNearAsync(latitude, longitude);
            int closeCount = LandslideReportTools.CountWithin(reports, 5);
            await report($"[Our app] The Washington Geological Survey sent " + reports.Count + " landslides within 20 miles, " + closeCount + " of them within 5 miles.");
            askResult.Sources.Add("Landslides: Washington Geological Survey, reported landslides since late 2015 (Washington only, within 20 miles)");
            return JsonSerializer.Serialize(new { countWithin20Miles = reports.Count, countWithin5Miles = closeCount, closestReports = reports.Take(5) });
        }

        return "Unknown tool.";
    }

    // Claude's words in -> the text for the visitor out. The safety note is always added.
    public static string FinishAnswer(string answer, bool isApproximate)
    {
        if (isApproximate)
            answer += "\n\nThe location is approximate, because it did not come from an address search.";

        return answer.Replace("**", "") + "\n\n" + safetyNote;
    }

    public static async Task<AskResult> AskAsync(string question, Func<string, Task> report)
    {
        var askResult = new AskResult();   // the empty tray
        string? apiKey = Environment.GetEnvironmentVariable("CLAUDE_STEP1_API_KEY");
        if (string.IsNullOrEmpty(apiKey))
            throw new InvalidOperationException("The Claude API key was not found.");

        // The conversation. It grows in every round.
        var messages = new List<object> { new { role = "user", content = question } };

        const int maxRounds = 5;   // safety limit, so we never loop (and pay) forever
        await report($"[Our app] The tools for Claude: {toolNames}");
        for (int round = 1; round <= maxRounds; round++)
        { 
            await report($"[Our app] Round {round}: sending Claude the rules, {tools.Length} tools and {messages.Count} message(s).");
            // 1. Send the menu and the whole conversation
            var requestBody = new
            {
                model = "claude-haiku-5-5",
                max_tokens = 2048,
                system = systemPrompt,
                tools = tools,
                messages = messages
            };
            string json = JsonSerializer.Serialize(requestBody);

            using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.anthropic.com/v1/messages");
            request.Headers.Add("x-api-key", apiKey);
            request.Headers.Add("anthropic-version", "2026-10-21");
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");

            using HttpResponseMessage response = await client.SendAsync(request);
            response.EnsureSuccessStatusCode();   // an error number becomes an exception
            string responseText = await response.Content.ReadAsStringAsync();

            ClaudeResponse? result = JsonSerializer.Deserialize<ClaudeResponse>(responseText, options);
            if (result == null)
                throw new InvalidOperationException("Could not read Claude's response.");

            Console.WriteLine($"Round {round}: {result.StopReason}, {result.Usage.InputTokens} tokens in, {result.Usage.OutputTokens} out");
            string step = result.StopReason == "tool_use" ? "I need more facts." : "I have the answer.";
            await report($"[Claude] Round {round}: {step}");

            // 2. Collect the text from this round
            string answer = "";
            foreach (ContentBlock block in result.Content)
            {
                if (block.Type == "text")
                    answer += block.Text;
            }

            // 3. TODO Sharmin: if Claude did NOT ask for a tool, return the answer
            if (result.StopReason != "tool_use")
            {
                // A tool gave data, but no address was found: the location came from Claude's memory
                bool isApproximate = askResult.Place == null && askResult.Sources.Count > 0;
                askResult.Answer = FinishAnswer(answer, isApproximate);
                await report("[Our app] Added the safety note. The answer is on the page.");
                return askResult;
            }
            // 4. Add Claude's message to the conversation, exactly as it came back
            using JsonDocument doc = JsonDocument.Parse(responseText);
            JsonElement assistantContent = doc.RootElement.GetProperty("content").Clone();
            messages.Add(new { role = "assistant", content = assistantContent });

            // 5. Run each tool that Claude asked for
            var toolResults = new List<object>();
            foreach (ContentBlock block in result.Content)
            {
                if (block.Type != "tool_use") continue;

                Console.WriteLine($"  Tool: {block.Name}");
                await report($"[Claude] Please run {block.Name}.");
                try
                {
                    string info = await RunToolAsync(block.Name, block.Input!.Value, askResult, report);
                    toolResults.Add(new { type = "tool_result", tool_use_id = block.Id, content = info });
                }
                catch (Exception ex)
                {
                    // The full error is only for me. Claude gets a short, safe message.
                    Console.WriteLine($"  TOOL ERROR in {block.Name}: {ex.Message}");
                    toolResults.Add(new { type = "tool_result", tool_use_id = block.Id, content = "This data is not available right now.", is_error = true });
                }
            }

            // 6. Give the results to Claude, then go around again
            messages.Add(new { role = "user", content = toolResults });
        }
        askResult.Answer = "Sorry, I could not finish the answer. Please try a simpler question.";
        return askResult;  
    }
}