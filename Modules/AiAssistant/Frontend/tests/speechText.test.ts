import assert from 'node:assert/strict'
import test from 'node:test'
import { speechText } from '../app/utils/speechText.ts'

test('removes emoji sequences and text emoticons without modifying spoken words', () => {
  assert.equal(speechText('Cześć 😊! Żółw 🐢 płynie :)'), 'Cześć ! Żółw płynie')
  assert.equal(speechText('Tak 👍🏽 👩‍👩‍👧‍👦 🇵🇱 1️⃣ ;)'), 'Tak')
  assert.equal(speechText('Czas 12:30, cena 3.14; wzór a+b.'), 'Czas 12:30, cena 3.14; wzór a+b.')
  assert.equal(speechText('😊 :)'), '')
})
