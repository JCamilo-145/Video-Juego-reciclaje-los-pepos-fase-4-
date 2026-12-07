# S.U.C.K.-3000 / R.E.V.A.

Educational 3D game about waste separation, made in Unity 6 (6000.6.6f1) for the course *Programación para Videojuegos* (213027A), UNAD. Team: **Los Pepos** (group 213027_12). Tutor: Gonzalo Andrés Barrera Rivera.

*Resumen: juego educativo en el que el jugador absorbe residuos y los deposita en el contenedor correcto para aprender a separarlos.*

## How to play

Absorb the waste around the level, choose the waste type in your backpack and deposit it in the matching bin. Deposit **80% of each waste type** before the timer runs out to win. A wrong deposit shows a message that explains which bin the waste belongs to and takes time away.

| Control (keyboard / gamepad) | Action |
| --- | --- |
| W A S D / Left stick | Move |
| Mouse / Right stick | Move the camera |
| Shift | Run |
| Space / A | Jump |
| Q / Y | Absorb nearby waste |
| 1-4, mouse wheel / LB and RB | Choose the waste type in the backpack |
| E / X | Deposit in the nearest bin |
| F1, F2, F3 | Choose the difficulty (Easy, Normal, Hard) |
| H / Back | Open or close the controls panel |
| R / A | Play again (end screen) |

## What is new in Stage 5

- Difficulty menu (Easy, Normal, Hard) and countdown timer.
- Goal of depositing 80% of each waste type, with a time penalty for wrong deposits.
- Victory and defeat screens with restart.
- Teaching messages (text and sound) that explain the correct bin, and a backpack label.
- Controls panel that pauses the game while it is open.
- Windows build published as a `.zip`.

## Main scripts (Stage 5)

| Script | What it does |
| --- | --- |
| `GameManager.cs` | Difficulty menu, timer, goal per waste type, victory and defeat screens. |
| `SortingBin.cs` | Bin logic: checks the selected type, accepts or rejects the deposit and raises events. |
| `TeachingFeedback.cs` | Wrong-deposit message and sound, and the backpack label. |
| `ControlsHelp.cs` | Controls panel, opened with H and shown at start. |

Earlier scripts: `WasteItem`, `BackpackInventory`, `VacuumAbsorber`, `BinCounterLabel`.

## Team and roles

| Member | Role |
| --- | --- |
| Juan Camilo Trujillo Candela | Unity programmer |
| Lina Fernanda Pantoja Moreno | Unity programmer |
| María Fernanda Cruz Baena | Player tests coordination, video |
| Ever Daniel Medina Martínez | Video presentation, documentation |

## Run the game (Windows)

1. Download the `.zip` from the link below and right-click, **Extract all**.
2. Open `Fase 3 - Proyecto Web.exe`.
3. If Windows shows a blue SmartScreen warning, click **More info** and then **Run anyway**.
4. Close the game with Alt + F4.

## Links

- Executable (.zip): https://drive.google.com/drive/folders/13UM5Asm8CI87BcPO7dDtk6VhZwwHw36q?usp=sharing
- E-portfolio: https://drive.google.com/drive/folders/1_-cxJ0BZdONTVon-N4Yb_QGxQMCu2NIH?usp=sharing
- Video: _add link_
- Public page (itch.io): _add link_

## Repository structure

- `REVA ETAPA 4/` – Stage 4 prototype.
- `REVA ETAPA 5/` – Stage 5 final project (Assets, Packages, ProjectSettings).