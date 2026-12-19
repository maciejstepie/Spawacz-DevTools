<script setup lang="ts">
import type { VoiceSettings } from '../composables/useContinuousListening'
import type { RecognitionModel } from '../composables/useRecognition'

const {
  prompt, answer, error, isLoading, models, model, modelError, isLoadingModels, loadModels, submitQuestion,
  chats, activeId, messages, pendingQuestion, systemPrompt, preset, presets, settingsError, storageError,
  chatSettingsReady, newChat, selectChat, deleteChat, updateChatOptions, persist, clearSavedChats, loadChatSettings,
  contextTokens, contextNotice, storyMode, storyEpisode, storyScenarios,
  storyCharacters, storyPlayer, storySpeaker, storySituation,
  storyPacks, storyPack, storyCheckpoint, storyPackError, storyCheckpoints, loadStoryPacks, changeStoryPack, changeStoryMode
} = useAssistant()
const { language, readAloud, isPreparing, isPlaying, speechError, generatedLanguage, read, play, reset, stopPlayback, download } = useSpeech()
const recognitionModel = ref<RecognitionModel>('base')
const recognitionModels = ref<{ id: RecognitionModel, available: boolean }[]>([])
const recognitionModelsError = ref('')
const selectedRecognitionAvailable = computed(() =>
  recognitionModels.value.some(item => item.id === recognitionModel.value && item.available))
const autoSendVoice = ref(false)
const { isRecording, isTranscribing, recognitionError, start: startRecording, stop: stopRecording } = useRecognition(
  language, prompt, recognitionModel, async () => {
    if (autoSendVoice.value) await ask()
  })
const conversation = ref<{ getAnswerText: () => string } | null>(null)
const pushToTalkHeld = ref(false)
const voiceSettings = ref<VoiceSettings | null>(null)
const voiceSettingsError = ref('')
const hotkeyError = ref('')
const hotkeyArming = ref(false)
const hotkeyArmed = ref(false)
let hotkeyEvents: EventSource | null = null
let hotkeyGeneration = 0
const apiBase = useRuntimeConfig().public.apiBase
const canCapture = computed(() => chatSettingsReady.value && selectedRecognitionAvailable.value && !!model.value && !prompt.value.trim() && !isLoading.value && !isPreparing.value &&
  !isPlaying.value && !isRecording.value && !isTranscribing.value && !pushToTalkHeld.value)
const continuous = useContinuousListening(voiceSettings, language, recognitionModel, canCapture, async (question, signal) => {
  prompt.value = question
  if (await ask(signal) && prompt.value === question) prompt.value = ''
})
const chatBusy = computed(() => isLoading.value || isPreparing.value || isRecording.value || isTranscribing.value ||
  continuous.processing.value || continuous.starting.value || pushToTalkHeld.value)
async function loadRecognitionModels() {
  recognitionModelsError.value = ''
  try {
    const response = await fetch(`${apiBase}/api/recognition-models`)
    if (!response.ok) throw new Error('Could not load recognition models.')
    const data: unknown = await response.json()
    if (typeof data !== 'object' || data === null || !('models' in data) || !Array.isArray(data.models) ||
        data.models.length !== 2 || !data.models.every(item =>
          typeof item === 'object' && item !== null && (item.id === 'base' || item.id === 'small') && typeof item.available === 'boolean') ||
        new Set(data.models.map(item => item.id)).size !== 2)
      throw new Error('The server returned invalid recognition models.')
    recognitionModels.value = data.models
    const saved = localStorage.getItem('spawacz-recognition-model')
    if (saved === 'base' || saved === 'small') recognitionModel.value = saved
    else if (!saved && data.models.some(item => item.id === 'small' && item.available))
      recognitionModel.value = 'small'
  } catch (cause: unknown) {
    recognitionModelsError.value = cause instanceof Error ? cause.message : 'Could not load recognition models.'
  }
}

function saveRecognitionModel() {
  try {
    localStorage.setItem('spawacz-recognition-model', recognitionModel.value)
    recognitionModelsError.value = ''
  } catch (cause: unknown) {
    recognitionModelsError.value = cause instanceof Error ? `Could not save recognition model: ${cause.message}` : 'Could not save recognition model.'
  }
}

function changeChat(id?: string) {
  if (chatBusy.value) return
  continuous.stop()
  reset()
  if (id) selectChat(id)
  else newChat()
}

function removeChat() {
  if (chatBusy.value || !confirm('Delete this saved chat?')) return
  continuous.stop()
  reset()
  deleteChat()
}

function resetChats() {
  if (chatBusy.value || !confirm('Delete all browser-saved chat history?')) return
  continuous.stop()
  reset()
  clearSavedChats()
}

async function ask(signal?: AbortSignal): Promise<boolean> {
  if (isRecording.value || isTranscribing.value) return false
  reset()
  const submitted = await submitQuestion(signal)
  if (submitted && readAloud.value && !signal?.aborted) {
    await nextTick()
    const text = conversation.value?.getAnswerText()
    if (text) await read(text, true, signal)
  }
  return submitted
}

