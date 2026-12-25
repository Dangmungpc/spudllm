# Dong goi ban phat hanh. Dung: dong_goi.ps1 -Engine <llama-bXXXX-bin-win-cpu-x64.zip tai tu github.com/ggml-org/llama.cpp/releases>
param([Parameter(Mandatory)][string]$Engine,[string]$Sha='5c2bda405827d5008c9ad68ef8bedfe6f562dd5f79974b495f0dbd98ff09da2b')
$ErrorActionPreference='Stop'; $g=$PSScriptRoot
if((Get-FileHash $Engine -Algorithm SHA256).Hash -ne $Sha){throw 'File llama.cpp sai ma SHA-256, khong dong goi'}
powershell -NoProfile -ExecutionPolicy Bypass -File "$g\build.ps1"; if($LASTEXITCODE){throw 'build loi'}
$ver=(Get-Item "$g\app\SpudLLM.exe").VersionInfo.FileVersion -replace '\.0$',''
$t="$g\release\SpudLLM"; if(Test-Path $t){Remove-Item $t -Recurse -Force}; New-Item -ItemType Directory "$t\engine","$t\ui" | Out-Null
$x="$env:TEMP\spud_engine"; if(Test-Path $x){Remove-Item $x -Recurse -Force}; Expand-Archive $Engine $x
$goc=(Get-ChildItem $x -Recurse -Filter llama-server.exe | select -First 1).DirectoryName
# chi lay bo may chat, khong lay cac cong cu khac cua llama.cpp
Copy-Item "$goc\llama-server.exe","$goc\*.dll" "$t\engine"; Get-ChildItem $x -Recurse -Filter 'LICENSE*' | Copy-Item -Destination "$t\engine"
Get-ChildItem "$t\engine\*" -Include ggml-rpc.dll,*-bench-impl.dll,llama-cli-impl.dll,llama-completion-impl.dll,llama-fit-params-impl.dll,llama-perplexity-impl.dll,llama-quantize-impl.dll | Remove-Item
Copy-Item "$g\giay-phep\LICENSE-llama.cpp" "$t\engine"
Copy-Item "$g\app\SpudLLM.exe","$g\Huong dan.txt","$g\LICENSE" $t; Copy-Item "$g\ui\index.html" "$t\ui"
$z="$g\release\SpudLLM-v$ver-win-x64.zip"; if(Test-Path $z){Remove-Item $z}; Compress-Archive $t $z
"$z  $([math]::Round((Get-Item $z).Length/1MB,1)) MB  sha256 $((Get-FileHash $z).Hash.ToLower())"