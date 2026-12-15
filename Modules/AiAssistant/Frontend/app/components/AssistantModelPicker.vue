<script setup lang="ts">
defineProps<{
  id: string
  models: string[]
  error: string
  disabled: boolean
}>()
defineEmits<{ retry: [] }>()
const model = defineModel<string>({ required: true })
</script>

<template>
  <div>
    <label :for="id" class="mb-2 block text-sm font-medium">Model</label>
    <USelect
      :id="id"
      v-model="model"
      :items="models"
      :disabled="disabled || !models.length"
      class="w-full"
      placeholder="Select an installed model"
    />
    <div v-if="error" role="alert" class="mt-3 flex flex-wrap items-center gap-2 text-sm text-red-700">
      <span>{{ error }}</span>
      <UButton type="button" color="neutral" variant="outline" size="xs" @click="$emit('retry')">Retry</UButton>
    </div>
  </div>
</template>