async function saveAnswer() {
  const text = conversation.value?.getAnswerText()
  if (text) await download(text)
}

function preventMouseNavigation(event: MouseEvent) {
  if (hotkeyArmed.value && ((voiceSettings.value?.globalHotkey === 'Mouse 4' && event.button === 3) ||
      (voiceSettings.value?.globalHotkey === 'Mouse 5' && event.button === 4)))
    event.preventDefault()
}

async function playAnswer() {
  if (generatedLanguage.value === language.value) {
    await play()
  } else {
    const text = conversation.value?.getAnswerText()
    if (text) await read(text)
  }

}

function recordQuestion() {
  stopPlayback()
  startRecording()
}

function beginPushToTalk() {
  if (pushToTalkHeld.value || isRecording.value || isTranscribing.value || isLoading.value || isPreparing.value) return
  if (!selectedRecognitionAvailable.value) {
    hotkeyError.value = 'Select an installed speech recognition model first.'
    return
  }
  if (continuous.processing.value) {
    hotkeyError.value = 'Wait for continuous speech processing to finish.'
    return
  }
  hotkeyError.value = ''
  pushToTalkHeld.value = true
  recordQuestion()
}

function endPushToTalk() {
  if (!pushToTalkHeld.value) return
  pushToTalkHeld.value = false
  stopRecording()
}

function disarmHotkey() {
  hotkeyGeneration++
  hotkeyEvents?.close()
  hotkeyEvents = null
  hotkeyArmed.value = false
  hotkeyArming.value = false
  endPushToTalk()
}

async function armHotkey() {
  if (hotkeyArmed.value || hotkeyArming.value) return
  if (!voiceSettings.value?.globalHotkeyAvailable) {
    hotkeyError.value = 'The global hotkey is unavailable. Check DevTools settings and shortcut conflicts.'
    return
  }
  const generation = ++hotkeyGeneration
  hotkeyArming.value = true
  hotkeyError.value = ''
  try {
    if (!navigator.mediaDevices?.getUserMedia) throw new Error('Microphone recording is not supported in this browser.')
    const stream = await navigator.mediaDevices.getUserMedia({ audio: true })
    stream.getTracks().forEach(track => track.stop())
    if (generation !== hotkeyGeneration) return
    const source = new EventSource(`${apiBase}/api/hotkey-events`)
    hotkeyEvents = source
    source.onopen = () => {
      if (generation !== hotkeyGeneration) return
      hotkeyArming.value = false
      hotkeyArmed.value = true
    }
    source.onmessage = event => {
      if (event.data === 'down') beginPushToTalk()
      else if (event.data === 'up') endPushToTalk()
    }
    source.onerror = () => {
      if (generation !== hotkeyGeneration) return
      disarmHotkey()
      hotkeyError.value = 'Global hotkey disconnected or another browser tab is using it.'
    }
  } catch (cause: unknown) {
    if (generation === hotkeyGeneration)
      hotkeyError.value = cause instanceof Error ? cause.message : 'Could not enable the global hotkey.'
  } finally {
    if (generation === hotkeyGeneration && !hotkeyEvents) hotkeyArming.value = false
  }
}

onMounted(async () => {
  window.addEventListener('mouseup', preventMouseNavigation)
  window.addEventListener('mousedown', preventMouseNavigation)
  window.addEventListener('auxclick', preventMouseNavigation)
  void loadRecognitionModels()
  try {
    const response = await fetch(`${apiBase}/api/voice-settings`)
    if (!response.ok) throw new Error('Could not load voice settings.')
    const data: unknown = await response.json()
    if (typeof data !== 'object' || data === null || !('continuousListening' in data) ||
        typeof data.continuousListening !== 'boolean' || !('wakeWordEnabled' in data) ||
        typeof data.wakeWordEnabled !== 'boolean' || !('wakeWord' in data) || typeof data.wakeWord !== 'string' ||
        !('globalHotkeyEnabled' in data) || typeof data.globalHotkeyEnabled !== 'boolean' ||
        !('globalHotkeyAvailable' in data) || typeof data.globalHotkeyAvailable !== 'boolean' ||
        !('globalHotkey' in data) || typeof data.globalHotkey !== 'string' ||
        (data.wakeWordEnabled && !/[\p{L}\p{N}]/u.test(data.wakeWord)))
      throw new Error('The server returned invalid voice settings.')
    voiceSettings.value = {
      continuousListening: data.continuousListening,
      wakeWordEnabled: data.wakeWordEnabled,
      wakeWord: data.wakeWord,
      globalHotkeyEnabled: data.globalHotkeyEnabled,
      globalHotkeyAvailable: data.globalHotkeyAvailable,
      globalHotkey: data.globalHotkey
    }
  } catch (cause: unknown) {
    voiceSettingsError.value = cause instanceof Error ? cause.message : 'Could not load voice settings.'
  }
})

