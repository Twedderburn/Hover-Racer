param($In, $Out)
Add-Type -AssemblyName System.Drawing
$maps = Get-Content $In -Raw | ConvertFrom-Json
$S = 480; $cols = [Math]::Min(3, $maps.Count); $rows = [Math]::Ceiling($maps.Count / $cols)
$b = New-Object Drawing.Bitmap ($S * $cols), ($S * $rows); $g = [Drawing.Graphics]::FromImage($b); $g.SmoothingMode = 'AntiAlias'; $g.Clear([Drawing.Color]::White)
$font = New-Object Drawing.Font 'Arial', 11; $big = New-Object Drawing.Font 'Arial', 15
for ($n = 0; $n -lt $maps.Count; $n++) {
  $m = $maps[$n]; $p = $m.pts; $x0 = 1e9; $x1 = -1e9; $y0 = 1e9; $y1 = -1e9
  for ($i = 0; $i -lt $p.Count; $i += 2) { $x0 = [Math]::Min($x0, $p[$i]); $x1 = [Math]::Max($x1, $p[$i]); $y0 = [Math]::Min($y0, $p[$i+1]); $y1 = [Math]::Max($y1, $p[$i+1]) }
  $k = ($S - 70) / [Math]::Max($x1 - $x0, $y1 - $y0); $ox = ($n % $cols) * $S + 30; $oy = [Math]::Floor($n / $cols) * $S + 40
  $q = for ($i = 0; $i -lt $p.Count; $i += 2) { New-Object Drawing.PointF ($ox + ($p[$i] - $x0) * $k), ($oy + ($y1 - $p[$i+1]) * $k) }
  $g.DrawLines((New-Object Drawing.Pen ([Drawing.Color]::SteelBlue), (64 * $k)), [Drawing.PointF[]]$q)
  foreach ($l in $m.labels) { $g.DrawString($l[2], $font, [Drawing.Brushes]::Red, [single]($ox + ($l[0] - $x0) * $k - 7), [single]($oy + ($y1 - $l[1]) * $k - 8)) }
  $g.DrawString($m.title, $big, [Drawing.Brushes]::Black, [single]$ox, [single]($oy - 36))
}
$b.Save($Out)
