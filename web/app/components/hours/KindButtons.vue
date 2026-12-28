<script setup lang="ts">
import type { DayKind } from '~/hours/types';

defineProps<{ current?: DayKind }>();
defineEmits<{ pick: [kind: DayKind] }>();

const kinds: [DayKind, string][] = [
  ['Work', 'Praca'],
  ['Free', 'Wolne'],
  ['TimeOff', 'Odbiór'],
];
</script>

<template>
  <div class="kinds">
    <button
      v-for="[kind, label] in kinds"
      :key="kind"
      type="button"
      class="btn btn-sm"
      :class="current === kind ? 'btn-secondary' : 'btn-outline-dark'"
      @click="$emit('pick', kind)"
    >
      {{ label }}
    </button>
  </div>
</template>
