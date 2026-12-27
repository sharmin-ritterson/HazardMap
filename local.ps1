# Builds a new image and runs it on my laptop. Use it like this:  .\local.ps1 v7
param([Parameter(Mandatory = $true)] [string]$Version)

# 1. Build the new box
docker build -t hazardmap:$Version .
if ($LASTEXITCODE -ne 0) { Write-Host "The build failed."; exit 1 }

# 2. Stop and remove the old container (the data stays in the volume)
docker stop hazardmap
docker rm hazardmap

# 3. Run the new one in the background
docker run -d --name hazardmap -p 8080:8080 -e CLAUDE_STEP1_API_KEY -v hazardmap-data:/data hazardmap:$Version
if ($LASTEXITCODE -ne 0) { Write-Host "The container did not start."; exit 1 }

Write-Host "Done: test $Version at http://localhost:8080"