param(
    [string]$Version = "0.0.0"
)

$ErrorActionPreference = "Stop"

$RepoRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$ProjectPath = Join-Path $RepoRoot "DanmuHelper.csproj"
$ArtifactsDir = Join-Path $RepoRoot "artifacts"
$PublishDir = Join-Path $ArtifactsDir "publish"
$IssPath = Join-Path $RepoRoot "DanmuHelper.iss"
$WorkIss = Join-Path $ArtifactsDir "build.iss"
$OutputName = "DanmuHelper_Setup_v${Version}.exe"

$resolvedRoot = [System.IO.Path]::GetFullPath($RepoRoot)
$resolvedPublish = [System.IO.Path]::GetFullPath($PublishDir)
if (-not $resolvedPublish.StartsWith($resolvedRoot, [System.StringComparison]::OrdinalIgnoreCase)) {
    throw "拒绝清理工作区之外的目录: $resolvedPublish"
}

Write-Host "=== 1. dotnet publish ==="
New-Item -ItemType Directory -Force -Path $ArtifactsDir | Out-Null
if (Test-Path -LiteralPath $PublishDir) {
    Remove-Item -LiteralPath $PublishDir -Recurse -Force
}

dotnet publish $ProjectPath `
    -c Release `
    -r win-x64 `
    --self-contained true `
    -p:DebugType=none `
    -p:Version=$Version `
    -o $PublishDir

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish 失败，退出码: $LASTEXITCODE"
}

Write-Host "=== 2. 生成 Inno Setup 脚本 ==="
$iss = [System.IO.File]::ReadAllText($IssPath, [System.Text.UTF8Encoding]::new($false))
$iss = [regex]::Replace($iss, '#define MyAppVersion ".*"', { param($m) "#define MyAppVersion `"$Version`"" })
$iss = [regex]::Replace($iss, '#define MyPublishDir ".*"', { param($m) "#define MyPublishDir `"$PublishDir`"" })
$iss = [regex]::Replace($iss, '#define MyOutputDir ".*"', { param($m) "#define MyOutputDir `"$ArtifactsDir`"" })
$iss = [regex]::Replace($iss, '#define MyRepoRoot ".*"', { param($m) "#define MyRepoRoot `"$RepoRoot`"" })
[System.IO.File]::WriteAllText($WorkIss, $iss, [System.Text.UTF8Encoding]::new($false))

Write-Host "=== 3. 编译安装包 ==="
$IsccCandidates = @(
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe"
)
$Iscc = $IsccCandidates | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1

if (-not $Iscc) {
    $command = Get-Command iscc -ErrorAction SilentlyContinue
    if ($command) {
        $Iscc = $command.Source
    }
}

if (-not $Iscc) {
    Write-Host "ISCC not found, trying choco install..."
    choco install innosetup -y --no-progress
    $Iscc = "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
}

if (-not (Test-Path -LiteralPath $Iscc)) {
    throw "找不到 Inno Setup 编译器 ISCC.exe"
}

& $Iscc $WorkIss

if ($LASTEXITCODE -ne 0) {
    throw "Inno Setup 编译失败，退出码: $LASTEXITCODE"
}

$OutputPath = Join-Path $ArtifactsDir $OutputName
if (-not (Test-Path -LiteralPath $OutputPath)) {
    throw "安装包未生成: $OutputPath"
}

Write-Host "=== 完成: $OutputPath ==="
