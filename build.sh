#!/bin/sh
# 윈도우에 들어 있는 C# 컴파일러만으로 만든다
set -e; cd "$(dirname "$0")"; D=${1:-build}; mkdir -p "$D"
F=C:/Windows/Microsoft.NET/Framework64/v4.0.30319; W=C:/Windows/System32/WinMetadata
MSYS_NO_PATHCONV=1 "$F/csc.exe" /nologo /codepage:65001 /o+ /target:winexe /platform:x64 /out:$D/VT2KoreanOverlay.exe \
 /r:$F/System.Runtime.WindowsRuntime.dll /r:$F/System.Runtime.dll /r:$F/System.Runtime.InteropServices.WindowsRuntime.dll /r:$F/System.Threading.Tasks.dll /r:$W/Windows.Foundation.winmd /r:$W/Windows.Graphics.winmd /r:$W/Windows.Media.winmd /r:$W/Windows.Globalization.winmd /r:$W/Windows.Storage.winmd /r:$W/Windows.Security.winmd \
 "src\\App.cs" "src\\Reader.cs" "src\\Capture.cs" "src\\Scene.cs" "src\\Matcher.cs" "src\\GameText.cs" "src\\Zstd.cs"
cp fonts/SongMyung-Regular.ttf "$D/"; for f in korean_base.tsv korean_extra.tsv korean_fix.tsv korean_terms.tsv; do [ -f $f ] && cp $f "$D/"; done; true
