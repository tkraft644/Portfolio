import { reducedMotion } from '~/utils/morph';

export function useTheme() {
  const theme = useState<'light' | 'dark' | null>('theme', () => null);

  function current(): 'light' | 'dark' {
    const explicit = document.documentElement.dataset.theme;
    if (explicit === 'light' || explicit === 'dark') {
      return explicit;
    }

    return window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
  }

  const sync = () => (theme.value = current());

  onMounted(() => {
    sync();
    window.matchMedia('(prefers-color-scheme: dark)').addEventListener('change', sync);
  });
  onBeforeUnmount(() => window.matchMedia('(prefers-color-scheme: dark)').removeEventListener('change', sync));

  function apply(next: 'light' | 'dark') {
    try {
      localStorage.setItem('portfolio_theme', next);
    } catch {}
    document.documentElement.dataset.theme = next;
    theme.value = next;
  }

  function toggle() {
    const next = current() === 'dark' ? 'light' : 'dark';
    if (!('startViewTransition' in document) || reducedMotion()) {
      apply(next);
      return;
    }

    void document.startViewTransition(() => apply(next)).ready.catch(() => {});
  }

  return { theme, toggle };
}
