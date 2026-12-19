import assert from 'node:assert/strict'
import test from 'node:test'
import { chatRequest, parseChatHistory } from '../app/utils/chatHistory.ts'

test('chat request preserves follow-up context and per-chat instructions', () => {
  const messages = [
    { role: 'user' as const, content: 'Tell me about turtles.' },
    { role: 'assistant' as const, content: 'They are reptiles.' }
  ]
  assert.deepEqual(chatRequest('qwen', messages, ' What do they eat? ', 'Be concise', 'Pirate'), {
    model: 'qwen', messages: [...messages, { role: 'user', content: 'What do they eat?' }],
    systemPrompt: 'Be concise', preset: 'Pirate', contextTokens: 16384, omittedMessages: 0
  })
  assert.equal(messages.length, 2)
})

test('rolling context retains complete recent turns without changing saved history', () => {
  const messages = Array.from({ length: 80 }, (_, i) => ({
    role: i % 2 === 0 ? 'user' as const : 'assistant' as const, content: `message ${i}`
  }))
  const request = chatRequest('qwen', messages, 'more', '', 'Default')
  assert.equal(request.messages.length, 61)
  assert.equal(request.omittedMessages, 20)
  assert.equal(request.messages[0]?.content, 'message 20')
  assert.equal(messages.length, 80)
  const saved = { id: 'long', title: 'Long chat', model: 'qwen', preset: 'Default', systemPrompt: '', messages }
  assert.equal(parseChatHistory(JSON.stringify({ version: 1, chats: [saved], activeId: 'long' })).chats[0]?.messages.length, 80)
})

test('context budget respects chosen size, instructions, oversized replies and output reserve', () => {
  const messages = [{ role: 'user' as const, content: 'question' }, { role: 'assistant' as const, content: 'x'.repeat(12000) }]
  assert.equal(chatRequest('qwen', messages, 'more', '', 'Default', 8192).omittedMessages, 2)
  assert.equal(chatRequest('qwen', messages, 'more', '', 'Default', 32768).omittedMessages, 0)
  assert.equal(chatRequest('qwen', messages, 'more', 'x'.repeat(4000), 'Default', 16384).omittedMessages, 2)
  assert.throws(() => chatRequest('qwen', [], 'x'.repeat(4000), 'x'.repeat(4000), 'Default', 8192), /context budget/)
  assert.throws(() => chatRequest('qwen', [], 'question', '', 'Default', 123), /supported context size/)
  const budget = 8192 - 2048 - 512
  assert.equal(chatRequest('qwen', [], 'x'.repeat(budget), '', 'Default', 8192).messages.length, 1)
  assert.throws(() => chatRequest('qwen', [], 'x'.repeat(budget + 1), '', 'Default', 8192), /context budget/)
  const unicode = [{ role: 'user' as const, content: 'q' }, { role: 'assistant' as const, content: '🐢'.repeat(1500) }]
  assert.equal(chatRequest('qwen', unicode, 'more', '', 'Default', 8192).omittedMessages, 2)
})

test('story mode reserves context and survives saved chat validation', () => {
  const messages = [{ role: 'user' as const, content: 'question' }, { role: 'assistant' as const, content: 'x'.repeat(2500) }]
  assert.equal(chatRequest('qwen', messages, 'more', '', 'Default', 8192).omittedMessages, 0)
  const request = chatRequest('qwen', messages, 'more', '', 'Default', 8192, 'lost-hatch', 's02e03')
  assert.equal(request.omittedMessages, 2)
  assert.equal(request.storyMode, 'lost-hatch')
  assert.equal(request.storyEpisode, 's02e03')
  const chat = { id: 'story', title: 'Hatch', model: 'qwen', systemPrompt: '', preset: 'Default', storyMode: 'lost-hatch', storyEpisode: 's02e03', messages: [] }
  assert.equal(parseChatHistory(JSON.stringify({ version: 1, chats: [chat], activeId: 'story' })).chats[0]?.storyMode, 'lost-hatch')
  assert.throws(() => parseChatHistory(JSON.stringify({ version: 1, chats: [{ ...chat, storyMode: 'unknown' }], activeId: 'story' })), /invalid/)
  assert.throws(() => parseChatHistory(JSON.stringify({ version: 1, chats: [{ ...chat, storyEpisode: 's02e99' }], activeId: 'story' })), /invalid/)
  assert.throws(() => chatRequest('qwen', [], 'Hello', '', 'Default', 8192, 'lost-hatch'), /story episode/)
  assert.throws(() => chatRequest('qwen', [], 'Hello', '', 'Default', 8192, undefined, 's02e01'), /legacy story mode/)
  const legacy = { ...chat, storyEpisode: undefined }
  assert.equal(parseChatHistory(JSON.stringify({ version: 1, chats: [legacy], activeId: 'story' })).chats[0]?.storyEpisode, undefined)
})

test('character story preserves the situation and labels earlier speakers', () => {
  const config = { storyPack: 'lost', storyCheckpoint: 's02e03', storyPlayer: 'jack', storySpeaker: 'sayid', storySituation: 'Debate turtles.' }
  const messages = [{ role: 'user' as const, content: 'Kate?' }, { role: 'assistant' as const, content: 'Hello.', speaker: 'kate' }]
  const request = chatRequest('qwen', messages, 'Sayid?', '', 'Default', 16384, 'story', undefined, config)
  assert.equal(request.storySpeaker, 'sayid')
  assert.equal(request.storySituation, 'Debate turtles.')
  assert.deepEqual(request.messages[1], { role: 'assistant', content: '[kate] Hello.' })
  const chat = { id: 'group', title: 'Turtles', model: 'qwen', systemPrompt: '', preset: 'Default', storyMode: 'story', ...config, messages }
  assert.equal(parseChatHistory(JSON.stringify({ version: 1, chats: [chat], activeId: 'group' })).chats[0]?.messages[1]?.speaker, 'kate')
  assert.throws(() => chatRequest('qwen', [], 'hi', '', 'Default', 16384, 'story', undefined, { ...config, storySpeaker: 'jack' }), /distinct characters/)
  assert.throws(() => chatRequest('qwen', [], 'hi', '', 'Default', 16384, 'story', undefined, { ...config, storySituation: '🐢'.repeat(251) }), /1,000/)
  assert.throws(() => parseChatHistory(JSON.stringify({ version: 1, chats: [{ ...chat, storyPlayer: 'INVALID!' }], activeId: 'group' })), /invalid/)
})

test('saved chats restore context and reject corrupt or unpaired history', () => {
  const chat = {
    id: 'chat-1', title: 'Turtles', model: 'qwen', systemPrompt: 'Be concise', preset: 'Pirate',
    messages: [{ role: 'user', content: 'Turtles?' }, { role: 'assistant', content: 'Reptiles.' }]
  }
  assert.deepEqual(parseChatHistory(JSON.stringify({ version: 1, chats: [chat], activeId: chat.id })), { chats: [chat], activeId: chat.id })
  for (const value of [
    { version: 2, chats: [chat], activeId: chat.id },
    { version: 1, chats: [chat], activeId: 'missing' },
    { version: 1, chats: [chat, chat], activeId: chat.id },
    { version: 1, chats: [{ ...chat, messages: [chat.messages[0]] }], activeId: chat.id }
  ]) assert.throws(() => parseChatHistory(JSON.stringify(value)), /invalid/)
})
