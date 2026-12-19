<script setup lang="ts">
import type { VoiceSettings } from '../composables/useContinuousListening'
import type { RecognitionModel } from '../composables/useRecognition'

defineProps<{
  busy: boolean
  models: { id: RecognitionModel, available: boolean }[]
  modelsError: string
  selectedAvailable: boolean
  voiceSettings: VoiceSettings | null
  voiceSettingsError: string
  hotkeyError: string
  hotkeyArmed: boolean
  hotkeyArming: boolean
  continuousActive: boolean
  continuousStarting: boolean
  continuousProcessing: boolean
  continuousAwaiting: boolean
  continuousError: string
  canCapture: boolean
}>()
const emit = defineEmits<{
  saveModel: []
  loadModels: []
  armHotkey: []
  disarmHotkey: []
  startContinuous: []
  stopContinuous: []
}>()
const model = defineModel<RecognitionModel>({ required: true })
</script>

<template>
  <UCard>
    <h2 class="mb-3 text-base font-semibold">Voice input settings</h2>
    <label for="recognition-model" class="block text-sm">Speech recognition model</label>
    <USelect id="recognition-model" v-model="model" :disabled="busy || continuousActive || !models.length"
      :items="models.map(item => ({
        label: (item.id === 'small' ? 'Whisper Small — more accurate, slower' : 'Whisper Base — faster') + (item.available ? '' : ' (not installed)'),
        value: item.id
      }))" class="mt-2 w-full" placeholder="Select a recognition model" @update:model-value="emit('saveModel')" />
    <div v-if="modelsError" class="mt-2">
      <p role="alert" class="text-sm text-red-700">{{ modelsError }}</p>
      <UButton type="button" color="neutral" variant="outline" @click="emit('loadModels')">Retry recognition models</UButton>
    </div>
    <p v-else-if="models.length && !selectedAvailable" role="alert" class="mt-2 text-sm text-red-700">
      The selected recognition model is not installed. Install it or select another model.
    </p>
    <div v-if="voiceSettings?.globalHotkeyEnabled" class="mt-3">
      <UButton v-if="hotkeyArmed" type="button" color="neutral" variant="outline" @click="emit('disarmHotkey')">
        Disable global hotkey
      </UButton>
      <UButton v-else type="button" color="neutral" variant="outline" :disabled="hotkeyArming" @click="emit('armHotkey')">
        {{ hotkeyArming ? 'Enabling microphone…' : `Enable ${voiceSettings.globalHotkey}` }}
      </UButton>
      <p v-if="hotkeyArmed" role="status" class="mt-2 text-sm text-slate-500">
        Global push-to-talk is enabled for this tab.
      </p>
    </div>
    <div v-if="voiceSettings?.continuousListening" class="mt-3">
      <p class="mb-2 text-xs text-slate-500">
        The microphone stays on and detected questions are submitted automatically. Recognition may be inaccurate.
      </p>
      <UButton v-if="continuousActive || continuousStarting" type="button" color="neutral" variant="outline" @click="emit('stopContinuous')">
        Stop continuous listening
      </UButton>
      <UButton v-else type="button" color="neutral" variant="outline" :disabled="!selectedAvailable" @click="emit('startContinuous')">
        Start continuous listening
      </UButton>
      <p v-if="continuousActive" role="status" class="mt-2 text-sm text-slate-500">
        Microphone on —
        {{ continuousProcessing ? 'processing local speech…' : !canCapture ? 'capture paused while the assistant is busy or a draft is present.' : continuousAwaiting ? 'wake phrase heard. Ask your question.' : voiceSettings.wakeWordEnabled ? `listening for “${voiceSettings.wakeWord}”…` : 'listening for questions…' }}
      </p>
      <p v-if="continuousError" role="alert" class="mt-2 text-sm text-red-700">{{ continuousError }}</p>
    </div>
    <p v-if="hotkeyError" role="alert" class="mt-2 text-sm text-red-700">{{ hotkeyError }}</p>
    <p v-if="voiceSettingsError" role="alert" class="mt-2 text-sm text-red-700">{{ voiceSettingsError }}</p>
  </UCard>
</template>
