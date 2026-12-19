<script setup lang="ts">
import { contextSizes, type SavedChat, type StoryEpisode, type StoryPack } from '../utils/chatHistory'

const props = defineProps<{
  chats: SavedChat[]
  activeId: string
  busy: boolean
  ready: boolean
  presets: string[]
  storageError: string
  settingsError: string
  storyScenarios: { label: string, value: StoryEpisode }[]
  storyCharacters: { label: string, value: string }[]
  storyPacks: StoryPack[]
  storyCheckpoints: { label: string, value: string }[]
  storyPackError: string
}>()
const hasMessages = computed(() => !!props.chats.find(chat => chat.id === props.activeId)?.messages.length)
const emit = defineEmits<{
  changeChat: [id?: string]
  removeChat: []
  resetChats: []
  persist: []
  loadChatSettings: []
  updateOptions: []
  changeStoryPack: []
  changeStoryMode: []
  loadStoryPacks: []
}>()
const preset = defineModel<string>('preset', { required: true })
const systemPrompt = defineModel<string>('systemPrompt', { required: true })
const contextTokens = defineModel<number>('contextTokens', { required: true })
const storyMode = defineModel<'off' | 'lost-hatch' | 'story'>('storyMode', { required: true })
const storyEpisode = defineModel<StoryEpisode>('storyEpisode', { required: true })
const storyPack = defineModel<string>('storyPack', { required: true })
const storyCheckpoint = defineModel<string>('storyCheckpoint', { required: true })
const storyPlayer = defineModel<string>('storyPlayer', { required: true })
const storySpeaker = defineModel<string>('storySpeaker', { required: true })
const storySituation = defineModel<string>('storySituation', { required: true })
</script>

