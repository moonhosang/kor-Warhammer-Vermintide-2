# Warhammer: Vermintide 2 (Steam) - Korean subtitle overlay 1.2.12
# This file only starts the installer. Everything else is readable C# source (setup.cs and the overlay itself), compiled here with the C# compiler that Windows already has.
# No modules, no runtimes, nothing else is installed.
$ErrorActionPreference = 'Stop'
$ver = '1.2.12'
$hash = @{
    'App.cs' = 'E674B6024E976C76D63B7BE0A40ADBD5D05621BB3DC4AF80BD5DE142473AC9F2'
    'Reader.cs' = '9195B5954F47DC183E85D3461D6CE57FA6BFA8FD5EED90C73212709EEBA8585E'
    'Capture.cs' = 'DCD6BCCE3B096F1DFAAFB643D2D2F1FDB7F0B7B6B72C9675FA3F20EC429D788B'
    'Scene.cs' = 'FAB6E51A684D1FB3E38B8DBF88AFE4ECBC7E02104382345ECE24077AFE54A94C'
    'Matcher.cs' = '78B4C8982B49446603ED292B886453EADBFE0569907B19FE6E8354DB038B812F'
    'GameText.cs' = '4126F55D507FDADD3F9CB17C5F05919B949AC61DC27201D982D557D265B8131A'
    'Zstd.cs' = '76268AFEEA0AD0C4A2467BBBA3AB04B14D31FB98D35EF1FED98AE65F6057452F'
    'setup.cs' = '367EE3CB7979510474A31B2245CC2CE67313914D354432BEDE0E5852170D06E0'
    'SongMyung-Regular.ttf' = '7F90AB20250911560212CC5819C7B205F9C6644BB96B65095D89FCAE096BBF58'
    'OFL-SongMyung.txt' = '1A11B8E31EF8BDEA9FAA3BE6E649B0D98FCB27AFBA876E0D548F493C040DDD25'
    'korean_base.tsv' = 'DC429CA5CF15487E93A754102F5D3C8CCC8B88E0E73B8EE5F75EFB7DCAC2290D'
    'korean_extra.tsv' = 'BDF948172B2D16B3220D7B0445DF38C306FE691DFD1052433398E568D473C19F'
    'korean_fix.tsv' = '5A7B901D9C90FBC6DDBB9C791AE918E6235A5640D944CC8DC2E032295E256DB3'
    'korean_terms.tsv' = '6E0165C16D8D74C0114906BE738E0B005E773616DD76F76172385179991126C1'
    'README.txt' = '217453DBF0205C063791D06250AA6AF4787CC6907DC007C56F4F755E720E860D'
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
