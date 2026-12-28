export type Lang = 'pl' | 'en';

export const cultureCookie = '.AspNetCore.Culture';

const isLang = (value: string): value is Lang => value === 'pl' || value === 'en';

export const cultureCookieValue = (lang: Lang) => `c=${lang}|uic=${lang}`;

export function resolveLang(cookie: string | null | undefined, acceptLanguage: string | null | undefined): Lang {
  const stored = /(?:^|\|)uic=([a-z]{2})/i.exec(cookie ?? '')?.[1]?.toLowerCase();
  if (stored && isLang(stored)) {
    return stored;
  }

  const preferred = (acceptLanguage ?? '')
    .split(',')
    .map((part) => {
      const [tag = '', ...parameters] = part.trim().split(';');
      const quality = parameters.map((item) => item.trim()).find((item) => item.startsWith('q='));
      return { lang: tag.slice(0, 2).toLowerCase(), quality: quality ? Number(quality.slice(2)) : 1 };
    })
    .filter((item) => isLang(item.lang) && item.quality > 0)
    .sort((a, b) => b.quality - a.quality)[0]?.lang;

  return (preferred as Lang | undefined) ?? 'pl';
}
