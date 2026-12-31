import type { SiteContact } from '~/utils/contact';

export default defineNuxtPlugin(async (nuxtApp) => {
  const links = useState<SocialLink[]>('social', () => []);
  const site = useState<SiteContact>('site-contact', () => ({ email: '', formEnabled: false }));
  if (!import.meta.server && nuxtApp.payload.serverRendered) {
    return;
  }

  const base = import.meta.server ? useRuntimeConfig().apiBase : '';
  const headers = import.meta.server ? useRequestHeaders(['x-forwarded-for', 'x-forwarded-proto']) : undefined;
  const contact = await $fetch<{ info: { email: string; socialLinks: SocialLink[] }; contactFormEnabled: boolean }>(`${base}/api/portfolio/contact`, { headers }).catch(() => null);
  links.value = contact?.info.socialLinks ?? [];
  site.value = { email: contact?.info.email ?? '', formEnabled: contact?.contactFormEnabled ?? false };
});
