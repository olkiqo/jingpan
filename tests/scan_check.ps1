$dll = 'C:\Users\peshi\Documents\deepseek-harness\default-workspace\jingpan\dist\JingPan.Core.dll'
[Reflection.Assembly]::Load([IO.File]::ReadAllBytes($dll)) | Out-Null
$s = [JingPan.Rules]::Scan()
Write-Host ("findings=" + $s.Findings.Count + " selected=" + $s.SelectedCount + " total=" + [JingPan.Fmt]::Bytes($s.TotalSize) + " admin=" + $s.IsAdmin)
foreach ($f in $s.Findings) {
    $admin = if ($f.RequiresAdmin) { ' [需管理员]' } else { '' }
    Write-Host ("  " + $f.Vendor + " / " + $f.Title + " :: " + $f.SizeLabel + " :: " + $f.RiskLabel + $admin + " :: default=" + $f.Selected + " :: actions=" + $f.Actions.Count)
}
