import assert from 'node:assert/strict'
import test from 'node:test'
import { useContinuousListening } from '../app/composables/useContinuousListening.ts'

globalThis.ref = value => ({ value })
globalThis.useRuntimeConfig = () => ({ public: { apiBase: '' } })
globalThis.onScopeDispose = () => {}
globalThis.watch = () => {}

for (const stage of ['transcription', 'question']) {
  test(`stopping continuous listening cancels ${stage} and releases the microphone`, async t => {
    let tick
    let now = 0
    let level = 0.1
    let stopped = 0
    let processing
    let signal
    t.mock.method(Date, 'now', () => now)
    t.mock.method(globalThis, 'setInterval', callback => { tick = callback; return 1 })
    t.mock.method(globalThis, 'clearInterval', () => {})
    Object.defineProperty(globalThis, 'navigator', {
      configurable: true,
      value: { mediaDevices: { getUserMedia: async () => ({
        getTracks: () => [{ stop() { stopped++ } }], getAudioTracks: () => []
      }) } }
    })
    globalThis.AudioContext = class {
      createAnalyser() { return { fftSize: 1, getFloatTimeDomainData: samples => samples.fill(level), disconnect() {} } }
      createMediaStreamSource() { return { connect() {} } }
      async resume() {}
      async close() {}
      async decodeAudioData() { return { duration: 0.1 } }
    }
    globalThis.OfflineAudioContext = class {
      createBufferSource() { return { connect() {}, start() {} } }
      async startRendering() { return { getChannelData: () => new Float32Array(1600) } }
    }
    globalThis.MediaRecorder = class {
      start() { this.state = 'recording' }
      stop() {
        this.state = 'inactive'
        this.ondataavailable({ data: new Blob(['recording']) })
        processing = this.onstop()
      }
    }
    const waitForCancellation = current => {
      signal = current
      return new Promise((resolve, reject) => {
        current.addEventListener('abort', () => reject(new DOMException('Aborted', 'AbortError')), { once: true })
      })
    }
    globalThis.fetch = async (url, options) => stage === 'transcription'
      ? waitForCancellation(options.signal)
      : new Response(JSON.stringify({ text: 'A detected question' }), { headers: { 'Content-Type': 'application/json' } })
    let questions = 0
    const listening = useContinuousListening(
      { value: { continuousListening: true, wakeWordEnabled: false } },
      { value: 'en' }, { value: 'base' }, { value: true },
      async (text, current) => { questions++; await waitForCancellation(current) }
    )
    await listening.start()
    now = 100
    tick()
    now = 300
    tick()
    level = 0
    now = 1600
    tick()
    await new Promise(setImmediate)
    assert.ok(signal, `${stage} did not start`)
    assert.equal(listening.processing.value, true)
    listening.stop()
    await processing
    assert.equal(signal.aborted, true)
    assert.equal(stopped, 1)
    assert.equal(listening.active.value, false)
    assert.equal(listening.processing.value, false)
    assert.equal(listening.error.value, '')
    assert.equal(questions, stage === 'question' ? 1 : 0)
  })
}
