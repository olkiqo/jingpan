$ErrorActionPreference = 'Stop'
$root = 'C:\Users\peshi\Documents\deepseek-harness\default-workspace\jingpan'
$dll = Join-Path $root 'dist\JingPan.Core.dll'
$data = Join-Path $root 'tests\_hostdata'
if (Test-Path $data) { Remove-Item $data -Recurse -Force -ErrorAction SilentlyContinue }
New-Item -ItemType Directory -Force $data | Out-Null
$env:JINGPAN_DATA_DIR = $data

$asmBytes = [IO.File]::ReadAllBytes($dll)
[Reflection.Assembly]::Load($asmBytes) | Out-Null

$fails = 0
function Check($ok, $what) {
    if ($ok) { Write-Host "PASS  $what" } else { Write-Host "FAIL  $what"; $script:fails++ }
}

# ---------- fixture ----------
$base = Join-Path $data 'fixture'
$fake = Join-Path $base 'Vendor\module\FakeViewer'
$keep = Join-Path $base 'Vendor\module\Keep'
New-Item -ItemType Directory -Force $fake | Out-Null
New-Item -ItemType Directory -Force $keep | Out-Null
[IO.File]::WriteAllBytes((Join-Path $fake 'viewer.exe'), (New-Object byte[] 4096))
[IO.File]::WriteAllText((Join-Path $keep 'keep.txt'), 'keep')

$ext = '.jingpanhosttest'
$prog = 'QuarkHTM.jingpanhosttest'
$classKey = "HKEY_CURRENT_USER\Software\Classes\$ext"
$progKey = "HKEY_CURRENT_USER\Software\Classes\$prog"
$fileExts = "HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\$ext"
[JingPan.Reg]::SetValue($classKey, $null, $prog)
[JingPan.Reg]::SetValue("$fileExts\UserChoice", 'ProgID', $prog)
[JingPan.Reg]::SetValue("$fileExts\UserChoice", 'Hash', 'TESTHASH')
[JingPan.Reg]::SetValue("$progKey\shell\open\command", $null, '"C:\Fake\quark.exe" "%1"')
Check ([JingPan.Reg]::KeyExists($progKey)) 'registry fixture created'

# ---------- finding ----------
$f = New-Object JingPan.Finding
$f.Id = 'host.viewer'
$f.Vendor = '百度网盘'
$f.VendorKey = 'baidu'
$f.Title = 'Host Fake Viewer'
$f.Risk = [JingPan.Risk]::Recommended
$f.Selected = $true
$f.Path = $fake
$count = 0
$f.Size = [JingPan.Fs]::Measure($fake, [ref]$count)
$f.FileCount = $count

$del = [JingPan.CleanAction]::new([JingPan.ActionKind]::DeletePath, $fake); $del.GuardRoot = $base
$lock = [JingPan.CleanAction]::new([JingPan.ActionKind]::LockPath, $fake); $lock.GuardRoot = $base
$assoc = [JingPan.CleanAction]::new([JingPan.ActionKind]::RestoreAssociation, $ext, $prog)
$delProg = [JingPan.CleanAction]::new([JingPan.ActionKind]::DeleteRegistryKey, $progKey)
$f.Actions.Add($del); $f.Actions.Add($lock); $f.Actions.Add($assoc); $f.Actions.Add($delProg)

$list = New-Object 'System.Collections.Generic.List[JingPan.Finding]'
$list.Add($f)
$opts = New-Object JingPan.CleanOptions
$opts.LockComponents = $true
$opts.RestoreAssociations = $true

