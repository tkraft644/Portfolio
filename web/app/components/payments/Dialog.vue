<script setup lang="ts">
import { onMounted, ref } from 'vue';

defineProps<{ title: string }>();
const emit = defineEmits<{ close: [] }>();

const dialog = ref<HTMLDialogElement>();

onMounted(() => dialog.value?.showModal());
</script>

<template>
  <dialog ref="dialog" class="pay-dialog" :aria-label="title" @cancel.prevent="emit('close')" @click.self="emit('close')">
    <div class="pay-dialog-body">
      <div class="pay-dialog-head">
        <h3>{{ title }}</h3>
        <button type="button" class="btn btn-outline-dark" aria-label="Zamknij" @click="emit('close')">✕</button>
      </div>
      <slot />
    </div>
  </dialog>
</template>
