[CmdletBinding()]
param([switch]$SingleFile)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'src/TowersOfBabble.Desktop/TowersOfBabble.Desktop.csproj'
$dotnet = Join-Path $root '.dotnet/dotnet.exe'
if (!(Test-Path -LiteralPath $dotnet -PathType Leaf)) {
    $dotnet = Join-Path ([Environment]::GetFolderPath('UserProfile')) '.dotnet/dotnet.exe'
}
if (!(Test-Path -LiteralPath $dotnet -PathType Leaf)) {
    $dotnet = (Get-Command dotnet.exe -CommandType Application).Source
}

$output = Join-Path $root 'bin/windows-beta'
$null = New-Item -Path $output -ItemType Directory -Force
$stage = Join-Path $output ([guid]::NewGuid().ToString('N'))
$null = New-Item -Path $stage -ItemType Directory
$archive = Join-Path $output 'TowersOfBabbleCompanion-Windows-x64.zip'
$build = Join-Path $output 'build'
$dotnetFolder = Split-Path -Parent $dotnet
$bundleOptions = @()
if ($SingleFile) {
    $build = Join-Path $output 'build-single-file'
    $bundleOptions = @(
        '-p:PublishSingleFile=true'
        '-p:EnableSingleFileAnalyzer=false'
        '-p:IncludeNativeLibrariesForSelfExtract=true'
        '-p:EnableCompressionInSingleFile=true'
        "-p:RuntimeNoticesDirectory=$dotnetFolder"
    )
}

& $dotnet publish $project -c Release -r win-x64 --self-contained true --output $stage `
    --artifacts-path $build --nologo --disable-build-servers -m:1 -p:UseSharedCompilation=false `
    -p:DebugType=None -p:NuGetAudit=false @bundleOptions
if ($LASTEXITCODE -ne 0) { throw "Windows publish failed ($LASTEXITCODE)." }

$app = Join-Path $stage 'TowersOfBabble.Desktop.exe'
if (!(Test-Path -LiteralPath $app -PathType Leaf)) {
    throw 'The publish output is missing the companion executable.'
}
$gameFiles = Get-ChildItem -LiteralPath $stage -Recurse -File | Where-Object { $_.Name -in 'units.json', 'blacklist.txt' }
if ($gameFiles) { throw 'The publish output unexpectedly contains game dictionary files.' }

if ($SingleFile) {
    if (@(Get-ChildItem -LiteralPath $stage -Force).Count -ne 1) {
        throw 'Single-file publish left extra files in the output.'
    }
    $download = Join-Path $output 'TowersOfBabbleCompanion-Windows-x64.exe'
    Copy-Item -LiteralPath $app -Destination $download
    Write-Output $download
    return
}

Copy-Item -LiteralPath (Join-Path $root 'README.md') -Destination $stage
Copy-Item -LiteralPath (Join-Path $root 'LICENSE') -Destination $stage
Copy-Item -LiteralPath (Join-Path $dotnetFolder 'LICENSE.txt') -Destination (Join-Path $stage 'DOTNET-LICENSE.txt')
Copy-Item -LiteralPath (Join-Path $dotnetFolder 'ThirdPartyNotices.txt') -Destination (Join-Path $stage 'DOTNET-THIRD-PARTY-NOTICES.txt')
Compress-Archive -Path (Join-Path $stage '*') -DestinationPath $archive -Force
Write-Output $archive
