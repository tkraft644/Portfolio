export default defineNuxtPlugin(async (nuxtApp) => {
  const { session, refresh } = useSession();

  if (import.meta.server) {
    const base = useRuntimeConfig().apiBase;
    const headers = useRequestHeaders(['cookie', 'x-forwarded-for', 'x-forwarded-proto']);
    session.value = await $fetch<Session>(`${base}/api/session`, { headers }).catch(() => session.value);
  } else if (!nuxtApp.payload.serverRendered) {
    await refresh().catch(() => undefined);
  }
});
