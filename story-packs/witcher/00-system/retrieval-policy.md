# Retrieval policy

## Runtime inputs
- Selected checkpoint defines the start of the scene; events at that checkpoint are not yet known.
- Selected AI speaker determines which `perspectives/<id>.md` file is loaded.
- Player character and current situation are supplied by the story runtime.

## Eligible knowledge
- Load only the selected speaker's perspective file.
- Always include `## General info`.
- Include `## After <checkpoint-id>` sections only when their checkpoint occurs earlier than the selected checkpoint.
- Headings must use checkpoint IDs from `pack.json` exactly.
- Do not load editorial character, world, source or other perspective files as private character memory unless the runtime explicitly supports them.

## Writing perspective notes
Record personal memories, witnessed events, trusted reports and beliefs separately. General info must be true before the first checkpoint. Keep entries concise enough for the shared story context budget. An omitted entry means no authored knowledge, not that an event did not occur.

## Limitations
Checkpoint filtering reduces spoilers but cannot prevent a model from recalling material from training. Notes are grounding material, not a guarantee of perfect canon fidelity.
