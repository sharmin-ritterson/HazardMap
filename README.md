# Hazard Map

**Know the ground before you buy the house.**

A web map that shows recent earthquakes and reported landslides near an address in Washington State, and answers questions in plain English with Claude.

**Live site:** https://hazardmap.rittersonlabs.com

![The Hazard Map page: a question about Mount St. Helens, the answer from Claude, the live steps, and a map with earthquakes and landslides](docs/screenshot.png)

## What it does

- **Find an address:** the map shows the place, the earthquakes of the last 30 days (magnitude 1.5 or more, within 60 miles) and the landslides reported since late 2015 (within 20 miles).
- **Ask a question:** for example, "How many landslides are near Mount St. Helens?" Claude decides which data it needs, and my C# code gets it.
- **See how it works, live:** a small console window on the page shows each step, and who does it: Claude or the app.

The map and the address search are free to use. Without an access key, a visitor can ask Claude one question a day.

This is a learning project. It shows facts from public data and does not replace a professional inspection.

## How it works

```
Browser  ->  Caddy (https)  ->  C# app (.NET 10, Docker, AWS EC2)
                                   |-> US Census Geocoder: address to location
                                   |-> USGS: earthquakes
                                   |-> Washington Geological Survey: landslides
                                   |-> Claude API: questions in plain English
```

One C# app serves the page and the API. The map uses Leaflet and OpenStreetMap.

The questions use an **agentic loop**, written in C# without an SDK:

1. The app sends Claude the question and a list of three tools.
2. Claude does not run anything itself. It only asks for a tool, and the C# code runs it.
3. The result goes back to Claude. This repeats until Claude has the answer, at most 5 rounds.
4. The C# code, not Claude, adds a safety note to every answer that Claude finishes.

## Data sources and their limits

| Source | What it gives | What it cannot tell |
|---|---|---|
| US Census Geocoder | The location of a street address | A place without a house number |
| USGS Earthquake Catalog | Live earthquakes of the last 30 days | The long-term risk of a strong earthquake |
| Washington Geological Survey | Reported landslides since late 2015 | Landslides that nobody reported |

The app never gives a risk level. A report is a fact about the past, and risk needs the judgment of a licensed geologist.

## Security and cost

- Access keys are not stored. The app saves only a hash (SHA-256) of each key.
- The Claude API key is not in the code, not in Git, and not in the Docker image. On AWS, it is in Parameter Store.
- Every question costs money, so there are daily limits: 20 for each key, 1 for a visitor without a key, and 50 for all visitors without a key together.
- The app has no open port. Visitors can reach only the reverse proxy, Caddy, which also handles https.
- The database uses SQL parameters.

## Tests

14 automatic tests (xUnit) check the rules where a mistake would not cause an error, only a wrong result: distances, coordinates, sorting, limits and keys. They use saved JSON, so they need no internet and cost nothing.

GitHub Actions builds the app and runs the tests after every push.

## Run it on your computer

You need the .NET 10 SDK. The map and the address search work without any key.

```powershell
git clone https://github.com/sharmin-ritterson/HazardMap.git
cd HazardMap
dotnet run --project HazardMap.csproj
```

Then open the address that the console shows. To ask Claude questions, set your own Claude API key before you start the app:

```powershell
$env:CLAUDE_STEP1_API_KEY = "your-key"
```

Run the tests:

```powershell
dotnet test HazardMap.slnx
```

## What comes next

- Automatic deployment, only when all tests are green
- A test for the whole agentic loop, with a fake Claude
- Landslide hazard areas mapped by geologists
- Current weather and space weather
- More places: Oregon, California, Alaska

## About

Designed and built by [Sharmin Ritterson](https://www.linkedin.com/in/sharmin-ritterson-aa271920/), a software engineer who works with C#, .NET and SQL, with Claude as a learning partner.

Claude explained a lot and wrote part of the code. I made the decisions, tested the app, and learned how each part works.

Baby, my Mealy Amazon parrot, kept me and Claude company and whistled along.

© 2026 Sharmin Ritterson. You are welcome to read the code and learn from it. Please ask me before you use it in your own project.
