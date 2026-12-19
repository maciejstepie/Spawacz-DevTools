import { chatRequest, isStoryEpisode, parseChatHistory, storyEpisodes, type SavedChat, type StoryEpisode } from '../utils/chatHistory'

export function useAssistant() {
  const apiBase = useRuntimeConfig().public.apiBase
  const prompt = ref('')
  const chats = ref<SavedChat[]>([])
  const activeId = ref('')
  const currentChat = computed(() => chats.value.find(chat => chat.id === activeId.value))
  const messages = computed(() => currentChat.value?.messages ?? [])
  const answer = computed(() => messages.value.at(-1)?.role === 'assistant' ? messages.value.at(-1)?.content ?? '' : '')
  const pendingQuestion = ref('')
  const error = ref('')
  const isLoading = ref(false)
  const models = ref<string[]>([])
  const model = ref('')
  const modelError = ref('')
  const isLoadingModels = ref(false)
  const systemPrompt = ref('')
  const preset = ref('Default')
  const contextTokens = ref(16384)
  const storyMode = ref<'off' | 'lost-hatch'>('off')
  const storyEpisode = ref<StoryEpisode>('s02e03')
  const storyScenarios = ref<{ label: string, value: StoryEpisode }[]>([])
  const legacyStoryChat = computed(() => currentChat.value?.storyMode && !currentChat.value.storyEpisode && messages.value.length > 0)
  const contextNotice = computed(() => {
    try {
      if (legacyStoryChat.value) return 'This story chat predates episode cutoffs. Start a new chat to avoid leaking later knowledge.'
      const { omittedMessages } = chatRequest(model.value, messages.value, prompt.value.trim() || '…', systemPrompt.value, preset.value, contextTokens.value, storyMode.value === 'off' ? undefined : storyMode.value, storyMode.value === 'off' ? undefined : storyEpisode.value)
      return omittedMessages ? `Next request omits ${omittedMessages / 2} older turn(s). Full history stays visible and saved; omitted turns are not summarized.` : ''
    } catch (cause: unknown) {
      return cause instanceof Error ? cause.message : 'Could not prepare conversation context.'
    }
  })
  const presets = ref<string[]>([])
  const settingsError = ref('')
  const storageError = ref('')
  const chatSettingsReady = ref(false)
  let defaults = { systemPrompt: '', preset: 'Default' }
  let storageReadable = true
  let lastSavedValue: string | null = null
  const storageKey = 'spawacz-assistant-chats-v1'

  function persist() {
    if (!storageReadable) return
    try {
      if (localStorage.getItem(storageKey) !== lastSavedValue) {
        storageReadable = false
        storageError.value = 'Saved chats changed in another tab. Reload this page before saving to avoid overwriting them.'
        return
      }
      const value = JSON.stringify({ version: 1, chats: chats.value, activeId: activeId.value })
      localStorage.setItem(storageKey, value)
      lastSavedValue = value
      storageError.value = ''
    } catch (cause: unknown) {
      storageError.value = cause instanceof Error ? `Could not save chats: ${cause.message}` : 'Could not save chats.'
    }
  }

  function updateChatOptions() {
    const chat = currentChat.value
    if (!chat) return
    chat.model = model.value
    chat.systemPrompt = systemPrompt.value
    chat.preset = preset.value
    chat.contextTokens = contextTokens.value
    if (!chat.messages.length) {
      chat.storyMode = storyMode.value === 'off' ? undefined : storyMode.value
      chat.storyEpisode = storyMode.value === 'off' ? undefined : storyEpisode.value
    }
    persist()
  }

  function selectChat(id: string) {
    if (isLoading.value) return
    const chat = chats.value.find(item => item.id === id)
    if (!chat) return
    activeId.value = id
    prompt.value = ''
    error.value = ''
    model.value = chat.model || model.value
    systemPrompt.value = chat.systemPrompt
    preset.value = chat.preset
    contextTokens.value = chat.contextTokens ?? 16384
    storyMode.value = chat.storyMode ?? 'off'
    storyEpisode.value = chat.storyEpisode ?? 's02e03'
    persist()
  }

  function newChat() {
    if (isLoading.value || !chatSettingsReady.value) return
    if (chats.value.length >= 100) {
      storageError.value = 'There are already 100 saved chats. Delete a chat before starting another.'
      return
    }
    const chat: SavedChat = {
      id: crypto.randomUUID(), title: 'New chat', model: model.value,
      systemPrompt: defaults.systemPrompt, preset: defaults.preset, contextTokens: contextTokens.value, messages: []
    }
    chats.value.unshift(chat)
    selectChat(chat.id)
  }

  function deleteChat() {
    if (isLoading.value || !currentChat.value) return
    chats.value = chats.value.filter(chat => chat.id !== activeId.value)
    activeId.value = ''
    if (chats.value[0]) selectChat(chats.value[0].id)
    else newChat()
    persist()
  }

  function clearSavedChats() {
    try {
      localStorage.removeItem(storageKey)
      lastSavedValue = null
      storageReadable = true
      chats.value = []
      activeId.value = ''
      newChat()
    } catch (cause: unknown) {
      storageError.value = cause instanceof Error ? `Could not clear saved chats: ${cause.message}` : 'Could not clear saved chats.'
    }
  }

  async function loadChatSettings() {
    settingsError.value = ''
    try {
      const response = await fetch(`${apiBase}/api/chat-settings`)
      if (!response.ok) throw new Error('Could not load chat settings.')
      const data: unknown = await response.json()
      if (typeof data !== 'object' || data === null || !('systemPrompt' in data) || typeof data.systemPrompt !== 'string' ||
          !('preset' in data) || typeof data.preset !== 'string' || !('presets' in data) || !Array.isArray(data.presets) ||
          !data.presets.every(item => typeof item === 'string') || !data.presets.includes(data.preset))
        throw new Error('The server returned invalid chat settings.')
      defaults = { systemPrompt: data.systemPrompt, preset: data.preset }
      if (!('storyScenarios' in data) || typeof data.storyScenarios !== 'object' ||
          data.storyScenarios === null || Array.isArray(data.storyScenarios))
        throw new Error('The server returned invalid story scenarios.')
      const scenarios = Object.entries(data.storyScenarios).map(([id, title]) => {
        if (!isStoryEpisode(id) || typeof title !== 'string' || !title.trim())
          throw new Error('The server returned an invalid story scenario.')
        return { label: `${id.toUpperCase()} - ${title}`, value: id }
      })
      if (scenarios.length !== storyEpisodes.length) throw new Error('The server returned incomplete story scenarios.')
      storyScenarios.value = scenarios
      presets.value = data.presets
      chatSettingsReady.value = true
      if (currentChat.value) selectChat(currentChat.value.id)
      else newChat()
    } catch (cause: unknown) {
      settingsError.value = cause instanceof Error ? cause.message : 'Could not load chat settings.'
    }
  }

  async function loadModels() {
    isLoadingModels.value = true
    modelError.value = ''
    try {
      const response = await fetch(`${apiBase}/api/models`)
      const data: unknown = await response.json()
      if (!response.ok) {
        const detail = typeof data === 'object' && data !== null && 'detail' in data
          ? data.detail
          : null
        throw new Error(typeof detail === 'string' ? detail : 'Could not load models.')
      }
      if (typeof data !== 'object' || data === null || !('models' in data) ||
          !Array.isArray(data.models) || !data.models.every(item => typeof item === 'string') ||
          !('default' in data) || typeof data.default !== 'string') {
        throw new Error('The server returned an invalid model list.')
      }
      models.value = data.models
      if (!model.value) {
        model.value = models.value.includes(data.default) ? data.default : (models.value[0] ?? '')
      }
      if (!models.value.length) {
        modelError.value = 'No local chat models found. Download one with Ollama, then retry.'
      }
    } catch (cause: unknown) {
      models.value = []
      model.value = ''
      modelError.value = cause instanceof TypeError
        ? `Could not reach the local backend at ${apiBase}. Check that it is running.`
        : cause instanceof Error ? cause.message : 'Could not load models.'
    } finally {
      isLoadingModels.value = false
    }
  }

  async function submitQuestion(signal?: AbortSignal): Promise<boolean> {
    const question = prompt.value.trim()
    if (!question || !model.value || isLoading.value || !currentChat.value || !chatSettingsReady.value) return false

    isLoading.value = true
    pendingQuestion.value = question
    error.value = ''
    try {
      const chat = currentChat.value
      if (legacyStoryChat.value) throw new Error('This story chat predates episode cutoffs. Start a new chat.')
      const { omittedMessages, ...payload } = chatRequest(model.value, chat.messages, question, systemPrompt.value, preset.value, contextTokens.value, storyMode.value === 'off' ? undefined : storyMode.value, storyMode.value === 'off' ? undefined : storyEpisode.value)
      updateChatOptions()
      const response = await fetch(`${apiBase}/api/chat`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(payload),
        signal
      })
      const data: unknown = await response.json()
      if (!response.ok) {
        const detail = typeof data === 'object' && data !== null && 'detail' in data
          ? data.detail
          : null
        throw new Error(typeof detail === 'string' ? detail : 'The question could not be processed.')
      }
      if (typeof data !== 'object' || data === null || !('answer' in data) ||
          typeof data.answer !== 'string' || !data.answer.trim()) {
        throw new Error('The server returned an invalid answer.')
      }
      chat.messages.push({ role: 'user', content: question }, { role: 'assistant', content: data.answer })
      if (chat.messages.length === 2) chat.title = question.slice(0, 70)
      if (prompt.value.trim() === question) prompt.value = ''
      persist()
      return true
    } catch (cause: unknown) {
      error.value = signal?.aborted ? 'Request cancelled.' : cause instanceof TypeError
        ? `Could not reach the local backend at ${apiBase}. Check that it is running.`
        : cause instanceof Error ? cause.message : 'The request failed.'
      return false
    } finally {
      isLoading.value = false
      pendingQuestion.value = ''
    }
  }

  onMounted(async () => {
    try {
      const saved = localStorage.getItem(storageKey)
      lastSavedValue = saved
      if (saved) {
        const data = parseChatHistory(saved)
        chats.value = data.chats
        activeId.value = data.activeId
        const chat = currentChat.value
        if (chat) {
          model.value = chat.model
          systemPrompt.value = chat.systemPrompt
          preset.value = chat.preset
          contextTokens.value = chat.contextTokens ?? 16384
          storyMode.value = chat.storyMode ?? 'off'
          storyEpisode.value = chat.storyEpisode ?? 's02e03'
        }
      }
    } catch (cause: unknown) {
      storageReadable = false
      storageError.value = cause instanceof Error ? `Could not load saved chats: ${cause.message}` : 'Could not load saved chats.'
    }
    await Promise.all([loadModels(), loadChatSettings()])
    if (currentChat.value && !currentChat.value.model) updateChatOptions()
  })

  return {
    prompt, answer, error, isLoading, models, model, modelError, isLoadingModels, loadModels, submitQuestion,
    chats, activeId, messages, pendingQuestion, systemPrompt, preset, presets, settingsError, storageError,
    chatSettingsReady, newChat, selectChat, deleteChat, updateChatOptions, persist, clearSavedChats, loadChatSettings,
    contextTokens, contextNotice, storyMode, storyEpisode, storyScenarios
  }
}
