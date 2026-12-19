import assert from 'node:assert/strict'
import test from 'node:test'
import { useSpeech } from '../app/composables/useSpeech.ts'

globalThis.ref = value => ({ value })
globalThis.useRuntimeConfig = () => ({ public: { apiBase: '' } })
globalThis.onScopeDispose = () => {}
globalThis.watch = () => {}

test('saving speech generates WAV without playback and reuses matching audio', async () => {
  const requests = []
  const downloads = []
  let plays = 0
  globalThis.fetch = async (url, options) => {
    requests.push(JSON.parse(options.body))
    return new Response(new Blob(['RIFF'], { type: 'audio/wav' }))
  }
  globalThis.Audio = class {
    pause() {}
    async play() { plays++ }
  }
  globalThis.document = {
    body: { append() {} },
    createElement: () => ({ click() { downloads.push({ href: this.href, download: this.download }) }, remove() {} })
  }
  const speech = useSpeech()
  await speech.download('Hello', 'speech.wav')
  assert.equal(plays, 0)
  assert.equal(requests.length, 1)
  assert.equal(downloads[0].download, 'speech.wav')
  assert.match(downloads[0].href, /^blob:/)
  await speech.download('Hello')
  assert.equal(requests.length, 1)
  speech.language.value = 'en'
  await speech.download('Hello')
  assert.deepEqual(requests[1], { text: 'Hello', language: 'en' })
  await speech.download('Different')
  assert.equal(requests.length, 3)
  speech.reset()
})

test('reset and external cancellation do not publish stale speech or play it', async () => {
  let respond
  let plays = 0
  globalThis.fetch = () => new Promise(resolve => { respond = resolve })
  globalThis.Audio = class {
    pause() {}
    async play() { plays++ }
  }
  const speech = useSpeech()
  const pending = speech.read('Hello')
  speech.reset()
  respond(new Response(new Blob(['RIFF'])))
  assert.equal(await pending, false)
  assert.equal(speech.generatedLanguage.value, null)
  assert.equal(speech.isPreparing.value, false)
  const cancel = new AbortController()
  const second = speech.read('Hello', true, cancel.signal)
  cancel.abort()
  respond(new Response(new Blob(['RIFF'])))
  assert.equal(await second, false)
  assert.equal(speech.generatedLanguage.value, null)
  assert.equal(plays, 0)
  speech.reset()
})
