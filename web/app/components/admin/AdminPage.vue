<script setup lang="ts">
defineProps<{ title: string; hint?: string; failure?: string }>();

const route = useRoute();
const path = route.path;
const { flash, clear } = useFlash();

useHead({ title: 'Admin' });

onBeforeUnmount(() => {
  if (flash.value?.path === path) {
    clear();
  }
});
</script>

<template>
  <div class="page-bg">
    <div class="container py-5 container-max-900">
      <div class="vs-panel">
        <div class="d-flex flex-column flex-md-row justify-content-between align-items-md-center gap-3">
          <div>
            <h1 class="mb-1">{{ title }}</h1>
            <div v-if="hint" class="text-muted">{{ hint }}</div>
            <slot name="summary" />
          </div>
          <div class="d-flex gap-2">
            <slot name="actions" />
          </div>
        </div>

        <div v-if="flash?.path === path" class="alert alert-success mt-4 mb-0" role="status">{{ flash.message }}</div>
        <div v-if="failure" class="alert alert-danger mt-4 mb-0" role="alert">{{ failure }}</div>

        <slot />
      </div>
    </div>
  </div>
</template>
