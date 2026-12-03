<div align="center">

# 🏷️ Chueok Bogwanham — *The Memory Archive*

**A story that begins at a lost-and-found nobody ever visits, on the first floor of the old school building**

Pixel-art school romance visual novel · an emotional ending with a twist

[한국어](README.md) · **English**

![Unity](https://img.shields.io/badge/Unity-6000.6-black?logo=unity)
![Ink](https://img.shields.io/badge/Script-Ink-5b4a8b)
![C#](https://img.shields.io/badge/C%23-URP%202D-239120?logo=csharp)
![Python](https://img.shields.io/badge/Art%20pipeline-Python-3776AB?logo=python&logoColor=white)
![Platform](https://img.shields.io/badge/Target-PC%20(Steam)-1b2838?logo=steam)
![Status](https://img.shields.io/badge/Status-In%20development-orange)

</div>

---

## 📖 About

Spring. The lost-and-found room on the first floor of the old building. In this whole school, only three people can see you.
Three girls who have each lost something, one cat, and a year of seasons.
As you help them find what they lost, what *you* lost slowly comes into view.

| | Name | In a line |
|:-:|---|---|
| 🌸 | **Haru Mizuki** | An exchange student from a sister school in Japan, learning Korean one vocabulary card at a time |
| ☀️ | **Kang Yeoreum** | Class president and track athlete. Always the first to reach out |
| 🍂 | **Baek Gaeul** | Third-year head of the library committee. Jokes with a straight face and keeps a handwritten diary every day |
| 🐈 | **Bori** | A stray cat living in the old building |

> ⚠️ Spoiler warning: the Ink script in `game/Assets/Resources/Story/` contains the story's endings.

The game itself is written in Korean (with Japanese lines for Haru).

## ✨ Features

- **Choices that never pick a person.** You choose *how* to treat someone, not *who* to go to. Afternoon scenes and routes branch on their own, based on the feelings you've built up.
- **Listening.** Haru's Japanese appears only as you hear it at first. As the story goes on, the words you've learned start showing their meaning one by one.
- **Handing back.** Returning a found item at the right moment changes how a route ends.
- **Flow map.** See every fork at a glance, and go back to a past fork to walk a different path.
- **10 endings.** Three endings per route, plus one true ending.
- **640×360 pixel canvas**, scaled only by whole numbers (×3 FHD, ×4 QHD, ×6 4K) so pixels never blur.

## 🗂️ Repository layout

```
game/        Unity project
  Assets/Scripts/          Runtime (C#), editor tools, EditMode & PlayMode tests
  Assets/Resources/Story/  Ink script and data (vocabulary, lost items, character notebook)
art/         Pixel-art pipeline (Python/Node): generation recipes, cleanup, palettes, CG fixes
tools/       Audio processing and dialogue QA tools
```

> ⚠️ **Art, audio and font files and the design docs are not included in this repository.** Only code and script are public.
> Without the assets, backgrounds, characters and CGs show up as labeled solid boxes (the game still plays through).

## 🛠️ Tech stack

| Area | Used |
|---|---|
| Engine | Unity 6000.6.8f1, 2D URP |
| Script | [Ink](https://github.com/inkle/ink) + ink-unity-integration |
| UI | Built in code (`Game` component), single scene (`Main.unity`) |
| Tests | Unity Test Framework (EditMode, including checks for word keys and item IDs in the script; PlayMode) |
| Art | ComfyUI (local) illustration → PixelLab pixel conversion → palette and outline cleanup in Python |
| Fonts | Mulmaru, Galmuri (SIL OFL) |

## 🚀 Opening the project

1. Install Unity **6000.6.8f1**.
2. Open the `game/` folder as a project in Unity Hub. Packages (including ink-unity-integration) download automatically.
3. Open `Assets/Scenes/Main.unity` and press Play.

Command-line tests (from the repository root):

```powershell
Unity.exe -batchmode -projectPath game -runTests -testPlatform EditMode -testResults Logs/tests.xml
```

## 🎨 Art pipeline

Character art and CGs start from external AI tools and are finished in code.

1. **Source illustration**: local ComfyUI (only models whose outputs allow commercial use)
2. **Pixel conversion**: PixelLab
3. **Cleanup**: `art/pipeline/pixclean.py` and friends remove stray pixels, snap to the palette, and add a 1px outline
4. **Local fixes**: approved art stays locked; only the flawed part is masked and redrawn (`art/cg/repaint_local.py`)

> The release build will disclose its use of AI-generated content, as Steam requires.

## 🤝 How it's made

A solo project built with AI: a human handles planning and feedback, while [Claude Code](https://claude.com/claude-code) drafts the design, writes the scenario, and does the code and art work.
The design docs, working rules and agent/skill definitions are kept private because they are full of spoilers.

## 📄 License

All rights reserved. The code and script in this repository are public for viewing only; copying, redistribution or commercial use requires permission.
Sources and licenses for the fonts and audio are listed in credit files inside each asset folder (private, along with the assets).
