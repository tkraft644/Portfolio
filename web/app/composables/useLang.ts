import { messages, type MessageKey } from '~/utils/messages';

export function useLang() {
  const cookie = useCookie<string | null>(cultureCookie, { path: '/', maxAge: 60 * 60 * 24 * 365, sameSite: 'lax' });
  const header = import.meta.server ? useRequestHeaders(['accept-language'])['accept-language'] : undefined;
  const lang = useState<Lang>('lang', () =>
    resolveLang(cookie.value, import.meta.server ? header : navigator.languages.join(',')),
  );

  const t = (key: MessageKey, ...args: (string | number)[]) =>
    messages[lang.value][key].replace(/\{(\d+)\}/g, (_, index) => String(args[Number(index)] ?? ''));

  function setLang(next: Lang) {
    lang.value = next;
    cookie.value = cultureCookieValue(next);
  }

  return { lang, t, setLang };
}
