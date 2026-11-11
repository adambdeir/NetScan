param(
    [Parameter(Mandatory = $true)]
    [string]$VersionFile,

    [string]$VersionInfoFile = '',

    [ValidateSet('Read', 'Bump')]
    [string]$Action = 'Read'
)

$ErrorActionPreference = 'Stop'

if (-not (Test-Path -LiteralPath $VersionFile)) {
    Set-Content -LiteralPath $VersionFile -Value "2.1.03`r`n" -Encoding ascii
}

$raw = (Get-Content -LiteralPath $VersionFile -Raw).Trim().TrimStart([char]0xFEFF)
if ($raw -notmatch '^(\d+)\.(\d+)\.(\d+)$') {
    throw "BuildVersion.txt must use major.minor.patch, for example 2.1.03. Found: $raw"
}

$major = $Matches[1]
$minor = $Matches[2]
$patchText = $Matches[3]
$patch = [int]$patchText

if ($Action -eq 'Bump') {
    $patch++
    $width = [Math]::Max(2, $patchText.Length)
    $patchText = $patch.ToString().PadLeft($width, '0')
    $raw = "$major.$minor.$patchText"
    Set-Content -LiteralPath $VersionFile -Value "$raw`r`n" -Encoding ascii -NoNewline
}

# Assembly versions are four numeric parts. The display version keeps the patch padding (2.1.03).
$assembly = "$major.$minor.$patch.0"

if ($Action -eq 'Read' -and -not [string]::IsNullOrWhiteSpace($VersionInfoFile)) {
    $directory = Split-Path -Parent $VersionInfoFile
    if (-not [string]::IsNullOrWhiteSpace($directory)) {
        New-Item -ItemType Directory -Force -Path $directory | Out-Null
    }

    $source = @"
using System.Reflection;

[assembly: AssemblyTitle("NetScan")]
[assembly: AssemblyProduct("NetScan")]
[assembly: AssemblyCompany("Mastermind Corp")]
[assembly: AssemblyCopyright("Copyright \u00A9 Mastermind Corp")]
[assembly: AssemblyDescription("Network discovery and asset audit from Mastermind Corp.")]
[assembly: AssemblyInformationalVersion("$raw")]
[assembly: AssemblyVersion("$assembly")]
[assembly: AssemblyFileVersion("$assembly")]
"@
    Set-Content -LiteralPath $VersionInfoFile -Value $source -Encoding ascii
}

Write-Output "$raw|$assembly"
