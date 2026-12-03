<div align="center">

# 추억 보관함

*The Memory Archive*

The lost-and-found at the end of the old building's first floor, where nobody ever comes back for anything.<br>
In this whole school, only three people can see you.

<sub>Pixel-art school romance visual novel · Unity 6 + Ink · coming to PC (Steam)</sub>

[한국어](README.md) · English

</div>

<br>

## The story

One school year, from spring to winter. You've just been put in charge of the lost-and-found, and you end up searching alongside three people who have each lost something.

Their names come from the seasons.

| Season | Name | |
|---|---|---|
| Spring | Haru Mizuki | Exchange student from a sister school in Japan. Learns Korean by making vocab cards. Hates phone calls, because you can't see faces |
| Summer | Kang Yeoreum | Class president, runs the 400m. Remembers everyone's name. Can't stand eating alone |
| Autumn | Baek Gaeul | Third-year, heads the library committee. Tells jokes with such a straight face nobody notices. Keeps a handwritten diary every day |
| | Bori | A stray cat who lives in the old building |

The game is written in Korean, with Japanese lines for Haru.

## How it plays

**You never choose who to go to.** Choices only ask how you treat the person in front of you. What builds up from that decides who you meet after school, and whose story you follow from autumn on. Some choices change which scene comes next.

**Haru's words show up only as you hear them at first.** Words you've learned in the story start showing their meaning one at a time. In the script it looks like this:

```ink
haru: 너는, 여기 <ja>[[とうばん=당번=touban]]</ja>. 그럼…… 당번. 불러요.
```

If you haven't learned `touban` yet, the screen shows 「とうばん」. Once you have, it shows 「당번」 (*the one on duty*). Learned words collect in a vocab notebook.

**Found items need the right moment.** The same item can lead to a different scene depending on when, and to whom, you hold it out.

```ink
* [수첩을 내민다 #give:wordbook_haru]
* [파란 우산을 내민다 #give:umbrella_blue]
```

**You can go back to a fork you've passed.** The flow map lets you replay from the start of the rainy season, the start of summer, and the fork at the end of summer.

| Ch. | Season | |
|---|---|---|
| 1 | Spring | Together |
| 2 | Rainy season | Together |
| 3 | Summer | Together |
| 4 | Autumn | One person's story |
| 5 | Winter | One person's story |

There are ten endings: three for each person, and one more.

## The screen

The game renders at 640×360 and only scales by whole numbers: ×3 at FHD, ×4 at QHD, ×6 at 4K, so pixels never blur. Text uses a 12px pixel font, and characters are drawn at about 100×140px and shown at ×2.

The UI isn't laid out in the editor. The `Game` component builds it in code, and there is only one scene file, `Main.unity`.

## The repository

```
game/Assets/Scripts/
  Core/        state, saves, script parsing, flow map, ending checks
  Runtime/     screens, dialogue box, staging, weather, audio
  Editor/      asset import rules, screen capture, auto-play
  Tests/       EditMode tests (including word-key and item-ID checks on the script)
  PlayTests/   PlayMode tests
game/Assets/Resources/Story/
               about 13,000 lines of Ink, plus vocab, lost-item and character-notebook JSON
art/
  pipeline/    generation recipes, pixel cleanup, palette snapping
  cg/          local fixes for CGs
  core/        lint and outline engine (Node)
tools/
  audio/       sound effect and ambience processing
  qa/          dialogue checks
```

Art, audio and fonts are not in this repository. Open it as is and you'll see labeled solid boxes where backgrounds and characters should be, but the game still plays from start to finish.

## Opening it

Open the `game/` folder in Unity 6000.6.8f1. Packages, including ink-unity-integration, download on first open. Open `Assets/Scenes/Main.unity` and press Play.

Run tests from the repository root:

```powershell
Unity.exe -batchmode -projectPath game -runTests -testPlatform EditMode -testResults Logs/tests.xml
```

EditMode tests also run after every script edit. They catch word keys and item IDs that don't exist.

## How the art is made

Character and CG sketches are drawn with a local ComfyUI, using only models whose outputs may be used commercially. PixelLab turns them into pixels, and scripts in `art/` do the finishing: removing stray pixels, snapping to the palette, adding a 1px outline.

Once a picture is picked, it isn't re-rolled. If an arm looks wrong or a face looks like someone else, only that part is masked, redrawn, and brought back to the original palette (`art/cg/repaint_local.py`). Expressions are made as separate face pieces and reused across every outfit.

The release build will disclose its use of AI-generated content, as Steam requires.

## How it's made

This is a solo project. A person sets the direction, looks at the results and says what to fix. Design drafts, script, code and art work are done together with [Claude Code](https://claude.com/claude-code).

## Credits

- Fonts: [Mulmaru](https://github.com/mushsooni/mulmaru) (Mushsooni), [Galmuri](https://github.com/quiple/galmuri) (quiple), both SIL OFL 1.1
- Script engine: [Ink](https://github.com/inkle/ink) (inkle)
- Music: Kevin MacLeod ([incompetech.com](https://incompetech.com), CC BY 4.0), Roskovair (CC0)
- Sound effects: [Kenney](https://kenney.nl) (CC0), Wikimedia Commons (CC0)

## License

All rights reserved. The code and script are public to read. Please ask before copying, redistributing or using them commercially.
