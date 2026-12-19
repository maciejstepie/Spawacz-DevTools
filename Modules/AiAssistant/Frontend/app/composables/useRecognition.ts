export type RecognitionModel = 'base' | 'small'

export function useRecognition(
  language: Ref<'pl' | 'en'>, prompt: Ref<string>, model: Ref<RecognitionModel>,
  onTranscribed?: () => Promise<void>
) {
  const apiBase = useRuntimeConfig().public.apiBase
  const isRecording = ref(false)
  const isTranscribing = ref(false)
  const recognitionError = ref('')
  let recorder: MediaRecorder | null = null
  let stream: MediaStream | null = null
  let timer: ReturnType<typeof setTimeout> | null = null
  let disposed = false
  let stopRequested = false

  function releaseMicrophone() {
    if (timer) clearTimeout(timer)
    timer = null
    stream?.getTracks().forEach(track => track.stop())
    stream = null
  }

  function stop() {
    stopRequested = true
    if (recorder?.state === 'recording') recorder.stop()
  }

  async function start() {
    if (isRecording.value || isTranscribing.value) return
    recognitionError.value = ''
    stopRequested = false
    isTranscribing.value = true
    let activeRecorder: MediaRecorder | null = null
    try {
      if (!navigator.mediaDevices?.getUserMedia || typeof MediaRecorder === 'undefined')
        throw new Error('Microphone recording is not supported in this browser.')
      stream = await navigator.mediaDevices.getUserMedia({ audio: true })
      if (disposed || stopRequested) { releaseMicrophone(); return }
      const recordingLanguage = language.value
      const recordingModel = model.value
      const initialPrompt = prompt.value
      const chunks: Blob[] = []
      let recordingFailed = false
      activeRecorder = new MediaRecorder(stream)
      recorder = activeRecorder
      activeRecorder.ondataavailable = event => { if (event.data.size) chunks.push(event.data) }
      activeRecorder.onerror = () => {
        recordingFailed = true
        recognitionError.value = 'Microphone recording failed.'
      }
      activeRecorder.onstop = async () => {
        releaseMicrophone()
        recorder = null
        isRecording.value = false
        if (disposed || recordingFailed) return
        if (!chunks.length) {
          recognitionError.value = 'The recording is empty.'
          return
        }
        isTranscribing.value = true
        let unchangedDraft = false
        try {
          const text = await transcribeBlob(new Blob(chunks), recordingLanguage, recordingModel, apiBase)
          if (!disposed) {
            unchangedDraft = prompt.value === initialPrompt
            prompt.value = unchangedDraft ? text : `${prompt.value.trim()} ${text}`.trim()
          }
        } catch (cause: unknown) {
          if (!disposed) recognitionError.value = cause instanceof TypeError
            ? 'Could not reach the local speech backend.'
            : cause instanceof Error ? cause.message : 'Could not recognize speech.'
        } finally {
          isTranscribing.value = false
        }
        if (!disposed && unchangedDraft) await onTranscribed?.()
      }
      activeRecorder.start()
      isRecording.value = true
      timer = setTimeout(stop, 30000)
    } catch (cause: unknown) {
      releaseMicrophone()
      recorder = null
      recognitionError.value = cause instanceof Error ? cause.message : 'Could not start microphone recording.'
    } finally {
      isTranscribing.value = false
    }
  }

  onScopeDispose(() => {
    disposed = true
    stop()
    releaseMicrophone()
  })

  return { isRecording, isTranscribing, recognitionError, start, stop }
}

export async function transcribeBlob(blob: Blob, language: 'pl' | 'en', model: RecognitionModel, apiBase: string, signal?: AbortSignal): Promise<string> {
  const audio = await toWav(blob)
  signal?.throwIfAborted()
  const response = await fetch(`${apiBase}/api/transcribe?language=${language}&model=${model}`, {
    method: 'POST',
    headers: { 'Content-Type': 'audio/wav' },
    body: audio,
    signal
  })
  const data: unknown = await response.json()
  if (!response.ok) {
    const detail = typeof data === 'object' && data !== null && 'detail' in data ? data.detail : null
    throw new Error(typeof detail === 'string' ? detail : 'Could not recognize speech.')
  }
  if (typeof data !== 'object' || data === null || !('text' in data) ||
      typeof data.text !== 'string' || !data.text.trim())
    throw new Error('The server returned an invalid transcription.')
  return data.text.trim()
}

async function toWav(blob: Blob): Promise<Blob> {
  const context = new AudioContext()
  try {
    const source = await context.decodeAudioData(await blob.arrayBuffer())
    const length = Math.min(Math.ceil(source.duration * 16000), 30 * 16000)
    if (!length) throw new Error('The recording is empty.')
    const offline = new OfflineAudioContext(1, length, 16000)
    const node = offline.createBufferSource()
    node.buffer = source
    node.connect(offline.destination)
    node.start()
    const samples = (await offline.startRendering()).getChannelData(0)
    const buffer = new ArrayBuffer(44 + samples.length * 2)
    const view = new DataView(buffer)
    const write = (offset: number, text: string) => {
      for (let i = 0; i < text.length; i++) view.setUint8(offset + i, text.charCodeAt(i))
    }
    write(0, 'RIFF')
    view.setUint32(4, buffer.byteLength - 8, true)
    write(8, 'WAVEfmt ')
    view.setUint32(16, 16, true)
    view.setUint16(20, 1, true)
    view.setUint16(22, 1, true)
    view.setUint32(24, 16000, true)
    view.setUint32(28, 32000, true)
    view.setUint16(32, 2, true)
    view.setUint16(34, 16, true)
    write(36, 'data')
    view.setUint32(40, samples.length * 2, true)
    for (let i = 0; i < samples.length; i++) {
      const sample = Math.max(-1, Math.min(1, samples[i] ?? 0))
      view.setInt16(44 + i * 2, sample < 0 ? sample * 0x8000 : sample * 0x7fff, true)
    }
    return new Blob([buffer], { type: 'audio/wav' })
  } finally {
    await context.close()
  }
}
