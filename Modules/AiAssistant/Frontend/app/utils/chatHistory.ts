export interface ChatMessage {
  role: 'user' | 'assistant'
  content: string
  speaker?: string
}

export interface StoryConfig {
  storyPack: string
  storyCheckpoint: string
  storyPlayer: string
  storySpeaker: string
  storySituation: string
}

export interface StoryPack {
  id: string
  name: string
  checkpoints: { id: string, label: string }[]
  characters: { id: string, name: string }[]
  defaultSituation: string
}

export interface SavedChat {
  id: string
  title: string
  model: string
  systemPrompt: string
  preset: string
  contextTokens?: number
  storyMode?: 'lost-hatch' | 'story'
  storyEpisode?: StoryEpisode
  storyPack?: string
  storyCheckpoint?: string
  storyPlayer?: string
  storySpeaker?: string
  storySituation?: string
  messages: ChatMessage[]
}

export function parseChatHistory(value: string): { chats: SavedChat[], activeId: string } {
  const data: unknown = JSON.parse(value)
  if (!isObject(data) || data.version !== 1 || !Array.isArray(data.chats) || data.chats.length > 100 ||
      typeof data.activeId !== 'string' || !data.chats.every(isChat))
    throw new Error('Saved chat history is invalid. Clear it before saving new chats.')
  const chats = data.chats
  if (new Set(chats.map(chat => chat.id)).size !== chats.length ||
      (data.activeId && !chats.some(chat => chat.id === data.activeId)))
    throw new Error('Saved chat history contains invalid chat identifiers.')
  return { chats, activeId: data.activeId }
}

function isObject(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null
}

function isChat(value: unknown): value is SavedChat {
  return isObject(value) && typeof value.id === 'string' && value.id.length > 0 &&
    typeof value.title === 'string' && typeof value.model === 'string' &&
    typeof value.systemPrompt === 'string' && value.systemPrompt.length <= 4000 &&
    typeof value.preset === 'string' && (value.contextTokens === undefined ||
      typeof value.contextTokens === 'number' && contextSizes.includes(value.contextTokens)) &&
    (value.storyMode === undefined || value.storyMode === 'lost-hatch' || value.storyMode === 'story') &&
    (value.storyEpisode === undefined || value.storyMode === 'lost-hatch' && isStoryEpisode(value.storyEpisode)) &&
    (value.storyMode === 'story'
      ? isStoryId(value.storyPack) && isStoryId(value.storyCheckpoint) && isStoryId(value.storyPlayer) && isStoryId(value.storySpeaker) &&
        value.storyPlayer !== value.storySpeaker && typeof value.storySituation === 'string' && value.storySituation.length <= 1000
      : value.storyPack === undefined && value.storyCheckpoint === undefined && value.storyPlayer === undefined &&
        value.storySpeaker === undefined && value.storySituation === undefined) && Array.isArray(value.messages) &&
    value.messages.length % 2 === 0 && value.messages.every((message: unknown, index: number) =>
      isObject(message) && message.role === (index % 2 === 0 ? 'user' : 'assistant') &&
      typeof message.content === 'string' && message.content.trim().length > 0 &&
      (message.speaker === undefined || message.role === 'assistant' && isStoryId(message.speaker)))
}

function isStoryId(value: unknown): value is string {
  return typeof value === 'string' && /^[a-z0-9][a-z0-9-]{0,39}$/.test(value)
}

function isStoryConfig(value: Record<string, unknown>): value is Record<string, unknown> & StoryConfig {
  return isStoryId(value.storyPack) && isStoryId(value.storyCheckpoint) &&
    isStoryId(value.storyPlayer) && isStoryId(value.storySpeaker) && value.storyPlayer !== value.storySpeaker &&
    typeof value.storySituation === 'string' && value.storySituation.trim().length > 0 &&
    new TextEncoder().encode(value.storySituation).length <= 1000
}

export const contextSizes = [8192, 16384, 32768, 65536, 131072]
export const storyEpisodes = ['s02e01', 's02e02', 's02e03', 's02e04'] as const
export type StoryEpisode = typeof storyEpisodes[number]
export function isStoryEpisode(value: unknown): value is StoryEpisode {
  return storyEpisodes.some(episode => episode === value)
}

export function chatRequest(model: string, messages: ChatMessage[], question: string, systemPrompt: string, preset: string, contextTokens = 16384, storyMode?: 'lost-hatch' | 'story', storyEpisode?: StoryEpisode, storyConfig?: StoryConfig) {
  if (!contextSizes.includes(contextTokens)) throw new Error('Choose a supported context size.')
  if (storyMode === 'lost-hatch' && !isStoryEpisode(storyEpisode)) throw new Error('Choose a supported story episode.')
  if (storyMode !== 'lost-hatch' && storyEpisode) throw new Error('Enable the legacy story mode before choosing an episode.')
  if (storyMode === 'story' && (!storyConfig || !isStoryConfig({ ...storyConfig })) || storyMode !== 'story' && storyConfig)
    throw new Error('Choose distinct characters and a situation up to 1,000 UTF-8 bytes.')
  const outgoing: ChatMessage[] = [...messages.map(message => ({
    role: message.role,
    content: message.speaker ? `[${message.speaker}] ${message.content}` : message.content
  })), { role: 'user', content: question.trim() }]
  // Budget UTF-8 bytes conservatively because tokenization varies between local models.
  const size = (text: string) => new TextEncoder().encode(text).length
  const budget = contextTokens - 2048 - size(systemPrompt) - 512 - (storyMode ? 4096 : 0)
  let length = outgoing.reduce((sum, item) => sum + size(item.content), 0)
  let omittedMessages = 0
  while (outgoing.length > 1 && (outgoing.length > 61 || length > budget)) {
    length -= size(outgoing[0]!.content) + size(outgoing[1]!.content)
    outgoing.splice(0, 2)
    omittedMessages += 2
  }
  if (length > budget) throw new Error('The question and instructions exceed this context budget. Increase context size or shorten the system prompt.')
  return { model, messages: outgoing, systemPrompt, preset, contextTokens, ...(storyMode ? { storyMode, storyEpisode, ...storyConfig } : {}), omittedMessages }
}
