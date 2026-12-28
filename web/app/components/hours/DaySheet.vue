<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref } from 'vue';

const props = defineProps<{ phone: boolean; label: string }>();
const emit = defineEmits<{ close: [] }>();

const body = ref<HTMLElement>();

function close() {
  (document.activeElement as HTMLElement | null)?.blur();
  emit('close');
}

function onKey(event: KeyboardEvent) {
  if (event.key === 'Escape' && props.phone) {
    close();
  }
}

useHead({ bodyAttrs: { class: computed(() => (props.phone ? 'sheet-open' : '')) } });

onMounted(() => {
  window.addEventListener('keydown', onKey);
  if (props.phone) {
    body.value?.focus({ preventScroll: true });
  }
});

onBeforeUnmount(() => window.removeEventListener('keydown', onKey));
</script>

<template>
  <div class="day-sheet">
    <div v-if="phone" class="sheet-backdrop" @click="close"></div>
    <div
      ref="body"
      class="sheet-body"
      :tabindex="phone ? -1 : undefined"
      :role="phone ? 'dialog' : undefined"
      :aria-modal="phone || undefined"
      :aria-label="phone ? label : undefined"
    >
      <button v-if="phone" type="button" class="btn btn-sm btn-outline-dark sheet-close" aria-label="Zamknij" @click="close">✕</button>
      <slot />
      <div v-if="phone" class="sheet-footer">
        <button type="button" class="btn btn-secondary w-100" @click="close">Gotowe</button>
      </div>
    </div>
  </div>
</template>
