# Small pictures for the car screen and course screen. Run: powershell -File Art/make_thumbs.ps1 <scratch folder>
param($Scratch)
Add-Type -AssemblyName System.Drawing
$ui = Join-Path $PSScriptRoot '..\Assets\Resources\UI'
function Save-Crop($from, $to, $w, $h, $cx, $cy) {
  $i = [System.Drawing.Image]::FromFile($from); $k = [Math]::Max($w / $i.Width, $h / $i.Height)
  $b = New-Object System.Drawing.Bitmap $w, $h, ([System.Drawing.Imaging.PixelFormat]::Format24bppRgb); $g = [System.Drawing.Graphics]::FromImage($b); $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'
  $g.DrawImage($i, [single](($w - $i.Width * $k) * $cx), [single](($h - $i.Height * $k) * $cy), [single]($i.Width * $k), [single]($i.Height * $k))
  if ($to -like '*.jpg') {
    $c = [System.Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object { $_.MimeType -eq 'image/jpeg' }; $p = New-Object System.Drawing.Imaging.EncoderParameters 1
    $p.Param[0] = New-Object System.Drawing.Imaging.EncoderParameter ([System.Drawing.Imaging.Encoder]::Quality), 90L; $b.Save($to, $c, $p)
  } else { $b.Save($to) }
  $g.Dispose(); $b.Dispose(); $i.Dispose()
}
$n = 0
foreach ($skin in 'Original','Akatsuki','Wangan','Kitsune','Sakura','Matcha','Koi','Raijin','Oni','Seigaiha','Kintsugi','Vapor','Ronin') { Save-Crop "$Scratch\skins\view_${skin}_front.png" "$ui\Cars\Car_$n.png" 256 224 0.5 0.55; $n++ }
foreach ($b in 'Hayate','Tetsu','Tsubame','Kuma') { 0..11 | ForEach-Object { Save-Crop "$Scratch\bodies\${b}_${_}_front.png" "$ui\Cars\${b}_$_.png" 256 224 0.5 0.55 } }
$t = @{ sakura = 'sakura'; undersea = 'underwater'; warehouse = 'warehouse'; satoyama = 'countryside' }
foreach ($c in $t.Keys) { Save-Crop "$Scratch\tracks\$($t[$c]).png" "$ui\Courses\$c.jpg" 1920 1080 0.5 0.5 }
Save-Crop (Join-Path $PSScriptRoot '..\Logs\auto-1-0.png') "$ui\Courses\shibuya.jpg" 1920 1080 0.5 0.5
