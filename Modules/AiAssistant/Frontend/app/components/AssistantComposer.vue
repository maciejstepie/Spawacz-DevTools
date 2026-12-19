<script setup lang="ts">
defineProps<{
  isLoading: boolean
  isPreparing: boolean
  isRecording: boolean
  isTranscribing: boolean
  continuousProcessing: boolean
  selectedRecognitionAvailable: boolean
  pushToTalkHeld: boolean
  chatBusy: boolean
  recognitionError: string
  model: string
  chatSettingsReady: boolean
}>()
const emit = defineEmits<{
  ask: []
  record: []
  stopRecording: []
  beginPushToTalk: []
  endPushToTalk: []
}>()
const prompt = defineModel<string>('prompt', { required: true })
const autoSendVoice = defineModel<boolean>('autoSendVoice', { required: true })

function pointerDown(event: PointerEvent) {
  if (event.button !== 0) return
  ;(event.currentTarget as HTMLElement).setPointerCapture(event.pointerId)
  emit('beginPushToTalk')
}
</script>

<template>
  <UCard class="order-2 shrink-0 max-h-[60dvh] overflow-y-auto" data-testid="message-composer">
    <div class="mb-2 flex items-center justify-between gap-3">
      <h2 class="text-base font-semibold">Message</h2>
      <span class="text-xs font-semibold tracking-wider text-emerald-700">LOCAL MODEL</span>
    </div>
    <form @submit.prevent="emit('ask')">
      <label for="prompt" class="mb-2 block text-sm font-medium">What would you like to know?</label>
      <UTextarea id="prompt" v-model="prompt" class="w-full" :rows="2" :maxlength="4000" required
        placeholder="For example: tell me about turtles" />
      <div class="mt-3">
        <UButton v-if="isRecording" type="button" color="neutral" variant="outline" @click="emit('stopRecording')">
          Stop recording
        </UButton>
        <UButton v-else type="button" color="neutral" variant="outline"
          :disabled="isLoading || isPreparing || isTranscribing || continuousProcessing || !selectedRecognitionAvailable" @click="emit('record')">
          {{ isTranscribing ? 'Processing speech…' : 'Record question' }}
        </UButton>
        <UButton type="button" color="neutral" variant="outline" class="ml-2"
          :disabled="isLoading || isPreparing || continuousProcessing || !selectedRecognitionAvailable || (isTranscribing && !pushToTalkHeld) || (isRecording && !pushToTalkHeld)"
          @pointerdown.prevent="pointerDown" @pointerup.prevent="emit('endPushToTalk')"
          @pointercancel="emit('endPushToTalk')" @lostpointercapture="emit('endPushToTalk')"
          @keydown.space.prevent="emit('beginPushToTalk')" @keyup.space.prevent="emit('endPushToTalk')"
          @keydown.enter.prevent="emit('beginPushToTalk')" @keyup.enter.prevent="emit('endPushToTalk')" @blur="emit('endPushToTalk')">
          Hold to talk
        </UButton>
        <UCheckbox v-model="autoSendVoice" :disabled="chatBusy"
          label="Automatically send after recording or push-to-talk" class="mt-2" />
        <p v-if="isRecording" role="status" class="mt-2 text-sm text-slate-500">Recording locally (up to 30 seconds).</p>
        <p v-if="recognitionError" role="alert" class="mt-2 text-sm text-red-700">{{ recognitionError }}</p>
      </div>
      <div class="mt-4 flex flex-wrap items-center justify-between gap-3">
        <p class="text-xs text-slate-500">Polish and English are welcome.</p>
        <UButton type="submit" :disabled="isLoading || isPreparing || isRecording || isTranscribing || !prompt.trim() || !model || !chatSettingsReady" size="md">
          {{ isLoading ? 'Thinking…' : 'Send message' }}
        </UButton>
      </div>
    </form>
  </UCard>
</template>
