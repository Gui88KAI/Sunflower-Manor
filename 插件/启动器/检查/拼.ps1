param([string]$out,[int]$cols,[double]$scale,[string[]]$parts)
# 把几张图各裁一块拼在一起看：-parts "文件|x,y,宽,高" …
Add-Type -AssemblyName System.Drawing
$list=@($parts | ForEach-Object { $_ -split ';' } | Where-Object { $_ }); $cells=@(); foreach($p in $list){ $f,$r=$p -split '\|'; $n=$r -split ',' | ForEach-Object {[int]$_}; $cells+=,@($f,$n) }
$cw=[int]($cells[0][1][2]*$scale); $ch=[int]($cells[0][1][3]*$scale); $rows=[math]::Ceiling($cells.Count/$cols)
$b=New-Object Drawing.Bitmap ($cw*$cols+4*($cols-1)),($ch*$rows+4*($rows-1)); $g=[Drawing.Graphics]::FromImage($b); $g.InterpolationMode='HighQualityBicubic'; $g.Clear([Drawing.Color]::White)
for($i=0;$i -lt $cells.Count;$i++){ $m=[Drawing.Bitmap]::FromFile((Resolve-Path $cells[$i][0])); $n=$cells[$i][1]; $x=($i%$cols)*($cw+4); $y=[math]::Floor($i/$cols)*($ch+4); $g.DrawImage($m,(New-Object Drawing.Rectangle $x,$y,$cw,$ch),(New-Object Drawing.Rectangle $n[0],$n[1],$n[2],$n[3]),'Pixel'); $m.Dispose() }
$q=New-Object Drawing.Imaging.EncoderParameters 1; $q.Param[0]=New-Object Drawing.Imaging.EncoderParameter ([Drawing.Imaging.Encoder]::Quality),90L
$b.Save((Join-Path (Get-Location) $out),([Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object MimeType -eq 'image/jpeg'),$q)
