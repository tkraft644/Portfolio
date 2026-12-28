export default defineNuxtPlugin(async (nuxtApp) => {
  const links = useState<SocialLink[]>('social', () => []);
  if (!import.meta.server && nuxtApp.payload.serverRendered) {
    return;
  }

  const base = import.meta.server ? useRuntimeConfig().apiBase : '';
  const headers = import.meta.server ? useRequestHeaders(['x-forwarded-for', 'x-forwarded-proto']) : undefined;
  const contact = await $fetch<{ info: { socialLinks: SocialLink[] } }>(`${base}/api/portfolio/contact`, { headers }).catch(() => null);
  links.value = contact?.info.socialLinks ?? [];
});
