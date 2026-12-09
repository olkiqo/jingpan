$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) { $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe' }
if (-not (Test-Path $csc)) { throw '找不到 .NET Framework C# 编译器 (csc.exe)。' }

$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force $dist | Out-Null
$src = Get-ChildItem (Join-Path $root 'src') -Filter *.cs | ForEach-Object { $_.FullName }
$refs = @(
  '/r:System.dll',
  '/r:System.Core.dll',
  '/r:System.Drawing.dll',
  '/r:System.Windows.Forms.dll',
  '/r:System.Web.Extensions.dll',
  '/r:System.Security.dll'
)

$out = Join-Path $dist '净界.exe'
& $csc /nologo /target:winexe /optimize+ /codepage:65001 /platform:anycpu `
  "/out:$out" "/win32icon:$(Join-Path $root 'assets\app.ico')" `
  "/win32manifest:$(Join-Path $root 'app.manifest')" `
  $refs $src
if ($LASTEXITCODE -ne 0) { throw "编译失败，退出码 $LASTEXITCODE" }

Copy-Item $out (Join-Path $dist 'JingPan.exe') -Force
Copy-Item (Join-Path $root 'README.md') (Join-Path $dist '使用说明.md') -Force -ErrorAction SilentlyContinue
Copy-Item (Join-Path $root 'LICENSE') (Join-Path $dist 'LICENSE') -Force -ErrorAction SilentlyContinue
Copy-Item (Join-Path $root 'LICENSE') (Join-Path $dist '版权声明.txt') -Force -ErrorAction SilentlyContinue

Write-Output "已生成：$out"
Get-Item $out | Select-Object FullName, Length, LastWriteTime
