<script setup lang="ts">
import type { ChatMessage } from '../utils/chatHistory'

defineProps<{
  messages: ChatMessage[]
  pendingQuestion: string
  error: string
  contextNotice: string
  isLoading: boolean
  answer: string
  isPreparing: boolean
  isPlaying: boolean
  isRecording: boolean
  isTranscribing: boolean
  continuousProcessing: boolean
  chatBusy: boolean
  speechError: string
  storyCharacters: { label: string, value: string }[]
}>()
const emit = defineEmits<{ play: [], stop: [], save: [] }>()
const answerElement = ref<HTMLElement | null>(null)

function setAnswerElement(element: unknown) {
  answerElement.value = element instanceof HTMLElement ? element : null
}

defineExpose({ getAnswerText: () => answerElement.value?.innerText.trim() ?? '' })
</script>

<template>
  <UCard class="order-1 min-h-0 flex-1 overflow-y-auto" data-testid="conversation">
    <div class="mb-4 flex items-center justify-between">
      <h2 class="text-base font-semibold">Conversation</h2>
      <span class="text-xs font-semibold tracking-wider text-emerald-700">LOCAL CHAT</span>
    </div>
    <div class="min-h-16" aria-live="polite">
      <article v-for="(message, index) in messages" :key="index"
        class="mb-4 rounded-lg p-4" :class="message.role === 'user' ? 'bg-emerald-50' : 'bg-slate-50'">
        <h3 class="mb-2 text-xs font-semibold">{{ message.role === 'user' ? 'You' : (storyCharacters.find(character => character.value === message.speaker)?.label ?? 'Assistant') }}</h3>
        <p v-if="message.role === 'user'" class="whitespace-pre-wrap break-words text-slate-700">{{ message.content }}</p>
        <div v-else :ref="index === messages.length - 1 ? setAnswerElement : undefined"
          class="answer-content break-words text-slate-700" v-html="renderMarkdown(message.content)" />
      </article>
      <article v-if="pendingQuestion" class="mb-4 rounded-lg bg-emerald-50 p-4">
        <h3 class="mb-2 text-xs font-semibold">You</h3>
        <p class="whitespace-pre-wrap break-words">{{ pendingQuestion }}</p>
      </article>
      <p v-if="error" role="alert" class="text-sm text-red-700">{{ error }}</p>
      <p v-if="contextNotice" role="status" class="mt-2 text-sm text-amber-800">{{ contextNotice }}</p>
      <p v-if="isLoading" role="status" class="text-sm text-slate-500">
        Thinking locally… This can take a moment.
      </p>
      <p v-if="!messages.length && !isLoading" class="text-sm text-slate-400">Start a conversation. Follow-up questions include this chat's history.</p>
    </div>
    <div v-if="answer" class="mt-4">
      <p v-if="isPreparing" role="status" class="text-sm text-slate-500">Preparing local speech…</p>
      <UButton v-else-if="isPlaying" type="button" color="neutral" variant="outline" @click="emit('stop')">
        Stop playback
      </UButton>
      <UButton v-else type="button" color="neutral" variant="outline"
        :disabled="isLoading || isRecording || isTranscribing || continuousProcessing" @click="emit('play')">
        Play answer
      </UButton>
      <UButton type="button" color="neutral" variant="outline" class="ml-2"
        :disabled="chatBusy" @click="emit('save')">Save answer audio</UButton>
      <p v-if="speechError" role="alert" class="mt-2 text-sm text-red-700">{{ speechError }}</p>
    </div>
  </UCard>
</template>
