<script setup lang="ts">
import HoursApp from '~/components/hours/HoursApp.vue';
import '~/hours/style.css';

definePageMeta({ middleware: 'admin' });
useHead({
  title: 'Godziny pracy',
  bodyAttrs: { class: 'hours-page' },
  link: [
    { rel: 'manifest', href: '/manifest.webmanifest' },
    { key: 'touch-icon', rel: 'apple-touch-icon', href: '/icons/hours-180.png' },
  ],
  meta: [
    { name: 'viewport', content: 'width=device-width, initial-scale=1.0, viewport-fit=cover' },
    { name: 'mobile-web-app-capable', content: 'yes' },
    { name: 'apple-mobile-web-app-capable', content: 'yes' },
    { name: 'apple-mobile-web-app-title', content: 'Godziny' },
  ],
});
</script>

<template>
  <AdminShell compact>
    <div id="hours-app">
      <HoursApp />
    </div>
  </AdminShell>
</template>
