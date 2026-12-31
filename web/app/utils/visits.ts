export const publicPaths = ['/', '/about', '/projects', '/contact', '/fun'];

export function stopwatch(now: () => number) {
  let total = 0;
  let since: number | null = null;

  return {
    start() {
      since ??= now();
    },
    stop() {
      if (since !== null) {
        total += now() - since;
        since = null;
      }
    },
    seconds: () => Math.round((total + (since === null ? 0 : now() - since)) / 1000),
  };
}

export function randomId(): string {
  const bytes = crypto.getRandomValues(new Uint8Array(16));
  bytes[6] = (bytes[6]! & 0x0f) | 0x40;
  bytes[8] = (bytes[8]! & 0x3f) | 0x80;
  const hex = [...bytes].map((byte) => byte.toString(16).padStart(2, '0')).join('');
  return `${hex.slice(0, 8)}-${hex.slice(8, 12)}-${hex.slice(12, 16)}-${hex.slice(16, 20)}-${hex.slice(20)}`;
}
