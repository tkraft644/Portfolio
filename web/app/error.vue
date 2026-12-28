<script setup lang="ts">
import type { NuxtError } from '#app';

const props = defineProps<{ error: NuxtError }>();
const { t } = useLang();
const status = computed(() => props.error.statusCode ?? 500);
</script>

<template>
  <NuxtLayout>
    <div class="page-bg">
      <div class="container py-5 container-max-900">
        <div class="vs-panel">
          <h1 class="mb-3">{{ status }}</h1>
          <p>{{ t(status === 404 ? 'Error.NotFound' : 'Error.Generic') }}</p>
          <button type="button" class="btn btn-secondary" @click="clearError({ redirect: '/' })">{{ t('Error.Home') }}</button>
        </div>
      </div>
    </div>
  </NuxtLayout>
</template>
