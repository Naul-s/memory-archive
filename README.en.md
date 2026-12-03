<div align="center">

# 추억 보관함

*The Memory Archive*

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

## How it's made

This is a solo project. A person sets the direction, looks at the results and says what to fix. Design drafts, script, code and art work are done together with [Claude Code](https://claude.com/claude-code).

## Credits

- Fonts: [Mulmaru](https://github.com/mushsooni/mulmaru) (Mushsooni), [Galmuri](https://github.com/quiple/galmuri) (quiple), both SIL OFL 1.1
- Script engine: [Ink](https://github.com/inkle/ink) (inkle)
- Music: Kevin MacLeod ([incompetech.com](https://incompetech.com), CC BY 4.0), Roskovair (CC0)
- Sound effects: [Kenney](https://kenney.nl) (CC0), Wikimedia Commons (CC0)

## License

All rights reserved. The code and script are public to read. Please ask before copying, redistributing or using them commercially.