<template>
  <UCard>
    <h2 class="mb-5 text-base font-semibold">Chat settings</h2>
    <div class="flex flex-wrap items-center gap-2">
      <label for="saved-chat" class="block w-full text-sm font-medium">Saved chats</label>
      <USelect id="saved-chat" :model-value="activeId" :disabled="busy || !chats.length"
        :items="chats.map(chat => ({ label: chat.title, value: chat.id }))" class="w-full min-w-0"
        placeholder="Select a saved chat" @update:model-value="emit('changeChat', $event)" />
      <UButton color="neutral" variant="outline" size="sm" :disabled="busy || !ready" @click="emit('changeChat')">New chat</UButton>
      <UButton color="neutral" variant="outline" size="sm" :disabled="busy || !activeId" @click="emit('removeChat')">Delete chat</UButton>
    </div>
    <p class="mt-2 text-xs text-slate-500">Chats are saved in this browser on this device. Changing the frontend address uses separate storage.</p>
    <div v-if="storageError" class="mt-2">
      <p role="alert" class="text-sm text-red-700">{{ storageError }}</p>
      <UButton color="neutral" variant="outline" :disabled="busy" @click="emit('persist')">Retry saving</UButton>
      <UButton color="neutral" variant="outline" :disabled="busy" @click="emit('resetChats')">Clear saved history</UButton>
    </div>
    <div v-if="settingsError" class="mt-2">
      <p role="alert" class="text-sm text-red-700">{{ settingsError }}</p>
      <UButton color="neutral" variant="outline" @click="emit('loadChatSettings')">Retry chat settings</UButton>
    </div>
    <div class="mt-6 border-t border-slate-200 pt-5">
      <h3 class="text-sm font-semibold">Chat prompt and style</h3>
      <label for="story-mode" class="mt-3 block text-sm">Story mode</label>
      <USelect id="story-mode" v-model="storyMode" :disabled="busy || !ready || hasMessages"
        :items="[{ label: 'Off', value: 'off' }, { label: 'Story role-play', value: 'story', disabled: !storyPacks.length }, ...(storyMode === 'lost-hatch' ? [{ label: 'Legacy Lost', value: 'lost-hatch' }] : [])]"
        class="mt-2 w-full" @update:model-value="emit('changeStoryMode')" />
      <template v-if="storyMode !== 'off'">
        <template v-if="storyMode === 'lost-hatch'">
          <label for="story-episode" class="mt-3 block text-sm">Episode (starting point)</label>
          <USelect id="story-episode" v-model="storyEpisode" :items="storyScenarios" :disabled="busy || !ready || hasMessages"
            class="mt-2 w-full" @update:model-value="emit('updateOptions')" />
          <p class="mt-2 text-xs text-slate-500">This older chat keeps its original Locke and Jack hatch scene. Start a new chat for character selection.</p>
        </template>
        <template v-else>
          <label for="story-pack" class="mt-3 block text-sm">World</label>
          <USelect id="story-pack" v-model="storyPack" :items="storyPacks.map(pack => ({ label: pack.name, value: pack.id }))"
            :disabled="busy || !ready || hasMessages" class="mt-2 w-full" @update:model-value="emit('changeStoryPack')" />
          <label for="story-checkpoint" class="mt-3 block text-sm">Timeline checkpoint</label>
          <USelect id="story-checkpoint" v-model="storyCheckpoint" :items="storyCheckpoints" :disabled="busy || !ready || hasMessages"
            class="mt-2 w-full" @update:model-value="emit('updateOptions')" />
          <label for="story-player" class="mt-3 block text-sm">You play</label>
          <USelect id="story-player" v-model="storyPlayer" :items="storyCharacters" :disabled="busy || !ready || hasMessages"
            class="mt-2 w-full" @update:model-value="emit('updateOptions')" />
          <label for="story-speaker" class="mt-3 block text-sm">Next AI speaker</label>
          <USelect id="story-speaker" v-model="storySpeaker" :items="storyCharacters.filter(character => character.value !== storyPlayer)"
            :disabled="busy || !ready" class="mt-2 w-full" @update:model-value="emit('updateOptions')" />
          <label for="story-situation" class="mt-3 block text-sm">Current situation</label>
          <UTextarea id="story-situation" v-model="storySituation" :disabled="busy || !ready || hasMessages"
            :maxlength="1000" :rows="3" class="mt-2 w-full" @change="emit('updateOptions')" />
          <p class="mt-2 text-xs text-slate-500">Choose the next speaker each turn for a group discussion. Earlier dialogue is shared; each speaker receives only their own authored notes.</p>
        </template>
        <p class="mt-2 text-xs text-slate-500">Knowledge is limited to authored notes available before this checkpoint. The situation can be invented.</p>
      </template>
      <div v-if="storyPackError" class="mt-2">
        <p role="alert" class="text-sm text-red-700">{{ storyPackError }}</p>
        <UButton color="neutral" variant="outline" size="sm" @click="emit('loadStoryPacks')">Retry story packs</UButton>
      </div>
      <p v-if="hasMessages" class="mt-2 text-xs text-slate-500">Start a new chat to change the episode, player or situation without carrying knowledge into a different scene.</p>
      <label for="chat-preset" class="mt-3 block text-sm">Preset</label>
      <USelect id="chat-preset" v-model="preset" :items="presets" :disabled="busy || !ready"
        class="mt-2 w-full" @update:model-value="emit('updateOptions')" />
      <label for="system-prompt" class="mt-3 block text-sm">System prompt for this chat</label>
      <UTextarea id="system-prompt" v-model="systemPrompt" :disabled="busy || !ready" :maxlength="4000"
        :rows="5" class="mt-2 w-full" placeholder="Instructions for this chat" @change="emit('updateOptions')" />
      <p class="mt-2 text-xs text-slate-500">Overrides the saved DevTools default. The preset is appended to this prompt and affects future replies, not the speech voice.</p>
      <label for="context-size" class="mt-3 block text-sm">Context window</label>
      <USelect id="context-size" v-model="contextTokens" :disabled="busy || !ready"
        :items="contextSizes.map(value => ({ label: `${value.toLocaleString('en-US')} tokens`, value }))"
        class="mt-2 w-full" @update:model-value="emit('updateOptions')" />
      <p class="mt-2 text-xs text-slate-500">Larger windows need more memory and model support. Recent turns are sent within a conservative budget; older turns remain saved, not summarized.</p>
    </div>
  </UCard>
</template>
