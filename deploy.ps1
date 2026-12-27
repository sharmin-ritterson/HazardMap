# Sends a tested image to AWS. Use it like this:  .\deploy.ps1 v7
param([Parameter(Mandatory = $true)] [string]$Version)

# Ask AWS for my account number, so it is not written in this file
$account = aws sts get-caller-identity --query Account --output text
if ($LASTEXITCODE -ne 0) { Write-Host "Please run: aws login"; exit 1 }

$registry = "$account.dkr.ecr.us-west-2.amazonaws.com"
$local = "hazardmap:$Version"
$remote = "$registry/hazardmap:$Version"

# 1. Connect Docker to ECR
aws ecr get-login-password --region us-west-2 | docker login --username AWS --password-stdin $registry
if ($LASTEXITCODE -ne 0) { Write-Host "The login failed."; exit 1 }

# 2. Write the address on the box
docker tag $local $remote

# 3. Send the box
docker push $remote
if ($LASTEXITCODE -ne 0) { Write-Host "The push failed."; exit 1 }

Write-Host "Done: $Version is in ECR."