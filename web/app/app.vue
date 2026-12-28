<script setup lang="ts">
const { lang } = useLang();

useHead({
  titleTemplate: (title) => (title ? `${title} - Portfolio` : 'Portfolio'),
  htmlAttrs: { lang },
});
</script>

<template>
  <NuxtLayout>
    <NuxtPage />
  </NuxtLayout>
</template>
