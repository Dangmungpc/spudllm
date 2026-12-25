# Dung SpudLLM.exe bang csc co san trong Windows. Ra: app\
$g=$PSScriptRoot; $a="$g\app"; New-Item -ItemType Directory -Force "$a\ui" | Out-Null
Add-Type -AssemblyName System.Drawing
# bieu tuong: khung chat xanh, dau nhay go chu
$b=New-Object Drawing.Bitmap 256,256; $d=[Drawing.Graphics]::FromImage($b); $d.SmoothingMode='AntiAlias'
$p=New-Object Drawing.Drawing2D.GraphicsPath; $p.AddArc(16,24,72,72,180,90);$p.AddArc(168,24,72,72,270,90);$p.AddArc(168,128,72,72,0,90);$p.AddLine(128,200,72,240);$p.AddLine(72,240,76,200);$p.AddArc(16,128,72,72,90,90);$p.CloseFigure()
$d.FillPath((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(20,110,90))),$p)
$d.FillRectangle([Drawing.Brushes]::White,64,84,88,16);$d.FillRectangle([Drawing.Brushes]::White,64,124,56,16);$d.FillRectangle([Drawing.Brushes]::White,164,76,16,72);$d.Dispose()
$m=New-Object IO.MemoryStream; $b.Save($m,[Drawing.Imaging.ImageFormat]::Png); $n=$m.ToArray()
$w=New-Object IO.BinaryWriter ([IO.File]::Create("$g\src\logo.ico")); $w.Write([uint16]0);$w.Write([uint16]1);$w.Write([uint16]1);$w.Write([byte[]](0,0,0,0));$w.Write([uint16]1);$w.Write([uint16]32);$w.Write([uint32]$n.Length);$w.Write([uint32]22);$w.Write($n);$w.Close()
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 "/win32icon:$g\src\logo.ico" "/out:$a\SpudLLM.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll "$g\src\SpudLLM.cs"
if($LASTEXITCODE){exit 1}
Copy-Item "$g\ui\index.html" "$a\ui\" -Force
'OK '+(Get-Item "$a\SpudLLM.exe").Length
