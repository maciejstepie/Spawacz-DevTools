# Story packs

Story mode can use fictional worlds, original settings, or personal anecdotes.
All pack files stay in `story-packs` on this drive. The `example` pack is a
small working starting point; `lost` contains a partially researched TV world.

## Create a world

1. Copy the `example` directory within `story-packs` and rename the copy, for
   example `my-world`. Edit its `pack.json`:
   - Set `id` to the directory name and `name` to the display name.
   - List at least one ordered `checkpoints` entry with `id` and `label`.
   - List at least two `characters` entries with `id` and `name`.
   - Set `defaultSituation` to a short scene; users can change it per chat.
2. Use lowercase letters, digits and hyphens for IDs, at most 40 characters.
   IDs must be unique within the checkpoint list and character list.
3. Add `perspectives\<character-id>.md` for each character. The front matter
   must contain exactly `perspective: <character-id>`.
4. Reload story packs using the retry control if a loading error is displayed,
   or reload the browser page. Start a new chat, select **Story role-play**,
   then choose the world, checkpoint, player, AI speaker and current situation.

The order of checkpoints in `pack.json` defines the timeline, not alphabetical
order. A checkpoint means the **start** of that point. A one-checkpoint pack
works for an undated scene: use only General info for its baseline.

## Write a perspective

```markdown
---
perspective: sam
---

# Sam

## General info
What Sam knows before the first checkpoint, and useful personality notes.

## After before-party - The cake
What Sam personally learned during the before-party checkpoint.
```

`## General info` is always loaded for Sam. `## After before-party` is loaded
only when the selected checkpoint comes **after** `before-party`. Headings
must use a checkpoint ID from the same manifest. A section at the selected
checkpoint is excluded. Source headings and other headings are ignored.

Write a separate file for each person's perspective. Include only their own
memories, observations, trusted reports and appropriately labeled beliefs.
Do not treat audience knowledge, a flashback's broadcast date or someone
else's private thoughts as their knowledge. Keep baseline facts true before
the first checkpoint. Describe personality and relationships without turning
speculation into fact. The current loader includes all eligible sections for
the selected speaker; it does not infer knowledge or automatically extract
facts. If the notes and situation exceed the 4,096-byte story reserve, the
request fails visibly: shorten the notes or situation.

The scene is independent of the timeline and can be entirely invented.
For a group, select one AI speaker at a time; all prior visible messages are
treated as shared conversation. Switching speakers does not pass their private
notes to one another. The app does not simulate who was physically present,
track private side conversations, or summarize turns that exceed the context
window. The episode/checkpoint, player, world and situation are fixed after
the first successful turn; the speaker can change.

## Privacy and limitations

For notes about real people, get their agreement before storing or sharing
personal stories. Avoid sensitive details, use pseudonyms where appropriate,
and treat generated dialogue as fiction, not a person's real views. Pack files
are ordinary unencrypted local files. The browser stores chats locally, and
optional diagnostic logging records the full model request, including notes.
Ollama receives the selected speaker's notes and recent conversation; check
your own Ollama and model setup before using private material.

The notes are incomplete unless you author them. A local model can invent
events, misattribute dialogue, disclose private notes, or recall spoilers
despite the instructions. Keyword retrieval, embeddings, per-character memory
updates and automatic speaker scheduling are not implemented for these packs.

## Possible future improvements

- More authored characters and checkpoints for existing worlds.
- An in-app editor and validation feedback for packs.
- Explicit participant presence, private conversations and knowledge updates.
- Better retrieval and context management for larger timelines.
