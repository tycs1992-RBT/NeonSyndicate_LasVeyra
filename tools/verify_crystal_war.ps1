<# CW1 Crystal War proof launcher. Opens the existing project in its exact installed Unity version and starts the
   Crystal War proof route (Neon Syndicate > Acceptance > Verify Crystal War), which enters Play Mode in Free Roam,
   sieges every keep with debug requests and saves pictures plus proof.json in UserCaptures\CrystalWarProof.
   This launcher does not claim a test ran, activate a license, download an Editor, or modify source or saves. #>
[CmdletBinding()]
param([string]$UnityPath = '')
$ErrorActionPreference = 'Stop'
$CrystalWarProject = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$CrystalWarVersionFile = Join-Path $CrystalWarProject 'ProjectSettings\ProjectVersion.txt'
$CrystalWarVersionLine = Get-Content $CrystalWarVersionFile | Where-Object { $_ -match '^m_EditorVersion:\s*(\S+)' } | Select-Object -First 1
if (-not $CrystalWarVersionLine) { throw 'This folder has no readable Unity project version.' }
$CrystalWarVersion = ($CrystalWarVersionLine -split '\s+')[1]
$CrystalWarLock = Join-Path $CrystalWarProject 'Temp\UnityLockfile'
if (Test-Path $CrystalWarLock) {
    try { $CrystalWarStream = [IO.File]::Open($CrystalWarLock, 'Open', 'ReadWrite', 'None'); $CrystalWarStream.Close() }
    catch {
        Write-Host 'This project is already open. In that Unity window choose Neon Syndicate > Acceptance > Verify Crystal War.'
        Read-Host 'Press Enter to close this launcher'
        exit 0
    }
}
$CrystalWarCandidates = @()
if ($UnityPath) { $CrystalWarCandidates += $UnityPath }
if ($env:UNITY_EXE) { $CrystalWarCandidates += $env:UNITY_EXE }
if ($env:ProgramFiles) { $CrystalWarCandidates += (Join-Path $env:ProgramFiles "Unity\Hub\Editor\$CrystalWarVersion\Editor\Unity.exe") }
if ($env:APPDATA) {
    $CrystalWarHubFile = Join-Path $env:APPDATA 'UnityHub\secondaryInstallPath.json'
    if (Test-Path $CrystalWarHubFile) {
        try {
            $CrystalWarCustom = Get-Content $CrystalWarHubFile -Raw | ConvertFrom-Json
            if ($CrystalWarCustom -is [string]) { $CrystalWarCandidates += (Join-Path $CrystalWarCustom "$CrystalWarVersion\Editor\Unity.exe") }
        } catch { Write-Warning 'Unity Hub custom installation path could not be read.' }
    }
}
$CrystalWarEditor = $CrystalWarCandidates | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
if (-not $CrystalWarEditor) {
    Add-Type -AssemblyName System.Windows.Forms
    $CrystalWarPicker = New-Object System.Windows.Forms.OpenFileDialog
    $CrystalWarPicker.Title = "Select Unity $CrystalWarVersion Editor (Unity.exe)"
    $CrystalWarPicker.Filter = 'Unity Editor|Unity.exe'
    if ($CrystalWarPicker.ShowDialog() -ne [System.Windows.Forms.DialogResult]::OK) { Write-Host 'No Editor was selected. No test ran.'; exit 1 }
    $CrystalWarEditor = $CrystalWarPicker.FileName
}
$CrystalWarProductVersion = [Diagnostics.FileVersionInfo]::GetVersionInfo($CrystalWarEditor).ProductVersion
if (-not $CrystalWarProductVersion -or $CrystalWarProductVersion -notlike "$CrystalWarVersion*") {
    throw "The selected executable does not identify as Unity $CrystalWarVersion. Choose that exact version in Unity Hub; no project was opened."
}
$CrystalWarLogDir = Join-Path $CrystalWarProject 'Logs'
New-Item -ItemType Directory -Path $CrystalWarLogDir -Force | Out-Null
$CrystalWarLog = Join-Path $CrystalWarLogDir 'CrystalWarLauncher.log'
$CrystalWarArguments = @('-projectPath', ('"' + $CrystalWarProject + '"'), '-executeMethod', 'NeonSyndicate.Editor.CrystalWarProofWindow.OpenFromCommandLine', '-logFile', ('"' + $CrystalWarLog + '"'))
Start-Process -FilePath $CrystalWarEditor -ArgumentList $CrystalWarArguments | Out-Null
Write-Host 'Unity was asked to open the project and run the Crystal War proof route. Nothing has run until Unity shows it.'
Write-Host 'Pictures and proof.json appear in UserCaptures\CrystalWarProof. If compilation blocks it, keep the first red Unity Console error. The startup log is Logs\CrystalWarLauncher.log.'
