param (
    [string]$configuration = "Release",
    # Skip the NSIS installers (for CI or machines without makensis).
    [switch]$zipOnly
)

$ErrorActionPreference = "Stop"

$projectDirectory = "$PSScriptRoot\Community.PowerToys.Run.Plugin.CurrencyConverter"
$project = "$projectDirectory\Community.PowerToys.Run.Plugin.CurrencyConverter.csproj"
$jsonContent = Get-Content -Path "$projectDirectory\plugin.json" -Raw | ConvertFrom-Json
$version = $jsonContent.version
$name = $jsonContent.name

New-Item -ItemType Directory -Force -Path "$PSScriptRoot\bin" | Out-Null

foreach ($platform in "x64", "ARM64")
{
    $zip = "$PSScriptRoot\bin\$name-$version-$platform.zip"
    if (Test-Path -Path $zip)
    {
        Remove-Item -Path $zip
    }

    foreach ($folder in "bin", "obj")
    {
        if (Test-Path -Path "$projectDirectory\$folder")
        {
            Remove-Item -Path "$projectDirectory\$folder\*" -Recurse
        }
    }

    dotnet build $project -c $configuration /p:Platform=$platform --property WarningLevel=0
    if ($LASTEXITCODE -ne 0)
    {
        throw "Build failed for $platform"
    }

    $output = "$projectDirectory\bin\$platform\$configuration"

    # PowerToys already ships these assemblies; bundling them can clash with its own copies.
    Remove-Item -Path "$output\*" -Recurse -Include *.xml, *.pdb, PowerToys.*, Wox.*, Microsoft.*
    Rename-Item -Path $output -NewName "$name"

    Compress-Archive -Path "$projectDirectory\bin\$platform\$name" -DestinationPath $zip -CompressionLevel Optimal
}

if (-not $zipOnly)
{
    Push-Location -Path "$PSScriptRoot\exe"
    try
    {
        ./build.ps1
    }
    finally
    {
        Pop-Location
    }
}
