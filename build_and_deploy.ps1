$ErrorActionPreference = "Stop"

$ProjectDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$GameDir = "E:\Steam\steamapps\common\LobotomyCorp"
$ManagedDir = Join-Path $GameDir "LobotomyCorp_Data\Managed"
$DeployDir = Join-Path $GameDir "LobotomyCorp_Data\BaseMods\LobotomyUIRemake"
$OutDir = Join-Path $ProjectDir "bin\Release"
$OutDll = Join-Path $OutDir "LobotomyUIRemake.dll"

$Csc = Join-Path $env:SystemRoot "Microsoft.NET\Framework64\v3.5\csc.exe"
if (-not (Test-Path $Csc)) {
    $Csc = Join-Path $env:SystemRoot "Microsoft.NET\Framework\v3.5\csc.exe"
}
if (-not (Test-Path $Csc)) {
    Write-Error ".NET Framework 3.5 csc.exe를 찾을 수 없습니다."
    exit 1
}

if (-not (Test-Path (Join-Path $ManagedDir "0Harmony.dll"))) {
    Write-Error "0Harmony.dll을 찾을 수 없습니다: $ManagedDir\0Harmony.dll (LMM에서 BaseMod를 먼저 설치해 주세요)"
    exit 1
}

if (-not (Test-Path $OutDir)) {
    New-Item -ItemType Directory -Path $OutDir -Force | Out-Null
}

Write-Host "[1/2] LobotomyUIRemake.dll 빌드 중 (.NET 3.5)..."
$csFiles = Get-ChildItem (Join-Path $ProjectDir "src") -Recurse -Filter "*.cs" | ForEach-Object { $_.FullName }

& $Csc /nologo /target:library /optimize+ /noconfig /nostdlib `
    "/out:$OutDll" `
    "/reference:$ManagedDir\mscorlib.dll" `
    "/reference:$ManagedDir\System.dll" `
    "/reference:$ManagedDir\System.Core.dll" `
    "/reference:$ManagedDir\0Harmony.dll" `
    "/reference:$ManagedDir\Assembly-CSharp.dll" `
    "/reference:$ManagedDir\UnityEngine.dll" `
    "/reference:$ManagedDir\UnityEngine.AnimationModule.dll" `
    "/reference:$ManagedDir\UnityEngine.AssetBundleModule.dll" `
    "/reference:$ManagedDir\UnityEngine.CoreModule.dll" `
    "/reference:$ManagedDir\UnityEngine.ImageConversionModule.dll" `
    "/reference:$ManagedDir\UnityEngine.UI.dll" `
    "/reference:$ManagedDir\UnityEngine.UIModule.dll" `
    @csFiles

if ($LASTEXITCODE -ne 0) {
    Write-Error "빌드에 실패했습니다. (ExitCode: $LASTEXITCODE)"
    exit $LASTEXITCODE
}
Write-Host "빌드 성공: $OutDll"

Write-Host "[2/2] 게임 BaseMods 폴더로 배포 중..."
New-Item -ItemType Directory -Path $DeployDir -Force | Out-Null
New-Item -ItemType Directory -Path (Join-Path $DeployDir "Info") -Force | Out-Null
New-Item -ItemType Directory -Path (Join-Path $DeployDir "CustomUI") -Force | Out-Null
New-Item -ItemType Directory -Path (Join-Path $DeployDir "CustomWorld") -Force | Out-Null

Copy-Item -Path $OutDll -Destination (Join-Path $DeployDir "LobotomyUIRemake.dll") -Force
Copy-Item -Path (Join-Path $ProjectDir "Info\*") -Destination (Join-Path $DeployDir "Info") -Recurse -Force
Copy-Item -Path (Join-Path $ProjectDir "config.txt") -Destination (Join-Path $DeployDir "config.txt") -Force
Copy-Item -Path (Join-Path $ProjectDir "CustomUI\*") -Destination (Join-Path $DeployDir "CustomUI") -Recurse -Force
Copy-Item -Path (Join-Path $ProjectDir "CustomWorld\*") -Destination (Join-Path $DeployDir "CustomWorld") -Recurse -Force

Write-Host "배포 완료: $DeployDir"
