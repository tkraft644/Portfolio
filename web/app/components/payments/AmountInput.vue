<script setup lang="ts">
import { formatAmount, parseAmount } from '~/payments/calculator';

const props = defineProps<{ value: number; label: string }>();
const emit = defineEmits<{ commit: [value: number] }>();

function commit(event: Event) {
  const input = event.target as HTMLInputElement;
  const value = parseAmount(input.value);
  input.value = formatAmount(value ?? props.value);
  if (value !== null && value !== props.value) {
    emit('commit', value);
  }
}

const select = (event: Event) => (event.target as HTMLInputElement).select();
const leave = (event: Event) => (event.target as HTMLInputElement).blur();
</script>

<template>
  <input
    class="form-control pay-amount"
    inputmode="decimal"
    :value="formatAmount(value)"
    :aria-label="label"
    @focus="select"
    @change="commit"
    @keydown.enter="leave"
  />
</template>
