import assert from 'node:assert/strict'
import test from 'node:test'
import { useRecognition } from '../app/composables/useRecognition.ts'

globalThis.ref = value => ({ value })
globalThis.useRuntimeConfig = () => ({ public: { apiBase: '' } })
globalThis.onScopeDispose = () => {}

test('releasing push-to-talk while microphone permission is pending stops the stream', async () => {
  let grant
  let stopped = 0
  let started = 0
  Object.defineProperty(globalThis, 'navigator', {
    configurable: true,
    value: { mediaDevices: { getUserMedia: () => new Promise(resolve => { grant = resolve }) } }
  })
  globalThis.MediaRecorder = class {
    constructor() { started++ }
  }
  const recognition = useRecognition({ value: 'pl' }, { value: '' }, { value: 'base' })
  const pending = recognition.start()
  recognition.stop()
  grant({ getTracks: () => [{ stop: () => { stopped++ } }] })
  await pending
  assert.equal(stopped, 1)
  assert.equal(started, 0)
  assert.equal(recognition.isRecording.value, false)
  assert.equal(recognition.isTranscribing.value, false)
})

for (const changedDraft of [false, true]) {
  test(`successful recording notifies auto-send only when draft is unchanged (${changedDraft})`, async () => {
    let active
    let processing
    let respond
    let submissions = 0
    Object.defineProperty(globalThis, 'navigator', {
      configurable: true,
      value: { mediaDevices: { getUserMedia: async () => ({ getTracks: () => [{ stop() {} }] }) } }
    })
    globalThis.AudioContext = class {
      async decodeAudioData() { return { duration: 0.1 } }
      async close() {}
    }
    globalThis.OfflineAudioContext = class {
      createBufferSource() { return { connect() {}, start() {} } }
      async startRendering() { return { getChannelData: () => new Float32Array(1600) } }
    }
    globalThis.MediaRecorder = class {
      constructor() { active = this }
      start() { this.state = 'recording' }
      stop() {
        this.state = 'inactive'
        this.ondataavailable({ data: new Blob(['recording']) })
        processing = this.onstop()
      }
    }
    globalThis.fetch = () => new Promise(resolve => { respond = resolve })
    const prompt = { value: '' }
    const recognition = useRecognition({ value: 'en' }, prompt, { value: 'base' }, async () => {
      assert.equal(recognition.isTranscribing.value, false)
      assert.equal(prompt.value, 'Recognized question')
      submissions++
    })
    await recognition.start()
    recognition.stop()
    await new Promise(setImmediate)
    if (changedDraft) prompt.value = 'Edited while processing'
    respond(new Response(JSON.stringify({ text: 'Recognized question' })))
    await processing
    assert.equal(submissions, changedDraft ? 0 : 1)
    assert.equal(prompt.value, changedDraft ? 'Edited while processing Recognized question' : 'Recognized question')
    assert.equal(recognition.recognitionError.value, '')
    assert.equal(active.state, 'inactive')
  })
}
