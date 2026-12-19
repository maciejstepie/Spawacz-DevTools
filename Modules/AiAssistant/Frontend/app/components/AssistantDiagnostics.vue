<script setup lang="ts">
const apiBase = useRuntimeConfig().public.apiBase
const snapshot = ref<{ enabled: boolean, path: string | null, entries: unknown[], error: string | null } | null>(null)
const error = ref('')
const busy = ref(false)
const runtime = ref<{ requested: string, loaded: string | null, cpuFallback: boolean, information: string | null } | null>(null)

async function refresh() {
  busy.value = true
  error.value = ''
  try {
    const response = await fetch(`${apiBase}/api/diagnostics`)
    if (!response.ok) throw new Error('Could not load diagnostics.')
    const data: unknown = await response.json()
    if (typeof data !== 'object' || data === null || !('enabled' in data) || typeof data.enabled !== 'boolean' ||
        !('entries' in data) || !Array.isArray(data.entries) || !('path' in data) ||
        (data.path !== null && typeof data.path !== 'string') || !('error' in data) ||
        (data.error !== null && typeof data.error !== 'string'))
      throw new Error('The backend returned invalid diagnostics.')
    snapshot.value = { enabled: data.enabled, path: data.path, entries: data.entries, error: data.error }
    const runtimeResponse = await fetch(`${apiBase}/api/recognition-runtime`)
    if (!runtimeResponse.ok) throw new Error('Could not load speech runtime diagnostics.')
    const status: unknown = await runtimeResponse.json()
    if (typeof status !== 'object' || status === null || !('requested' in status) || typeof status.requested !== 'string' ||
        !('loaded' in status) || status.loaded !== null && typeof status.loaded !== 'string' ||
        !('cpuFallback' in status) || typeof status.cpuFallback !== 'boolean' ||
        !('information' in status) || status.information !== null && typeof status.information !== 'string')
      throw new Error('The backend returned invalid speech runtime diagnostics.')
    runtime.value = { requested: status.requested, loaded: status.loaded, cpuFallback: status.cpuFallback, information: status.information }
  } catch (cause: unknown) {
    error.value = cause instanceof Error ? cause.message : 'Could not load diagnostics.'
  } finally {
    busy.value = false
  }
}

async function clear() {
  if (!confirm('Delete the current and previous diagnostic log files?')) return
  busy.value = true
  error.value = ''
  try {
    const response = await fetch(`${apiBase}/api/diagnostics/clear`, { method: 'POST' })
    if (!response.ok) throw new Error('Could not clear diagnostic logs.')
    await refresh()
  } catch (cause: unknown) {
    error.value = cause instanceof Error ? cause.message : 'Could not clear diagnostic logs.'
  } finally {
    busy.value = false
  }
}
onMounted(refresh)
</script>

<template>
  <UCard class="mt-4 min-w-0">
      <h3 class="text-base font-semibold">
        Assistant diagnostic logs
      </h3>
      <p class="my-3 text-sm text-slate-500">Opt in to text logging in DevTools Settings and restart. Logs contain private transcripts, exact Ollama requests and answers. Audio is never saved.</p>
      <div class="flex flex-wrap gap-2">
        <UButton color="neutral" variant="outline" :disabled="busy" @click="refresh">Refresh logs</UButton>
        <UButton v-if="snapshot?.enabled" color="neutral" variant="outline" :disabled="busy" @click="clear">Clear logs</UButton>
      </div>
      <p v-if="error || snapshot?.error" role="alert" class="mt-2 text-sm text-red-700">{{ error || snapshot?.error }}</p>
      <p v-if="snapshot && !snapshot.enabled" class="mt-2 text-sm">Diagnostic logging is disabled.</p>
      <p v-if="snapshot?.path" class="mt-3 break-all text-xs text-slate-500">{{ snapshot.path }}</p>
      <section v-if="runtime" class="mt-4 rounded-lg bg-slate-50 p-4 text-sm">
        <h4 class="font-semibold">Speech recognition runtime</h4>
        <p>Requested: {{ runtime.requested }}. Loaded: {{ runtime.loaded ?? 'Not initialized - record speech first, then refresh.' }}</p>
        <p v-if="runtime.cpuFallback" role="alert" class="mt-2 text-amber-800">CUDA could not be loaded. Speech recognition is using CPU. Check the NVIDIA driver and CUDA 12 toolkit installation, then restart DevTools.</p>
        <p class="mt-2 text-slate-500">CUDA runtime selection is not a GPU utilization measurement. Some recognition work still uses CPU. Ollama selects its own processor independently; check with ollama ps during an answer.</p>
        <pre v-if="runtime.information" class="mt-2 whitespace-pre-wrap break-words text-xs">{{ runtime.information }}</pre>
      </section>
      <pre v-if="snapshot?.entries.length" class="mt-3 max-h-96 overflow-auto whitespace-pre-wrap break-words rounded-lg bg-slate-50 p-4 font-mono text-xs leading-relaxed text-slate-700 ring ring-inset ring-slate-200">{{ JSON.stringify(snapshot.entries, null, 2) }}</pre>
      <p v-else-if="snapshot?.enabled" class="mt-3 text-sm text-slate-500">No entries in this server session yet.</p>
  </UCard>
</template>
