import { randomBytes } from 'node:crypto';

export default defineNitroPlugin((nitroApp) => {
  nitroApp.hooks.hook('render:html', (html, { event }) => {
    if (import.meta.dev) {
      return;
    }

    const nonce = randomBytes(16).toString('base64');
    const https = getRequestProtocol(event) === 'https';

    for (const part of ['head', 'bodyPrepend', 'bodyAppend'] as const) {
      html[part] = html[part].map((chunk) => addNonce(chunk, nonce));
    }

    setResponseHeader(event, 'Content-Security-Policy', contentSecurityPolicy(nonce, https));
    setResponseHeader(event, 'Cache-Control', 'no-cache');
    if (https) {
      setResponseHeader(event, 'Strict-Transport-Security', 'max-age=2592000');
    }
  });
});
