# Warhammer: Vermintide 2 (Steam) - Korean subtitle overlay @VER@
# This file only starts the installer. Everything else is readable C# source (setup.cs and the overlay itself), compiled here with the C# compiler that Windows already has.
# No modules, no runtimes, nothing else is installed.
$ErrorActionPreference = 'Stop'
$ver = '@VER@'
$hash = @{
@HASH@
}
$url = "https://github.com/moonhosang/kor-Warhammer-Vermintide-2/raw/main/VT2_Korean_Overlay.zip"
function Get-Sha($p) { $s = [Security.Cryptography.SHA256]::Create(); $f = [IO.File]::OpenRead($p); try { [BitConverter]::ToString($s.ComputeHash($f)).Replace('-', '') } finally { $f.Close() } }
$dir = $PSScriptRoot
if (-not $dir -or -not (Test-Path -LiteralPath (Join-Path $dir 'setup.cs'))) {
    $dir = Join-Path ([IO.Path]::GetTempPath()) "vt2ko-$ver"
    [void][IO.Directory]::CreateDirectory($dir)
    try { [Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]3072 } catch { }
    $ok = Test-Path -LiteralPath (Join-Path $dir 'install.ps1')
    foreach ($n in $hash.Keys) { $p = Join-Path $dir $n; if (-not (Test-Path -LiteralPath $p) -or (Get-Sha $p) -ne $hash[$n]) { $ok = $false } }
    if (-not $ok) {
        Write-Host "Downloading Korean overlay $ver (about 3 MB) ..."
        $zip = Join-Path $dir 'patch.zip'
        try {
            $w = New-Object Net.WebClient
            try { $w.Proxy.Credentials = [Net.CredentialCache]::DefaultCredentials } catch { }
            $w.DownloadFile($url, $zip)
            # ZipFile is part of .NET 4.5, which comes with Windows 8
            Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
            $z = [IO.Compression.ZipFile]::OpenRead($zip)
            try { foreach ($e in $z.Entries) { if ($hash.ContainsKey($e.Name) -or $e.Name -eq 'install.ps1') { [IO.Compression.ZipFileExtensions]::ExtractToFile($e, (Join-Path $dir $e.Name), $true) } } } finally { $z.Dispose() }
            [IO.File]::Delete($zip)
        }
        catch { Write-Host "Download failed: $($_.Exception.Message)" -ForegroundColor Red; Write-Host "Get the zip file from https://github.com/moonhosang/kor-Warhammer-Vermintide-2 and run the .cmd file in it."; return }
    }
}
foreach ($n in $hash.Keys) { if ((Get-Sha (Join-Path $dir $n)) -ne $hash[$n]) { Write-Host "$n is damaged. Please download it again." -ForegroundColor Red; return } }
# PowerShell 6+ has no Windows Forms by default, so hand over to the one built into Windows
if ($PSVersionTable.PSVersion.Major -gt 5) { & "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -ExecutionPolicy Bypass -File (Join-Path $dir 'install.ps1') @args; return }
if (-not ('VT2Ko.Setup' -as [type])) {
    $src = [IO.File]::ReadAllText((Join-Path $dir 'setup.cs'), [Text.Encoding]::UTF8)
    Add-Type -TypeDefinition $src -ReferencedAssemblies System.Windows.Forms, System.Drawing
}
$rc = [VT2Ko.Setup]::Run($dir, $ver, [string[]]$args)
if ($args.Count) { exit $rc }
