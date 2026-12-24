# Contact sheet: powershell -File Art/sheet.ps1 <out.jpg> <columns> <width of one> <pictures...>
param($Out, [int]$Cols, [int]$W, [Parameter(ValueFromRemainingArguments=$true)]$Files)
Add-Type -AssemblyName System.Drawing
$H = [int]($W * 9 / 16); $rows = [Math]::Ceiling($Files.Count / $Cols)
$b = New-Object System.Drawing.Bitmap ($Cols * $W), ([int]($rows * $H)); $g = [System.Drawing.Graphics]::FromImage($b); $g.InterpolationMode = 'HighQualityBicubic'
$n = 0
foreach ($f in $Files) { $i = [System.Drawing.Image]::FromFile($f); $g.DrawImage($i, ($n % $Cols) * $W, [int][Math]::Floor($n / $Cols) * $H, $W, $H); $i.Dispose(); $n++ }
$b.Save($Out, [System.Drawing.Imaging.ImageFormat]::Jpeg)
