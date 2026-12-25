# Bien dich + chay phan thu tai file
$g=Split-Path $PSScriptRoot; $o="$env:TEMP\spud_thu.exe"
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /codepage:65001 /main:SpudLLM.ThuTai "/out:$o" /r:System.Windows.Forms.dll /r:System.Drawing.dll "$g\src\SpudLLM.cs" "$PSScriptRoot\ThuTai.cs"
if($LASTEXITCODE){exit 1}
[Console]::OutputEncoding=[Text.Encoding]::UTF8
& $o; exit $LASTEXITCODE
