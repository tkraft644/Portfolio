<script setup lang="ts">
const { lang } = useLang();
const route = useRoute();
const { siteUrl } = useRuntimeConfig().public;
const pageUrl = computed(() => `${siteUrl}${route.path}`);
const preview = `${siteUrl}/img/og.png`;

useHead({
  titleTemplate: (title) => (title ? `${title} - Tomasz Kraft` : 'Tomasz Kraft'),
  htmlAttrs: { lang },
  link: [{ rel: 'canonical', href: pageUrl }],
});

useSeoMeta({
  ogType: 'website',
  ogSiteName: 'Tomasz Kraft',
  ogUrl: pageUrl,
  ogLocale: () => (lang.value === 'pl' ? 'pl_PL' : 'en_US'),
  ogImage: preview,
  ogImageWidth: 1200,
  ogImageHeight: 630,
  ogImageAlt: 'Tomasz Kraft, .NET Developer',
  twitterCard: 'summary_large_image',
});
</script>

<template>
  <NuxtLayout>
    <NuxtPage />
  </NuxtLayout>
</template>