onScopeDispose(() => {
  disarmHotkey()
  window.removeEventListener('mouseup', preventMouseNavigation)
  window.removeEventListener('mousedown', preventMouseNavigation)
  window.removeEventListener('auxclick', preventMouseNavigation)
})
</script>

<template>
  <main class="min-h-0 flex-1 overflow-hidden px-5 py-4 lg:px-10 2xl:px-16">
    <div class="flex h-full min-h-0 flex-col gap-3 lg:grid lg:grid-cols-[18rem_minmax(0,1fr)] lg:gap-6">
      <aside class="max-h-[22dvh] min-h-0 min-w-0 shrink-0 space-y-4 overflow-y-auto lg:max-h-none lg:h-full lg:pr-2" aria-label="Assistant settings">
        <UCard>
          <h2 class="mb-5 text-base font-semibold">Assistant settings</h2>
          <AssistantModelPicker id="desktop-model" v-model="model" :models="models" :error="modelError"
            :disabled="isLoading || isPreparing || isLoadingModels" @retry="loadModels" @update:model-value="updateChatOptions" />
          <div class="mt-6 border-t border-slate-200 pt-5">
            <AssistantVoiceControls id="desktop-voice-language" v-model:language="language" v-model:read-aloud="readAloud"
              :disabled="isLoading || isPreparing || isRecording || isTranscribing" />
          </div>
        </UCard>
        <AssistantChatSettings v-model:preset="preset" v-model:system-prompt="systemPrompt" v-model:context-tokens="contextTokens"
          v-model:story-mode="storyMode" v-model:story-episode="storyEpisode" :story-scenarios="storyScenarios"
          v-model:story-player="storyPlayer" v-model:story-speaker="storySpeaker" v-model:story-situation="storySituation"
          v-model:story-pack="storyPack" v-model:story-checkpoint="storyCheckpoint"
          :story-characters="storyCharacters"
          :story-packs="storyPacks" :story-checkpoints="storyCheckpoints" :story-pack-error="storyPackError"
          :chats="chats" :active-id="activeId" :busy="chatBusy" :ready="chatSettingsReady" :presets="presets"
          :storage-error="storageError" :settings-error="settingsError" @change-chat="changeChat" @remove-chat="removeChat"
          @reset-chats="resetChats" @persist="persist" @load-chat-settings="loadChatSettings" @update-options="updateChatOptions"
          @change-story-pack="changeStoryPack" @change-story-mode="changeStoryMode" @load-story-packs="loadStoryPacks" />
        <AssistantVoiceInputSettings v-model="recognitionModel" :busy="chatBusy" :models="recognitionModels"
          :models-error="recognitionModelsError" :selected-available="selectedRecognitionAvailable" :voice-settings="voiceSettings"
          :voice-settings-error="voiceSettingsError" :hotkey-error="hotkeyError" :hotkey-armed="hotkeyArmed" :hotkey-arming="hotkeyArming"
          :continuous-active="continuous.active.value" :continuous-starting="continuous.starting.value"
          :continuous-processing="continuous.processing.value" :continuous-awaiting="continuous.awaitingQuestion.value"
          :continuous-error="continuous.error.value" :can-capture="canCapture" @save-model="saveRecognitionModel"
          @load-models="loadRecognitionModels" @arm-hotkey="armHotkey" @disarm-hotkey="disarmHotkey"
          @start-continuous="continuous.start" @stop-continuous="continuous.stop" />
      </aside>
      <div class="flex min-h-0 min-w-0 flex-1 flex-col gap-3 lg:h-full">
        <AssistantComposer v-model:prompt="prompt" v-model:auto-send-voice="autoSendVoice" :is-loading="isLoading"
          :is-preparing="isPreparing" :is-recording="isRecording" :is-transcribing="isTranscribing"
          :continuous-processing="continuous.processing.value" :selected-recognition-available="selectedRecognitionAvailable"
          :push-to-talk-held="pushToTalkHeld" :chat-busy="chatBusy" :recognition-error="recognitionError"
          :model="model" :chat-settings-ready="chatSettingsReady" @ask="ask()" @record="recordQuestion"
          @stop-recording="stopRecording" @begin-push-to-talk="beginPushToTalk" @end-push-to-talk="endPushToTalk" />
        <AssistantConversation ref="conversation" :messages="messages" :pending-question="pendingQuestion" :error="error"
          :story-characters="storyCharacters"
          :context-notice="contextNotice" :is-loading="isLoading" :answer="answer" :is-preparing="isPreparing"
          :is-playing="isPlaying" :is-recording="isRecording" :is-transcribing="isTranscribing"
          :continuous-processing="continuous.processing.value" :chat-busy="chatBusy" :speech-error="speechError"
          @play="playAnswer" @stop="stopPlayback" @save="saveAnswer" />
      </div>
    </div>
  </main>
</template>
