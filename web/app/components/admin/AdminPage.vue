<script setup lang="ts">
defineProps<{ title: string; hint?: string; failure?: string; crumb?: string }>();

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
  <AdminShell :crumb="crumb">
    <header class="admin-head">
      <h2>{{ title }}</h2>
      <div class="d-flex gap-2">
        <slot name="actions" />
      </div>
    </header>
    <p v-if="hint" class="admin-hint">{{ hint }}</p>

    <div v-if="flash?.path === path" class="alert alert-success" role="status">{{ flash.message }}</div>
    <div v-if="failure" class="alert alert-danger" role="alert">{{ failure }}</div>

    <slot />
  </AdminShell>
</template>
