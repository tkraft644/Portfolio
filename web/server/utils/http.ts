const legacy: Record<string, string> = {
  '/home': '/',
  '/home/index': '/',
  '/home/about': '/about',
  '/home/projects': '/projects',
  '/home/fun': '/fun',
  '/home/contact': '/contact',
  '/home/privacy': '/privacy',
};

export function legacyTarget(path: string): string | null {
  const lower = path.toLowerCase().replace(/(?!^)\/+$/, '');
  if (lower === '/app' || lower.startsWith('/app/')) {
    return '/';
  }

  return legacy[lower] ?? null;
}

export const isProxied = (path: string) => /^\/(api\/|files\/|health(\/|\?|$))/.test(path);

export function contentSecurityPolicy(nonce: string, https: boolean): string {
  const directives = [
    "default-src 'self'",
    "base-uri 'self'",
    "object-src 'none'",
    "frame-ancestors 'none'",
    "form-action 'self'",
    "img-src 'self' data: https:",
    "font-src 'self' data:",
    "connect-src 'self'",
    "style-src 'self' 'unsafe-inline'",
    `script-src 'self' 'nonce-${nonce}'`,
  ];

  if (https) {
    directives.push('upgrade-insecure-requests');
  }

  return directives.join('; ');
}

export const addNonce = (chunk: string, nonce: string) => chunk.replace(/<script(?=[\s>])/g, `<script nonce="${nonce}"`);
