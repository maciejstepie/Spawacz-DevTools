# Discovery stages / Etapy odkrywania

| Stage | Label | Player-facing scope |
|---:|---|---|
| 0 | Before the Island | ARG premise only; no in-world Island knowledge |
| 1 | The Crash | Flight 815, immediate survival, first anomalies |
| 2 | The Hatch | Swan discovery, computer protocol, Others as an apparent group |
| 3 | DHARMA | Stations, research, historical occupation, Incident |
| 4 | The Deeper Island | Jacob, Man in Black, temporal revelations |
| 5 | Complete Knowledge | Full-series explanations and finale |

## Stage transition rules
A stage change should be an explicit game-state event, not inferred from a player's wording or apparent familiarity with the show.

Each clue should declare:
- `unlocks`: IDs made available by solving it
- `requires`: prerequisite IDs
- `minimum_stage`: lowest stage at which it can appear
- `reveal_stage`: stage at which its full explanation is allowed

A clue can be visible while its interpretation remains locked.
