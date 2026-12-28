export default defineEventHandler((event) => {
  if (!isProxied(event.path)) {
    return;
  }

  const headers: Record<string, string> = {};
  const address = event.node.req.socket?.remoteAddress;
  if (!getRequestHeader(event, 'x-forwarded-for') && address) {
    headers['x-forwarded-for'] = address;
  }

  return proxyRequest(event, useRuntimeConfig(event).apiBase + event.path, {
    headers,
    fetchOptions: { redirect: 'manual' },
  });
});
