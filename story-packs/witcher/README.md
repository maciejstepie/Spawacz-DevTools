# The Witcher Knowledge Pack / Biblioteka Wiedźmina

A bilingual, progressive Story Pack for role-play. The initial batch establishes the pack architecture, continuity rules, core world notes, selected character profiles and speaker perspectives. It is an original summary library, not a copy of the books or a wiki dump.

## Canon hierarchy
Books are the default continuity. CDPR games are maintained as a separate post-saga continuity; Netflix is a separate adaptation. Never merge them without an explicit label. Shared-lore notes are limited to facts that genuinely overlap.

## Structure
- `00-system/`: canon, spoiler and retrieval rules.
- `01-world/`: cosmology, geography, magic, peoples and social conditions.
- `02-characters/`: editorial character summaries.
- `03-locations/`: important places.
- `04-factions/`: kingdoms, institutions and groups.
- `05-mysteries/`: unresolved lore and guarded truths.
- `06-events/`: historical and narrative events.
- `10-progressive/`: stage guide.
- `11-sources/`: source policy and bibliography starting points.
- `perspectives/`: selectable speaker knowledge, loaded according to checkpoint.
- `scenarios/`: optional scene starts.

## Coverage status
This is a foundation batch, not an exhaustive encyclopedia. Character perspectives are deliberately concise. Book chapter-level citations and exact chronology should be expanded during subsequent verification passes. No page numbers are asserted.

## Runtime format
See `../README.md` in the parent Story Packs directory for the generic pack format. Perspective files use `perspective: <character-id>` and checkpoint headings `## After <checkpoint-id>`. A selected checkpoint means the beginning of that point, so knowledge from that checkpoint itself is excluded.