$report = [JingPan.Cleaner]::Clean($list, $opts, $null)
Check ($report.ErrorCount -eq 0) ("clean no errors (" + ($report.Errors -join '; ') + ")")
Check (-not (Test-Path (Join-Path $fake 'viewer.exe'))) 'payload removed'
Check (Test-Path (Join-Path $keep 'keep.txt')) 'sibling preserved'
Check (Test-Path (Join-Path $fake 'JingPan.lock')) 'anti-reinstall lock file created'
$denied = $false
try { [IO.Directory]::Delete($fake, $true) } catch { $denied = $true }
Check $denied 'locked dir cannot be deleted'
Check ($null -eq [JingPan.Reg]::GetValue("$fileExts\UserChoice", 'ProgID')) 'UserChoice removed (real reg)'
Check ($null -eq [JingPan.Reg]::GetValue($classKey, $null)) 'hijacked class default removed (real reg)'
Check (-not [JingPan.Reg]::KeyExists($progKey)) 'hijacked ProgID removed (real reg)'

# ---------- restore ----------
$sessions = [JingPan.Quarantine]::ListSessions()
$manifest = $null
foreach ($m in $sessions) { if ($m.Id -eq $report.SessionId) { $manifest = $m } }
Check ($null -ne $manifest) 'manifest listed'
if ($manifest) {
    $rr = [JingPan.Quarantine]::Restore($manifest)
    Check ($rr.Errors -eq 0) ("restore no errors (" + ($rr.Messages -join '; ') + ")")
    Check (Test-Path (Join-Path $fake 'viewer.exe')) 'payload restored'
    Check (-not (Test-Path (Join-Path $fake 'JingPan.lock'))) 'lock file removed'
    Check ($null -ne [JingPan.Reg]::GetValue("$fileExts\UserChoice", 'ProgID')) 'UserChoice restored (real reg)'
    Check ($null -ne [JingPan.Reg]::GetValue($classKey, $null)) 'class default restored (real reg)'
}

# ---------- quarantine delete ----------
$fake2 = Join-Path $base 'Vendor\module\Junk2'
New-Item -ItemType Directory -Force $fake2 | Out-Null
[IO.File]::WriteAllText((Join-Path $fake2 'junk.bin'), 'junk')
$f2 = New-Object JingPan.Finding
$f2.Id = 'host.junk2'; $f2.Vendor = '夸克'; $f2.VendorKey = 'quark'; $f2.Title = 'Junk2'
$f2.Risk = [JingPan.Risk]::Recommended; $f2.Selected = $true; $f2.Path = $fake2
$a2 = [JingPan.CleanAction]::new([JingPan.ActionKind]::DeletePath, $fake2); $a2.GuardRoot = $base
$f2.Actions.Add($a2)
$list2 = New-Object 'System.Collections.Generic.List[JingPan.Finding]'
$list2.Add($f2)
$report2 = [JingPan.Cleaner]::Clean($list2, $opts, $null)
Check (-not (Test-Path $fake2)) 'second payload removed'
$m2 = $null
foreach ($m in [JingPan.Quarantine]::ListSessions()) { if ($m.Id -eq $report2.SessionId) { $m2 = $m } }
Check ($null -ne $m2) 'second manifest found'
if ($m2) {
    [JingPan.Quarantine]::Delete($m2)
    Check ($null -eq ([JingPan.Quarantine]::ListSessions() | Where-Object { $_.Id -eq $report2.SessionId })) 'quarantine session deleted'
}

Write-Host ""
Write-Host ("fallbacks: jpg=" + [JingPan.Assoc]::FallbackFor('.jpg') + " mkv=" + [JingPan.Assoc]::FallbackFor('.mkv') + " pdf=" + [JingPan.Assoc]::FallbackFor('.pdf'))

# ---------- cleanup ----------
[JingPan.Fs]::RemoveLock($fake) | Out-Null
try { [JingPan.Reg]::DeleteKeyTree("HKEY_CURRENT_USER\Software\Classes\$ext") } catch { }
try { [JingPan.Reg]::DeleteKeyTree($progKey) } catch { }
try { [JingPan.Reg]::DeleteKeyTree("HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\$ext") } catch { }
try { [JingPan.Fs]::DeleteDirectoryForce($base) } catch { }
try { [JingPan.Fs]::DeleteDirectoryForce($data) } catch { }

if ($fails -eq 0) { Write-Host 'ALL PASS' } else { Write-Host "$fails FAILURE(S)" }
exit $fails
