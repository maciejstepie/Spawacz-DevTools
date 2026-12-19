import { transcribeBlob, type RecognitionModel } from './useRecognition.ts'
import { afterWakePhrase, VoiceSegmenter } from '../utils/voiceActivation.ts'

export interface VoiceSettings {
  continuousListening: boolean
  wakeWordEnabled: boolean
  wakeWord: string
  globalHotkeyEnabled: boolean
  globalHotkeyAvailable: boolean
  globalHotkey: string
}

export function useContinuousListening(
  settings: Ref<VoiceSettings | null>,
  language: Ref<'pl' | 'en'>,
  recognitionModel: Ref<RecognitionModel>,
  canCapture: Ref<boolean>,
  onQuestion: (text: string, signal: AbortSignal) => Promise<void>
) {
  const apiBase = useRuntimeConfig().public.apiBase
  const active = ref(false)
  const starting = ref(false)
  const processing = ref(false)
  const error = ref('')
  const awaitingQuestion = ref(false)
  let generation = 0
  let stream: MediaStream | null = null
  let audioContext: AudioContext | null = null
  let analyser: AnalyserNode | null = null
  let recorder: MediaRecorder | null = null
  let timer: ReturnType<typeof setInterval> | null = null
  let request: AbortController | null = null
  let discardSegment: (() => void) | null = null
  let wakeTimer: ReturnType<typeof setTimeout> | null = null

  function clearWake() {
    if (wakeTimer) clearTimeout(wakeTimer)
    wakeTimer = null
    awaitingQuestion.value = false
  }

  function waitForQuestion() {
    if (wakeTimer) clearTimeout(wakeTimer)
    awaitingQuestion.value = true
    wakeTimer = setTimeout(clearWake, 15000)
  }

  function stop() {
    generation++
    active.value = false
    starting.value = false
    clearWake()
    request?.abort()
    request = null
    if (timer) clearInterval(timer)
    timer = null
    discardSegment?.()
    discardSegment = null
    recorder = null
    stream?.getTracks().forEach(track => track.stop())
    stream = null
    analyser?.disconnect()
    analyser = null
    const closing = audioContext
    audioContext = null
    if (closing) void closing.close().catch((cause: unknown) => {
      error.value = cause instanceof Error ? cause.message : 'Could not close the microphone.'
    })
  }

  function captureSegment(session: number) {
    if (!active.value || !stream || !analyser || !canCapture.value || processing.value || recorder) return
    const source = stream
    const segmentLanguage = language.value
    const segmentModel = recognitionModel.value
    const meter = analyser
    const samples = new Float32Array(meter.fftSize)
    const segment = new VoiceSegmenter(Date.now())
    const chunks: Blob[] = []
    let result: 'utterance' | 'discard' = 'discard'
    let current: MediaRecorder
    try {
      current = new MediaRecorder(source)
    } catch (cause: unknown) {
      error.value = cause instanceof Error ? cause.message : 'Could not start continuous recording.'
      stop()
      return
    }
    recorder = current
    const finish = (decision: 'utterance' | 'discard') => {
      result = decision
      if (timer) clearInterval(timer)
      timer = null
      if (current.state === 'recording') current.stop()
    }
    discardSegment = () => finish('discard')
    current.ondataavailable = event => { if (event.data.size) chunks.push(event.data) }
    current.onerror = () => {
      if (session !== generation) return
      error.value = 'Continuous microphone recording failed.'
      stop()
    }
    current.onstop = async () => {
      if (recorder === current) {
        recorder = null
        discardSegment = null
      }
      if (session !== generation || !active.value) return
      if (result === 'utterance' && chunks.length && canCapture.value) {
        processing.value = true
        const controller = new AbortController()
        request = controller
        try {
          const text = await transcribeBlob(new Blob(chunks), segmentLanguage, segmentModel, apiBase, controller.signal)
          if (session !== generation || !active.value) return
          const voice = settings.value
          if (!voice || !canCapture.value) return
          let question: string | null = text
          if (voice.wakeWordEnabled && !awaitingQuestion.value) {
            question = afterWakePhrase(text, voice.wakeWord)
            if (question === '') waitForQuestion()
          } else if (awaitingQuestion.value) {
            clearWake()
          }
          if (question) await onQuestion(question, controller.signal)
        } catch (cause: unknown) {
          if (session !== generation || !active.value) return
          error.value = cause instanceof TypeError
            ? 'Could not reach the local speech backend.'
            : cause instanceof Error ? cause.message : 'Could not recognize speech.'
          stop()
        } finally {
          if (request === controller) request = null
          processing.value = false
          if (session === generation && active.value && awaitingQuestion.value && !wakeTimer) waitForQuestion()
        }
      }
      if (result === 'discard' && awaitingQuestion.value && !wakeTimer) waitForQuestion()
      if (session === generation && active.value) captureSegment(session)
    }
    try {
      current.start()
      timer = setInterval(() => {
        meter.getFloatTimeDomainData(samples)
        let sum = 0
        for (const sample of samples) sum += sample * sample
        const level = Math.sqrt(sum / samples.length)
        if (level >= 0.015 && awaitingQuestion.value && wakeTimer) {
          clearTimeout(wakeTimer)
          wakeTimer = null
        }
        const decision = segment.update(level, Date.now())
        if (decision) finish(decision)
      }, 100)
    } catch (cause: unknown) {
      recorder = null
      error.value = cause instanceof Error ? cause.message : 'Could not start continuous recording.'
      stop()
    }
  }

  async function start() {
    if (active.value || starting.value) return
    if (!settings.value?.continuousListening) {
      error.value = 'Enable continuous listening in DevTools settings first.'
      return
    }
    if (!navigator.mediaDevices?.getUserMedia || typeof MediaRecorder === 'undefined') {
      error.value = 'Microphone recording is not supported in this browser.'
      return
    }
    const session = ++generation
    starting.value = true
    error.value = ''
    let context: AudioContext | null = null
    let acquired: MediaStream | null = null
    try {
      context = new AudioContext()
      acquired = await navigator.mediaDevices.getUserMedia({ audio: true })
      if (session !== generation) {
        acquired.getTracks().forEach(track => track.stop())
        await context.close()
        return
      }
      await context.resume()
      if (session !== generation) {
        acquired.getTracks().forEach(track => track.stop())
        await context.close()
        return
      }
      stream = acquired
      audioContext = context
      analyser = context.createAnalyser()
      analyser.fftSize = 2048
      context.createMediaStreamSource(acquired).connect(analyser)
      for (const track of acquired.getAudioTracks()) {
        track.onended = () => {
          if (session !== generation) return
          error.value = 'The microphone was disconnected.'
          stop()
        }
      }
      active.value = true
      captureSegment(session)
    } catch (cause: unknown) {
      acquired?.getTracks().forEach(track => track.stop())
      if (context && context.state !== 'closed') await context.close()
      if (session === generation) {
        error.value = cause instanceof Error ? cause.message : 'Could not start continuous listening.'
        stop()
      }
    } finally {
      if (session === generation) starting.value = false
    }
  }

  watch(canCapture, enabled => {
    if (!active.value) return
    if (!enabled) discardSegment?.()
    else captureSegment(generation)
  }, { flush: 'sync' })
  watch(processing, value => {
    if (!value && active.value) captureSegment(generation)
  })
  onScopeDispose(stop)

  return { active, starting, processing, error, awaitingQuestion, start, stop }
}
