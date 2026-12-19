# Lost Knowledge Library

Local Markdown knowledge for playing Locke opposite Jack. These are original,
partially verified summaries, not copied episode dialogue or a complete wiki.

## Files
- `02-characters/`: Jack-facing profiles of Jack, Locke and Desmond.
- `03-locations/the-swan.md`: Jack's discoveries about the hatch.
- `scenarios/`: one starting situation per supported episode, with episode
  titles in the filenames, such as `S02E03 - Orientation.md`.
- `11-sources/`: source links and verification limitations.
- Other world, mystery, source and stage-policy files are legacy editorial
  material. Stage-only notes are not used by the episode-based loader.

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

The app's current perspective is always Jack. A character's private flashback
must not be put in Jack's notes unless he knows it. Label interpretations,
beliefs and reports instead of presenting them as independently verified canon.
Omitted episodes mean no authored entry, not that Jack experienced nothing.

## Scenarios and retrieval

Supported starting episodes: S02E01, S02E02, S02E03 and S02E04. Scenario files
contain only the situation at the episode's beginning, not its future plot.
The selected scenario cannot be changed after a successful chat turn.

The app always includes General info and the latest eligible episode entry
from the Jack and hatch files. Keep those compact; use one entry per episode
in these two required files. Other eligible character entries are retrieved
by keyword relevance within the remaining budget. The total story context,
including scenario and role instructions, is limited to 4,096 UTF-8 bytes.
Editorial/source sections and old stage headings are not retrieved.

At S02E01 Jack is above the opened shaft. At S02E02/S02E03 he recognizes
Desmond but has not learned the protocol. At S02E04 he knows the film,
108-minute routine and alarm, has seen a reset, and still questions the warning.
This intentionally replaces the earlier scene set partway through S02E03.

Keep the pack here on the repository drive; AppData is not required.
See the source index before distributing adapted wiki material. Filtered
notes improve grounding but do not guarantee faithful output from a local model.
