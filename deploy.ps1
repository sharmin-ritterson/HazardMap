# Sends a tested image to AWS. Use it like this:  .\deploy.ps1 v7
param([Parameter(Mandatory = $true)] [string]$Version)

# Ask AWS for my account number, so it is not written in this file
$account = aws sts get-caller-identity --query Account --output text
if ($LASTEXITCODE -ne 0) { Write-Host "Please run: aws login"; exit 1 }

$registry = "$account.dkr.ecr.us-west-2.amazonaws.com"
$local = "hazardmap:$Version"
$remote = "$registry/hazardmap:$Version"

# 1. Write the address on the box
docker tag $local $remote
if ($LASTEXITCODE -ne 0) { Write-Host "The image $local was not found. Run local.ps1 first."; exit 1 }

# 2. Connect Docker to ECR.
# The ECR password can be longer than the Windows password store allows (2560 bytes).
# So Docker gets it from a temporary folder, which is always deleted at the end.
$oldHost = $env:DOCKER_HOST
$oldConfig = $env:DOCKER_CONFIG
$tempFolder = Join-Path $env:TEMP "hazardmap-docker-login"
$pushed = $false

try {
    $password = aws ecr get-login-password --region us-west-2
    if ($LASTEXITCODE -ne 0) { Write-Host "ECR gave no password. Please run: aws login"; exit 1 }

    New-Item -ItemType Directory -Force $tempFolder | Out-Null
    $auth = [Convert]::ToBase64String([Text.Encoding]::ASCII.GetBytes("AWS:$password"))
    @{ auths = @{ $registry = @{ auth = $auth } } } | ConvertTo-Json -Depth 3 |
        Set-Content (Join-Path $tempFolder "config.json") -Encoding ASCII

    $env:DOCKER_CONFIG = $tempFolder
    $env:DOCKER_HOST = "npipe:////./pipe/dockerDesktopLinuxEngine"

    # 3. Send the box
    docker push $remote
    $pushed = ($LASTEXITCODE -eq 0)
}
finally {
    $env:DOCKER_HOST = $oldHost
    $env:DOCKER_CONFIG = $oldConfig
    if (Test-Path $tempFolder) { Remove-Item -Recurse -Force $tempFolder }
}

if (-not $pushed) { Write-Host "The push failed."; exit 1 }

Write-Host "Done: $Version is in ECR."
