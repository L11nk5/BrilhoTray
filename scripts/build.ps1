[CmdletBinding()]
param(
    [string]$Version = '1.1.0'
)

$ErrorActionPreference = 'Stop'
$Version = $Version.TrimStart('v')
$root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$project = Join-Path $root 'src\BrilhoTray\BrilhoTray.csproj'
$publishDir = Join-Path $root 'work\publish'
$installerScript = Join-Path $root 'installer\BrilhoTray.iss'

$dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
if (!$dotnet) {
    throw 'O .NET SDK 10 não foi encontrado. Instale-o em https://dotnet.microsoft.com/download/dotnet/10.0 e tente novamente.'
}

$isccCandidates = @(
    (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe'),
    (Join-Path $env:ProgramFiles 'Inno Setup 6\ISCC.exe'),
    (Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 7\ISCC.exe'),
    (Join-Path $env:ProgramFiles 'Inno Setup 7\ISCC.exe')
)
$isccCommand = Get-Command ISCC.exe -ErrorAction SilentlyContinue
$iscc = if ($isccCommand) { $isccCommand.Source } else { $isccCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1 }
if (!$iscc) {
    throw 'O Inno Setup 6 ou 7 não foi encontrado. Instale-o em https://jrsoftware.org/isdl.php e tente novamente.'
}

Push-Location $root
try {
    & $dotnet.Source publish $project --configuration Release --runtime win-x64 --self-contained true `
        --output $publishDir "-p:Version=$Version" "-p:PublishSingleFile=true"
    if ($LASTEXITCODE -ne 0) { throw "A compilação do BrilhoTray falhou (código $LASTEXITCODE)." }

    & $iscc "/DAppVersion=$Version" $installerScript
    if ($LASTEXITCODE -ne 0) { throw "A criação do instalador falhou (código $LASTEXITCODE)." }

    Write-Host "Instalador criado em: $(Join-Path $root "dist\BrilhoTray-Setup-$Version.exe")"
}
finally {
    Pop-Location
}

