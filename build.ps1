param([Parameter(Mandatory=$true)][string]$GameDir)
$ErrorActionPreference = 'Stop'
$managed = Join-Path $GameDir 'Hollow Knight Silksong_Data\Managed'
$core = Join-Path $GameDir 'BepInEx\core'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$refs = @(
    'mscorlib', 'System', 'System.Core', 'netstandard', 'UnityEngine',
    'UnityEngine.CoreModule', 'Unity.InputSystem', 'UnityEngine.UI', 'UnityEngine.UIModule',
    'UnityEngine.InputLegacyModule', 'UnityEngine.TextRenderingModule', 'Assembly-CSharp',
    'Assembly-CSharp-firstpass', 'TeamCherry.Localization', 'PlayMaker', 'UnityEngine.Physics2DModule',
    'UnityEngine.AudioModule', 'UnityEngine.AnimationModule', 'Unity.TextMeshPro', 'TeamCherry.SharedUtils',
    'TeamCherry.NestedFadeGroup', 'UnityEngine.IMGUIModule'
)
$paths = @("$core\BepInEx.dll", "$core\0Harmony.dll") + @($refs | ForEach-Object { "$managed\$_.dll" })
foreach ($path in @($csc) + $paths) {
    if (!(Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing dependency: $path" }
}
$dist = Join-Path $PSScriptRoot 'dist'
$folder = Join-Path $dist 'BepInEx\plugins\SilkAndScale'
New-Item -ItemType Directory -Force -Path $folder | Out-Null
$source = Join-Path $PSScriptRoot 'src\SilkAndScale.cs'
$version = [regex]::Match((Get-Content -LiteralPath $source -Raw -Encoding UTF8), '"Silk & Scale", "(\d+\.\d+\.\d+)"').Groups[1].Value
if (!$version) { throw 'Missing plugin version' }
$dll = Join-Path $folder 'SilkAndScale.dll'
$options = @('/nologo','/noconfig','/nostdlib+','/target:library','/optimize+','/codepage:65001',"/out:$dll")
$options += @($paths | ForEach-Object { "/reference:$_" })
& $csc @options $source
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }

# Only the plugin belongs in the release archive.
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = Join-Path $dist "SilkAndScale-v$version.zip"
$stream = [IO.File]::Create($zip)
try {
    $archive = New-Object IO.Compression.ZipArchive($stream, [IO.Compression.ZipArchiveMode]::Create)
    try {
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $dll, 'BepInEx/plugins/SilkAndScale/SilkAndScale.dll') | Out-Null
    } finally { $archive.Dispose() }
} finally { $stream.Dispose() }
Write-Output $zip
