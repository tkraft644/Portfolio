<script setup lang="ts">
defineProps<{ label: string; value: string; hint?: string; tone?: 'good' | 'bad' | '' }>();
</script>

<template>
  <div class="tile">
    <div class="muted small">{{ label }}</div>
    <div class="tile-value" :class="tone">{{ value }}</div>
    <div v-if="hint" class="muted small">{{ hint }}</div>
  </div>
</template>
