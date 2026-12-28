param(
    [Parameter(Mandatory=$true)][string]$OutputDirectory,
    [string]$Version='0.1.0'
)
$ErrorActionPreference='Stop'
if($Version -notmatch '^\d+\.\d+\.\d+$'){throw 'Version must be X.Y.Z.'}
$repo=Split-Path $PSScriptRoot -Parent
$output=[IO.Path]::GetFullPath($OutputDirectory)
if(Test-Path -LiteralPath $output){throw 'Use a new output directory; existing packages are preserved.'}
New-Item -ItemType Directory -Path $output | Out-Null
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
foreach($name in @('StrayStrayBaseball','StrayStrayBaseball.Channel')){
    $app=Join-Path $output $name
    dotnet publish (Join-Path $repo "src/$name/$name.csproj") -c Release -r win-x64 --self-contained true -o $app "-p:Version=$Version" -v:minimal
    if($LASTEXITCODE -ne 0){throw "Publish failed: $name"}
    $zip=Join-Path $output "$name-v$Version-win-x64.zip"
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::CreateFromDirectory($app,$zip,[IO.Compression.CompressionLevel]::Optimal,$false)
}
$game=Join-Path $output 'StrayStrayBaseball'
if(!(Test-Path -LiteralPath (Join-Path $game 'StrayStrayBaseball.exe')) -or !(Test-Path -LiteralPath (Join-Path $game 'channel-protocol.json'))){throw 'Game package root is incomplete.'}
Copy-Item -LiteralPath (Join-Path $game 'channel-protocol.json') -Destination (Join-Path $output 'StrayStrayBaseball-channel-protocol-v1.json')
$hashes=Get-ChildItem -LiteralPath $output -Filter '*.zip' | ForEach-Object {
    $hash=Get-FileHash -LiteralPath $_.FullName -Algorithm SHA256
    "$($hash.Hash.ToLowerInvariant())  $($_.Name)"
}
$hashes | Set-Content -LiteralPath (Join-Path $output 'SHA256SUMS.txt') -Encoding ascii
Write-Output "Verified package layout: $output"
