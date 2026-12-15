<script setup lang="ts">
defineProps<{ id: string, disabled: boolean }>()
const language = defineModel<'pl' | 'en'>('language', { required: true })
const readAloud = defineModel<boolean>('readAloud', { required: true })
const languages = [{ label: 'Polish', value: 'pl' }, { label: 'English', value: 'en' }]
</script>

<template>
  <div class="flex flex-wrap items-center gap-4 lg:items-start lg:flex-col">
    <USwitch v-model="readAloud" label="Read answer aloud" :disabled="disabled" />
    <div class="flex items-center gap-2">
      <label :for="id" class="text-sm text-slate-600">Voice</label>
      <USelect :id="id" v-model="language" :items="languages" :disabled="disabled" />
    </div>
  </div>
</template>
