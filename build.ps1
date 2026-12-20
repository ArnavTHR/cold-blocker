param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^[a-p]{32}$')]
    [string]$ExtensionId
)

$ErrorActionPreference = "Stop"

$env:DOTNET_CLI_TELEMETRY_OPTOUT = "1"

Set-Location $PSScriptRoot

Write-Host "Building ColdBlocker..." -ForegroundColor Cyan

# ==========================================
# Create output directories
# ==========================================

$folders = @(
    "publish\Desktop",
    "publish\Bridge",
    "Installer\Generated",
    "Installer\Output"
)

foreach ($folder in $folders) {

    New-Item `
        -ItemType Directory `
        -Path $folder `
        -Force |
        Out-Null
}

# ==========================================
# Publish desktop application
# ==========================================

Write-Host "Publishing desktop application..."

dotnet publish ColdBlocker.csproj `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:PublishTrimmed=false `
    -p:DebugType=None `
    -p:DebugSymbols=false `
    -o ".\publish\Desktop"

if ($LASTEXITCODE -ne 0) {
    throw "Desktop publishing failed."
}

# ==========================================
# Publish browser bridge
# ==========================================

Write-Host "Publishing browser bridge..."

dotnet publish ".\Bridge\ColdBlocker.Bridge.csproj" `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:PublishSingleFile=true `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:PublishTrimmed=false `
    -p:DebugType=None `
    -p:DebugSymbols=false `
    -o ".\publish\Bridge"

if ($LASTEXITCODE -ne 0) {
    throw "Bridge publishing failed."
}

# ==========================================
# Generate browser bridge manifest
# ==========================================

Write-Host "Generating browser configuration..."

$manifest = @{
    name = "com.coldblocker.bridge"
    description = "ColdBlocker Local Bridge"
    path = "ColdBlocker.Bridge.exe"
    type = "stdio"
    allowed_origins = @(
        "chrome-extension://$ExtensionId/"
    )
}

$json = $manifest | ConvertTo-Json -Depth 5

$manifestPath = Join-Path $PSScriptRoot `
    "Installer\Generated\host.json"

[System.IO.File]::WriteAllText(
    $manifestPath,
    $json,
    [System.Text.UTF8Encoding]::new($false)
)

# ==========================================
# Locate Inno Setup
# ==========================================

$compilerPaths = @(
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe",
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
)

$compiler = $compilerPaths |
    Where-Object { Test-Path $_ } |
    Select-Object -First 1

if (!$compiler) {
    throw "Inno Setup 6 was not found."
}

# ==========================================
# Compile installer
# ==========================================

Write-Host "Compiling Windows installer..."

& $compiler ".\Installer\ColdBlocker.iss"

if ($LASTEXITCODE -ne 0) {
    throw "Installer compilation failed."
}

# ==========================================
# Generate release checksum
# ==========================================

$installer = Join-Path $PSScriptRoot `
    "Installer\Output\ColdBlocker-Setup.exe"

$hash = Get-FileHash `
    -Path $installer `
    -Algorithm SHA256

"$($hash.Hash)  ColdBlocker-Setup.exe" |
    Set-Content `
        ".\Installer\Output\SHA256SUMS.txt" `
        -Encoding ASCII

Write-Host ""
Write-Host "ColdBlocker build successful!" -ForegroundColor Green
Write-Host "Installer: $installer"
Write-Host "SHA256: $($hash.Hash)"