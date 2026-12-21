# Lost Knowledge Library

Local Markdown knowledge for Lost role-play. These are original,
partially verified summaries, not copied episode dialogue or a complete wiki.

The current character-selectable mode uses `pack.json` and `perspectives/`.
See [story pack instructions](../README.md) for the universal format. Ten
characters and selected episode starting points from seasons two through six
are available. Coverage is incomplete: only Jack, Locke, Desmond and Juliet
have initial later-season entries; other selectable perspectives currently
contain little or no knowledge beyond the beginning of season two. Many
characters and episodes are still missing. A custom situation is independent
of the selected episode.

## Files
- `02-characters/`: Jack-facing profiles and separate editorial character notes.
- `03-locations/the-swan.md`: Jack's discoveries about the hatch.
- `03-locations/`: additional episode-dated editorial location timelines.
- `05-mysteries/`: editorial mystery timelines and legacy stage notes.
- `scenarios/`: one starting situation per supported episode, with episode
  titles in the filenames, such as `S02E03 - Orientation.md`.
- `11-sources/`: source links and verification limitations.
- Other world, source and stage-policy files are editorial material.

The new location and mystery timelines are **not loaded** by the
character-selectable mode. Their `SxxEyy` headings date audience disclosure,
not universal character knowledge. They describe only the main television
timeline, not the season-six flash-sideways; they are partial source-based
notes, not an exhaustive set of locations, mysteries or episodes. The legacy
Jack-only mode still loads its existing Jack-specific Swan profile.
Later batches add locations including the beach camp, Beechcraft, Arrow,
statue, Kahana and Lamp Post, and cover the crash, healing, pregnancy and
Desmond's time experiences. These are editorial as well, not runtime context.
Further notes address Rousseau's camp, the sonar fence, Hydra Island,
the Others, DHARMA, polar bears and apparitions. Where a scene is violent,
notes retain relevant observed details without adding unsupported gore or
giving characters information they did not witness.
An inventory pass also adds the mass grave, decoy village, Pala Ferry,
Hydra runway, cliffside cave, Rose and Bernard's cabin, tunnels and the Line,
alongside notes on rules, Walt, lists and returning to the island. Many minor
and off-island places and individual episode details remain unauthored.

## Character format

```markdown
---
id: char_example
type: character
perspective: jack
---

# Character name

## General info
Baseline information Jack already knows. No later secrets.

## S01E01
What Jack personally learns during this episode.

## S02E01 - A new discovery
Further observations or things someone tells Jack, not omniscient facts.

## Sources
Episode references, links and verification limits.
```

Entries describe knowledge after their episode ends. Selecting **the start of
S02E01** includes earlier entries, not S02E01 itself. An optional front-matter
field `known_after: S02E01` hides the whole profile, including General info,
until a later episode. Desmond's profile uses this for Jack's recognition.

The following legacy format is used by older Jack-and-Locke chats. A character's private flashback
must not be put in Jack's notes unless he knows it. Label interpretations,
beliefs and reports instead of presenting them as independently verified canon.
Omitted episodes mean no authored entry, not that Jack experienced nothing.

The older `02-characters` profiles marked `perspective: character` and sections titled
`## Private SxxEyy` are editorial notes only: the current runtime does not
load them as character-selectable perspectives. Their episode labels identify
when the audience sees the information, not necessarily when it happened or
when the character learned it. A `known_after` gate can be conservative
rather than the exact episode Jack first learned a fact.

Character coverage is incomplete. Many season-one and season-two named
characters still need profiles and episode-by-episode research; existing
profiles are concise and are not complete biographies.

## Scenarios and retrieval

Legacy starting episodes: S02E01, S02E02, S02E03 and S02E04. Legacy scenario files
contain only the situation at the episode's beginning, not its future plot.
The selected scenario cannot be changed after a successful chat turn.

For legacy Jack-and-Locke chats, the app always includes General info and the latest eligible episode entry
from the Jack and hatch files. Keep those compact; use one entry per episode
in these two required files. Other eligible character entries are retrieved
by keyword relevance within the remaining budget. The total story context,
including scenario and role instructions, is limited to 4,096 UTF-8 bytes.
Editorial/source sections and old stage headings are not retrieved.

New character-selectable chats use only the selected speaker's file in
`perspectives/`. Its `## General info` is baseline knowledge before S02E01;
`## After s02e01` becomes available at S02E02 and later. Other characters'
private notes are not included. All eligible sections must fit the shared
4,096-byte story reserve. Later checkpoints are a partial selection rather
than a complete episode list. Season-six notes cover the main timeline only;
the flash-sideways is not included. Dead characters remain selectable for
invented scenarios, but their notes do not imply they survived.

At S02E01 Jack is above the opened shaft. At S02E02/S02E03 he recognizes
Desmond but has not learned the protocol. At S02E04 he knows the film,
108-minute routine and alarm, has seen a reset, and still questions the warning.
This intentionally replaces the earlier scene set partway through S02E03.

Keep the pack here on the repository drive; AppData is not required.
See the source index before distributing adapted wiki material. Filtered
notes improve grounding but do not guarantee faithful output from a local model.
