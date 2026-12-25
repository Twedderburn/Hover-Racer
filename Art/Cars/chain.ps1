# one car, all steps.  chain.ps1 -kind race|show -cars a,b
param([string]$kind,[string[]]$cars)
$M='D:\Cowork\HoverRacerDev\cars4k'; $R='C:\Program Files\Blender Foundation\Blender 5.2'; $py="$R\5.2\python\bin\python.exe"; $env:PYTHONDONTWRITEBYTECODE='1'; $env:KIND=$kind
foreach($car in $cars){ $env:CAR=$car; $t=Get-Date
 if($kind -eq 'show' -and $car -ne 'Tetsu'){ & $py "$M\classify.py" $car save 2>&1 | % {"$_"}; & "$R\blender.exe" -b --factory-startup --python "$M\export_car.py" 2>&1 | % {"$_"} | Select-String '^##|Error|line \d' | % Line }
 & "$R\blender.exe" -b --factory-startup --python "$M\surface_all.py" 2>&1 | % {"$_"} | Select-String '^##|Error|line \d' | % Line
 & $py "$M\paint_all.py" $car $kind 2>&1 | % {"$_"}
 "== $car $kind $([int]((Get-Date)-$t).TotalSeconds) s" }
exit 0
