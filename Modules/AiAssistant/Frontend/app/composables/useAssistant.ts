export function useAssistant() {
  const apiBase = useRuntimeConfig().public.apiBase
  const prompt = ref('')
  const answer = ref('')
  const error = ref('')
  const isLoading = ref(false)
  const models = ref<string[]>([])
  const model = ref('')
  const modelError = ref('')
  const isLoadingModels = ref(false)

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
      if (!models.value.includes(model.value)) {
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

  async function submitQuestion(): Promise<boolean> {
    const question = prompt.value.trim()
    if (!question || !model.value || isLoading.value) return false

    isLoading.value = true
    answer.value = ''
    error.value = ''
    try {
      const response = await fetch(`${apiBase}/api/chat`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ prompt: question, model: model.value })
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
      answer.value = data.answer
      return true
    } catch (cause: unknown) {
      error.value = cause instanceof TypeError
        ? `Could not reach the local backend at ${apiBase}. Check that it is running.`
        : cause instanceof Error ? cause.message : 'The request failed.'
      return false
    } finally {
      isLoading.value = false
    }
  }

  onMounted(loadModels)

  return { prompt, answer, error, isLoading, models, model, modelError, isLoadingModels, loadModels, submitQuestion }
}
