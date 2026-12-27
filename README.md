![The Art of Deduction, Case 001: The Missing Hour](docs/banner.jpg)

# The Art of Deduction

A first-person detective investigation game built with Unity 6. Search a locked house, question three people, connect the evidence and prove what really happened.

**[Play the free Windows demo on itch.io](https://ali-stacktrace.itch.io/the-art-of-deduction)**

## The story

**Case 001: The Missing Hour**

Edward Blackwood has vanished from his own locked house. The police have an answer already: an intruder came through the study window some time after eleven.

The window does not agree. Neither does the clock.

Three people were close to Blackwood. Each of them is hiding something, and only one of them needed the police to believe the wrong hour.

## Screenshots

| | |
| --- | --- |
| ![The hall](docs/screenshots/hall.jpg) | ![The study](docs/screenshots/study.jpg) |
| ![Examining evidence](docs/screenshots/evidence.jpg) | ![Questioning a suspect](docs/screenshots/interview.jpg) |

![The archive](docs/screenshots/archive.jpg)

## Gameplay features

- **Evidence:** find 8 pieces of evidence, turn them in your hands and study their details.
- **Interrogations:** question 3 suspects. New questions open as you learn more, and lies can be confronted with evidence.
- **Deduction board:** connect exhibits to make 3 deductions. Wrong connections explain why they do not hold.
- **A real conclusion:** name the person, explain what happened and choose the proof for each claim.
- **Two endings**, depending on your reasoning.
- **Notebook, objectives and automatic saving.**

## Controls

| Key | Action |
| --- | --- |
| W A S D | Walk |
| Mouse | Look around |
| Shift | Walk faster |
| E | Use, read, open, talk |
| Tab | Notebook |
| B | Deduction board |
| Esc | Pause, or close a screen |
| Space | Skip a scene |

## Technologies

- **Unity 6.3 LTS** (6000.3.31f1) and **C#**
- **Universal Render Pipeline** with three quality levels
- **UI Toolkit** for every screen, styled with USS
- **Input System** for keyboard and mouse
- **ScriptableObjects** for evidence, suspects, deductions and the case itself
- **JSON** save files

## Technical highlights

- **Rules separate from the interface.** `DeductionEvaluator` and `FinalDeductionEvaluator` are plain C# classes with no UI code, so the case logic can be tested by itself.
- **Data-driven case.** Evidence, dialogue and deductions are assets, not hard-coded in the gameplay scripts.
- **One source of progress.** All progress goes through `GameState`, which raises one event when it changes and prevents duplicates.
- **Automated playtest.** `PlaytestBot` plays the whole case with a virtual keyboard and mouse. It makes 116 checks, including both endings and all 10,240 possible final answers. It is compiled out of the release build.
- **Scenes built from code.** Editor tools generate the materials, prefabs, case data and both scenes.

## Project structure

```text
Assets/
  Art/                Models, materials, textures and lighting
  Audio/              Music and sound effects
  Cinematics/         Camera sequences
  Editor/             Scene, case and build tools
  Prefabs/            Environment, evidence and player
  Scenes/             MainMenu and BlackwoodMansion
  ScriptableObjects/  Evidence, dialogue and deductions
  Scripts/
    Deduction/        Deduction board rules
    Dialogue/         Suspects and conversations
    Evidence/         Evidence data and inspection view
    Game/             Game flow, input, audio, saving, playtest bot
    Interaction/      Doors, drawers and usable objects
    Investigation/    Case database, objectives, final conclusion
    Player/           First-person controller and interaction
    UI/               All screens
  UI/                 Style sheet, fonts and thumbnails
Packages/             Unity package list
ProjectSettings/      Unity project settings
```

## Open the project

1. Clone the repository.
2. In Unity Hub, choose **Add project from disk** and select the folder.
3. Open it with Unity **6000.3.31f1**. The first import takes a few minutes.
4. Choose **Deduction > 2. Play From Main Menu**.

**Deduction > 4. Build Windows** makes a Windows build in `Builds/Windows`.

> **Spoiler warning:** the case files and the playtest bot contain the solution. Play the demo first.

## Credits

- **Project Creator:** ali.stacktrace
- **Characters:** built on the [MakeHuman](https://github.com/makehumancommunity/makehuman) base mesh and targets, CC0 1.0
- **Fonts:** IM Fell DW Pica and EB Garamond (SIL Open Font License 1.1), Special Elite and Homemade Apple (Apache License 2.0)
- **Engine:** made with Unity

The full licence texts are in [`Assets/Credits and Licences.txt`](Assets/Credits%20and%20Licences.txt).

## Use of generative AI

This game was made with extensive use of generative AI. The code, 3D models, textures, sound, music, story and dialogue were created with Claude by Anthropic.

## Licence

This source code is public so it can be viewed as part of a portfolio. No open-source licence is granted, and all rights are reserved. The fonts and the MakeHuman base mesh keep their own licences.
