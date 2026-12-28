param([string[]]$src,[string]$out,[string]$icon='',[string]$art='')
# -src 可以给几个文件，用逗号隔开，或者一个文件夹，里面的 .cs 全算上；-art 是一个文件夹，里面的画都装进 exe 里，名字就是文件名
$csc="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$a=@('/nologo','/target:winexe','/optimize','/codepage:65001','/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:System.Web.Extensions.dll',"/out:$out"); if($icon){ $a+="/win32icon:$icon" }; if($art){ Get-ChildItem -LiteralPath $art -File | ForEach-Object { $a+="/resource:$($_.FullName),$($_.BaseName)" } }; foreach($s in ($src -split ',')){ if(Test-Path -LiteralPath $s -PathType Container){ Get-ChildItem -LiteralPath $s -File -Filter *.cs | ForEach-Object { $a+=$_.FullName } } else { $a+=$s } }
& $csc $a; "exit $LASTEXITCODE"
