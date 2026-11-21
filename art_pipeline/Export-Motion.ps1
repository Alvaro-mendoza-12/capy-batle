param([switch] $ShotOnly, [switch] $MascotOnly)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
$exe = Join-Path ([IO.Path]::GetTempPath()) "capy-motion-$PID.exe"
try {
    & $compiler /nologo /optimize+ /reference:System.Drawing.dll "/out:$exe" (Join-Path $PSScriptRoot 'AnimateSprites.cs')
    if ($LASTEXITCODE) { throw 'No se pudo compilar el exportador de animaciones.' }
    $destination = Join-Path $root 'unity_project/Assets/_Project/Resources/CapyStory'
    $source = Join-Path $PSScriptRoot 'source'
    if ($ShotOnly) { & $exe $destination $source shot }
    elseif ($MascotOnly) { & $exe $destination $source mascot }
    else { & $exe $destination $source }
    if ($LASTEXITCODE) { throw 'No se pudieron exportar las animaciones.' }
} finally {
    if (Test-Path -LiteralPath $exe) { Remove-Item -LiteralPath $exe }
}
