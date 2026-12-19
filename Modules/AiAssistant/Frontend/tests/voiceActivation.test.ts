import assert from 'node:assert/strict'
import test from 'node:test'
import { afterWakePhrase, VoiceSegmenter } from '../app/utils/voiceActivation.ts'

test('wake phrase must match complete initial words and preserves the question', () => {
  assert.equal(afterWakePhrase('Asystencie, powiedz coś o żółwia.', 'asystencie'), 'powiedz coś o żółwia.')
  assert.equal(afterWakePhrase('Hej, Asystencie! Powiedz coś o żółwiach.', 'hej asystencie'), 'Powiedz coś o żółwiach.')
  assert.equal(afterWakePhrase('Hej asystencie.', 'hej asystencie'), '')
  assert.equal(afterWakePhrase('Hej asystencieńku, słuchaj', 'hej asystencie'), null)
  assert.equal(afterWakePhrase('Cześć, hej asystencie', 'hej asystencie'), null)
  assert.equal(afterWakePhrase('anything', '!!!'), null)
})

test('continuous capture discards silence and completes after speech followed by silence', () => {
  const silence = new VoiceSegmenter(0)
  assert.equal(silence.update(0, 4999), null)
  assert.equal(silence.update(0, 5000), 'discard')

  const speech = new VoiceSegmenter(0)
  assert.equal(speech.update(0.03, 300), null)
  assert.equal(speech.update(0.03, 600), null)
  assert.equal(speech.update(0, 1799), null)
  assert.equal(speech.update(0, 1800), 'utterance')

  const noise = new VoiceSegmenter(0)
  noise.update(0.03, 100)
  assert.equal(noise.update(0, 1300), 'discard')
})
