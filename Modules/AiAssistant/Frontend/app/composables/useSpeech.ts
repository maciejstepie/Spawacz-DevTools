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

  function stopPlayback() {
    if (audio) {
      audio.pause()
      audio.currentTime = 0
    }
    isPlaying.value = false
  }

  function reset() {
    stopPlayback()
    if (audioUrl) URL.revokeObjectURL(audioUrl)
    audio = null
    audioUrl = null
    generatedLanguage.value = null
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

  async function read(text: string) {
    reset()
    isPreparing.value = true
    try {
      const response = await fetch(`${apiBase}/api/speech`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ text, language: language.value })
      })
      if (!response.ok) {
        const data: unknown = await response.json()
        const detail = typeof data === 'object' && data !== null && 'detail' in data
          ? data.detail
          : null
        throw new Error(typeof detail === 'string' ? detail : 'Could not generate speech.')
      }
      audioUrl = URL.createObjectURL(await response.blob())
      audio = new Audio(audioUrl)
      generatedLanguage.value = language.value
      audio.onplay = () => { isPlaying.value = true }
      audio.onpause = () => { isPlaying.value = false }
      audio.onended = () => { isPlaying.value = false }
      await play()
    } catch (cause: unknown) {
      speechError.value = cause instanceof TypeError
        ? 'Could not reach the local speech backend.'
        : cause instanceof Error ? cause.message : 'Could not generate speech.'
    } finally {
      isPreparing.value = false
    }
  }

  watch(readAloud, enabled => { if (!enabled) stopPlayback() })
  onScopeDispose(reset)

  return { language, readAloud, isPreparing, isPlaying, speechError, generatedLanguage, read, play, reset, stopPlayback }
}
