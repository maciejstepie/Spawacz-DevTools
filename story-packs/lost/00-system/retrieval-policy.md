# Episode-based retrieval policy

## Runtime inputs
- Player: Locke.
- Assistant perspective: Jack.
- Scenario episode: S02E01-S02E04.
- Cutoff: the start of the selected episode, exclusive of its events.

## Eligible knowledge
- Only profiles declaring `perspective: jack` are eligible.
- `## General info` is baseline knowledge, never a place for later spoilers.
- `## SxxEyy` or `## SxxEyy - Topic` records knowledge gained during that
  episode. Retrieve only entries earlier than the scenario episode.
- `known_after: SxxEyy` gates the entire profile, including General info.
- Unmarked editorial/source sections and old `Stage` headings are excluded.
- Files with unsupported prerequisite or spoiler-block metadata are excluded.
- The latest eligible episode entry and General info of Jack and the hatch
  form required context. Other eligible sections are keyword-ranked.

## Scenario files
Load only the selected episode-named file in `scenarios/`. It describes the
starting situation, not the rest of that episode. Include its text, role
instructions and selected notes within the shared 4,096-byte context budget.

## Limits
Date entries by what Jack learned, not what the audience saw. Keep reports,
beliefs and observations distinct. New player disclosures can change the
conversation, but do not authorize retrieving future episodes.

Saved story conversations without an episode must start afresh. Changing
episodes in an existing conversation would bring future knowledge backward.
Filtering cannot prevent a model from recalling spoilers in its own training.
