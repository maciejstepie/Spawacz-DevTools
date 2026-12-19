export function afterWakePhrase(text: string, phrase: string): string | null {
  const words = [...text.matchAll(/[\p{L}\p{N}]+/gu)]
  const wake = [...phrase.matchAll(/[\p{L}\p{N}]+/gu)].map(match => match[0].toLocaleLowerCase())
  if (!wake.length || words.length < wake.length) return null
  for (let i = 0; i < wake.length; i++) {
    if (words[i]?.[0].toLocaleLowerCase() !== wake[i]) return null
  }
  const last = words[wake.length - 1]
  if (!last || last.index === undefined) return null
  return text.slice(last.index + last[0].length).replace(/^[^\p{L}\p{N}]+/u, '').trim()
}

export class VoiceSegmenter {
  private readonly started: number
  private speechStart: number | null = null
  private lastSpeech: number | null = null

  constructor(started: number) {
    this.started = started
  }

  update(level: number, now: number): 'utterance' | 'discard' | null {
    if (level >= 0.015) {
      this.speechStart ??= now
      this.lastSpeech = now
    }
    const speechDuration = this.speechStart !== null && this.lastSpeech !== null
      ? this.lastSpeech - this.speechStart
      : 0
    if (now - this.started >= 29000)
      return speechDuration >= 150 ? 'utterance' : 'discard'
    if (this.lastSpeech !== null && now - this.lastSpeech >= 1200)
      return speechDuration >= 150 ? 'utterance' : 'discard'
    if (this.lastSpeech === null && now - this.started >= 5000) return 'discard'
    return null
  }
}
