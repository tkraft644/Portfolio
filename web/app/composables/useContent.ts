export async function useContent<T>(name: 'summary' | 'about' | 'projects' | 'contact') {
  const { lang } = useLang();
  const base = import.meta.server ? useRuntimeConfig().apiBase : '';
  const headers = import.meta.server ? useRequestHeaders(['x-forwarded-for', 'x-forwarded-proto']) : undefined;

  const result = await useAsyncData(
    () => `${name}-${lang.value}`,
    () => $fetch<T>(`${base}/api/portfolio/${name}`, { query: { culture: lang.value, 'ui-culture': lang.value }, headers }),
  );

  if (result.error.value) {
    throw createError({ statusCode: 503, statusMessage: 'Content unavailable', fatal: true });
  }

  return result.data;
}
