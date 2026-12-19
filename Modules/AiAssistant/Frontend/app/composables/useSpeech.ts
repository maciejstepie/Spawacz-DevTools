import { speechText } from '../utils/speechText.ts'

export function useSpeech() {
  const apiBase = useRuntimeConfig().public.apiBase
  const language = ref<'pl' | 'en'>('pl')
  const readAloud = ref(true)
  const isPreparing = ref(false)
  const isPlaying = ref(false)
  const speechError = ref('')
  const generatedLanguage = ref<'pl' | 'en' | null>(null)
  let audio: HTMLAudioElement | null = null
  let audioUrl: string | null = null
  let generatedText = ''
  let request: AbortController | null = null

  function stopPlayback() {
    if (audio) {
      audio.pause()
      audio.currentTime = 0
    }
    isPlaying.value = false
  }

  function reset() {
    request?.abort()
    request = null
    isPreparing.value = false
    stopPlayback()
    if (audioUrl) URL.revokeObjectURL(audioUrl)
    audio = null
    audioUrl = null
    generatedLanguage.value = null
    generatedText = ''
    speechError.value = ''
  }

  async function play() {
    if (!audio) return
    speechError.value = ''
    try {
      await audio.play()
    } catch (cause: unknown) {
      speechError.value = cause instanceof Error && cause.name === 'NotAllowedError'
        ? 'Playback was blocked. Press “Play answer” to try again.'
        : cause instanceof Error ? `Playback failed: ${cause.message}` : 'Playback failed.'
    }
  }

  async function read(text: string, autoplay = true, signal?: AbortSignal): Promise<boolean> {
    reset()
    const spoken = speechText(text)
    if (!spoken || !/[\p{L}\p{N}]/u.test(spoken)) {
      speechError.value = 'There is no spoken text after removing emoji and emoticons.'
      return false
    }
    const controller = new AbortController()
    request = controller
    const cancel = () => controller.abort()
    signal?.addEventListener('abort', cancel, { once: true })
    if (signal?.aborted) controller.abort()
    const requestedLanguage = language.value
    isPreparing.value = true
    try {
      const response = await fetch(`${apiBase}/api/speech`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ text: spoken, language: requestedLanguage }),
        signal: controller.signal
      })
      if (!response.ok) {
        const data: unknown = await response.json()
        const detail = typeof data === 'object' && data !== null && 'detail' in data
          ? data.detail
          : null
        throw new Error(typeof detail === 'string' ? detail : 'Could not generate speech.')
      }
      const blob = await response.blob()
      if (request !== controller || controller.signal.aborted) return false
      audioUrl = URL.createObjectURL(blob)
      audio = new Audio(audioUrl)
      generatedLanguage.value = requestedLanguage
      generatedText = spoken
      audio.onplay = () => { isPlaying.value = true }
      audio.onpause = () => { isPlaying.value = false }
      audio.onended = () => { isPlaying.value = false }
      if (autoplay) await play()
      return true
    } catch (cause: unknown) {
      if (request !== controller || controller.signal.aborted) return false
      speechError.value = cause instanceof TypeError
        ? 'Could not reach the local speech backend.'
        : cause instanceof Error ? cause.message : 'Could not generate speech.'
      return false
    } finally {
      signal?.removeEventListener('abort', cancel)
      if (request === controller) {
        request = null
        isPreparing.value = false
      }
    }
  }

  async function download(text: string, filename = 'assistant-answer.wav') {
    if (isPreparing.value) return
    if (generatedLanguage.value !== language.value || generatedText !== speechText(text)) {
      if (!await read(text, false)) return
    }
    if (!audioUrl) return
    const link = document.createElement('a')
    link.href = audioUrl
    link.download = filename
    document.body.append(link)
    link.click()
    link.remove()
  }

  watch(readAloud, enabled => { if (!enabled) stopPlayback() })
  onScopeDispose(reset)

  return { language, readAloud, isPreparing, isPlaying, speechError, generatedLanguage, read, play, reset, stopPlayback, download }
}
