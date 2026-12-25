# How the five cars are made

Source: one Tripo model per car in `tripo/` (`<Car>.glb`, and the sharpened `Tetsu_4k.glb`).

`race_shapes/` makes the 60,000 triangle race cars and sorts their paint into parts (white, red, glass, lamps, jets, trim).

The other scripts make the final look:

1. `fine_car.py`: the finer 200,000 triangle car for the car screen
2. `names.ps1`: the name on each side
3. `chain.ps1 -kind race|show -cars Ryusei,Hayate`: smooths the surface and paints it (`surface_all.py`, `paint_all.py`)
4. `skins_all.py race|show`: the twelve painted Ryusei skins (after `chain.ps1`)
5. `preview.py race|show Hayate`: a flat picture to check the paint

The results are copied by hand to `Assets/Resources/Car` (race) and `Assets/Resources/Car/Show` (car screen).
The scripts have fixed paths under `D:/Cowork`; change those on another computer.
