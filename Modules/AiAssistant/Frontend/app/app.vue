<script setup lang="ts">
const { prompt, answer, error, isLoading, models, model, modelError, isLoadingModels, loadModels, submitQuestion } = useAssistant()
const { language, readAloud, isPreparing, isPlaying, speechError, generatedLanguage, read, play, reset, stopPlayback } = useSpeech()
const { isRecording, isTranscribing, recognitionError, start: startRecording, stop: stopRecording } = useRecognition(language, prompt)
const answerElement = ref<HTMLElement | null>(null)
const renderedAnswer = computed(() => renderMarkdown(answer.value))

async function ask() {
  if (isRecording.value || isTranscribing.value) return
  reset()
  if (await submitQuestion() && readAloud.value) {
    await nextTick()
    const text = answerElement.value?.innerText.trim()
    if (text) await read(text)
  }
}

async function playAnswer() {
  if (generatedLanguage.value === language.value) {
    await play()
  } else {
    const text = answerElement.value?.innerText.trim()
    if (text) await read(text)
  }

}

function recordQuestion() {
  stopPlayback()
  startRecording()
}
</script>

<template>
  <UApp>
    <main class="px-5 pt-14 pb-12 sm:pt-20 lg:px-10 2xl:px-16">
      <header class="mb-9">
        <p class="flex items-center gap-2 text-xs font-bold tracking-[0.16em] text-emerald-700">
          <span class="h-2 w-2 rounded-full bg-emerald-500" aria-hidden="true" />
          LOCAL ASSISTANT
        </p>
        <h1 class="mt-4 font-serif text-5xl tracking-tight text-slate-900 sm:text-6xl">
          A little help<span class="text-emerald-600">.</span>
        </h1>
        <p class="mt-3 text-slate-500">Ask a question, right here on your computer.</p>
      </header>

      <div class="lg:grid lg:grid-cols-[18rem_minmax(0,1fr)] lg:items-start lg:gap-6">
        <aside class="hidden lg:block" aria-label="Assistant settings">
          <UCard>
            <h2 class="mb-5 text-base font-semibold">Assistant settings</h2>
            <AssistantModelPicker
              id="desktop-model" v-model="model" :models="models" :error="modelError"
              :disabled="isLoading || isPreparing || isLoadingModels" @retry="loadModels"
            />
            <div class="mt-6 border-t border-slate-200 pt-5">
              <AssistantVoiceControls
                id="desktop-voice-language" v-model:language="language" v-model:read-aloud="readAloud"
                :disabled="isLoading || isPreparing || isRecording || isTranscribing"
              />
            </div>
          </UCard>
        </aside>

        <div class="min-w-0">
          <UCard class="mb-4">
            <div class="mb-6 flex items-center justify-between gap-3">
              <h2 class="text-base font-semibold">Ask a question</h2>
              <span class="text-xs font-semibold tracking-wider text-emerald-700">LOCAL MODEL</span>
            </div>
            <form @submit.prevent="ask">
              <AssistantModelPicker
                id="mobile-model" v-model="model" :models="models" :error="modelError"
                :disabled="isLoading || isPreparing || isLoadingModels" class="mb-4 lg:hidden" @retry="loadModels"
              />
              <label for="prompt" class="mb-2 block text-sm font-medium">What would you like to know?</label>
              <UTextarea
                id="prompt"
                v-model="prompt"
                class="w-full"
                :rows="4"
                :maxlength="4000"
                required
                placeholder="For example: tell me about turtles"
              />
              <AssistantVoiceControls
                id="mobile-voice-language" v-model:language="language" v-model:read-aloud="readAloud"
                :disabled="isLoading || isPreparing || isRecording || isTranscribing" class="mt-4 lg:hidden"
              />
              <div class="mt-3">
                <UButton v-if="isRecording" type="button" color="neutral" variant="outline" @click="stopRecording">
                  Stop recording
                </UButton>
                <UButton v-else type="button" color="neutral" variant="outline"
                  :disabled="isLoading || isPreparing || isTranscribing" @click="recordQuestion">
                  {{ isTranscribing ? 'Processing speech…' : 'Record question' }}
                </UButton>
                <p v-if="isRecording" role="status" class="mt-2 text-sm text-slate-500">Recording locally (up to 30 seconds).</p>
                <p v-if="recognitionError" role="alert" class="mt-2 text-sm text-red-700">{{ recognitionError }}</p>
              </div>
              <div class="mt-4 flex flex-wrap items-center justify-between gap-3">
                <p class="text-xs text-slate-500">Polish and English are welcome.</p>
                <UButton type="submit" :disabled="isLoading || isPreparing || isRecording || isTranscribing || !prompt.trim() || !model" size="md">
                  {{ isLoading ? 'Thinking…' : 'Ask assistant' }}
                </UButton>
              </div>
            </form>
          </UCard>

          <UCard>
            <div class="mb-4 flex items-center justify-between">
              <h2 class="text-base font-semibold">Answer</h2>
              <span class="text-xs font-semibold tracking-wider text-emerald-700">ANSWER</span>
            </div>
            <div class="min-h-16" aria-live="polite">
              <p v-if="error" role="alert" class="text-sm text-red-700">{{ error }}</p>
              <p v-else-if="isLoading" role="status" class="text-sm text-slate-500">
                Thinking locally… This can take a moment.
              </p>
              <div v-else-if="answer" ref="answerElement" class="answer-content break-words text-slate-700" v-html="renderedAnswer" />
              <p v-else class="text-sm text-slate-400">Your answer will appear here.</p>
            </div>
            <div v-if="answer" class="mt-4">
              <p v-if="isPreparing" role="status" class="text-sm text-slate-500">Preparing local speech…</p>
              <UButton v-else-if="isPlaying" type="button" color="neutral" variant="outline" @click="stopPlayback">
                Stop playback
              </UButton>
              <UButton v-else type="button" color="neutral" variant="outline" @click="playAnswer">
                Play answer
              </UButton>
              <p v-if="speechError" role="alert" class="mt-2 text-sm text-red-700">{{ speechError }}</p>
            </div>
          </UCard>
        </div>
      </div>
    </main>
  </UApp>
</template>
