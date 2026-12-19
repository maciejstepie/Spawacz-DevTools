<script setup lang="ts">
const text = ref('')
const { language, isPreparing, isPlaying, speechError, generatedLanguage, read, play, stopPlayback, download, reset } = useSpeech()
watch([text, language], reset)
</script>

<template>
  <main class="min-h-0 flex-1 overflow-y-auto px-5 py-4 lg:px-10">
    <UCard class="mx-auto max-w-3xl">
      <h2 class="mb-4 text-lg font-semibold">Text to speech</h2>
      <p class="mb-4 text-sm text-slate-500">Generate local Piper speech without starting a chat. Save the result as a WAV file.</p>
      <form @submit.prevent="read(text)">
        <label for="tts-language" class="mb-2 block text-sm font-medium">Voice</label>
        <USelect id="tts-language" v-model="language" :disabled="isPreparing"
          :items="[{ label: 'Polish - Gosia', value: 'pl' }, { label: 'English - Alba', value: 'en' }]" />
        <label for="tts-text" class="mb-2 mt-4 block text-sm font-medium">Text</label>
        <UTextarea id="tts-text" v-model="text" :maxlength="8000" :rows="10" :disabled="isPreparing" required class="w-full" />
        <p class="mt-1 text-xs text-slate-500">{{ text.length.toLocaleString('en-US') }} / 8,000 characters. Emoji and emoticons are omitted from speech.</p>
        <div class="mt-4 flex flex-wrap gap-2">
          <UButton type="submit" :disabled="isPreparing || !text.trim()">
            {{ isPreparing ? 'Generating speech...' : 'Generate and play' }}
          </UButton>
          <UButton v-if="isPlaying" type="button" color="neutral" variant="outline" @click="stopPlayback">Stop playback</UButton>
          <UButton v-else-if="generatedLanguage" type="button" color="neutral" variant="outline" @click="play">Play again</UButton>
          <UButton type="button" color="neutral" variant="outline" :disabled="isPreparing || !text.trim()"
            @click="download(text, 'speech.wav')">Save WAV</UButton>
        </div>
      </form>
      <p v-if="speechError" role="alert" class="mt-3 text-sm text-red-700">{{ speechError }}</p>
    </UCard>
  </main>
</template>
