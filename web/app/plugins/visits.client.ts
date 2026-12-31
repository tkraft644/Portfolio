import { publicPaths, randomId, stopwatch } from '~/utils/visits';

const OWNER_KEY = 'portfolio_no_stats';

export default defineNuxtPlugin((nuxtApp) => {
  const router = useRouter();
  const { session } = useSession();
  const { lang } = useLang();
  const visitId = randomId();
  let current: { viewId: string; path: string; clock: ReturnType<typeof stopwatch> } | null = null;
  let referrer = externalReferrer();

  function externalReferrer() {
    try {
      const host = new URL(document.referrer).hostname;
      return host === location.hostname ? null : host;
    } catch {
      return null;
    }
  }

  function excluded() {
    try {
      if (session.value.isAdmin) {
        localStorage.setItem(OWNER_KEY, '1');
      }

      return navigator.webdriver || localStorage.getItem(OWNER_KEY) === '1';
    } catch {
      return navigator.webdriver || session.value.isAdmin;
    }
  }

  function send(kind: 'page' | 'cv' | 'message', viewId: string, path: string, seconds: number) {
    if (excluded()) {
      return;
    }

    const body = {
      viewId,
      visitId,
      kind,
      path,
      seconds,
      referrer,
      device: window.matchMedia('(max-width: 767.98px)').matches ? 'mobile' : 'desktop',
      language: lang.value,
    };
    navigator.sendBeacon('/api/visits', new Blob([JSON.stringify(body)], { type: 'application/json' }));
  }

  function flush() {
    if (current) {
      send('page', current.viewId, current.path, current.clock.seconds());
    }
  }

  function open(path: string) {
    if (path === current?.path) {
      return;
    }

    flush();
    if (current) {
      referrer = null;
    }

    current = publicPaths.includes(path) ? { viewId: randomId(), path, clock: stopwatch(() => performance.now()) } : null;
    if (current && document.visibilityState === 'visible') {
      current.clock.start();
    }
    flush();
  }

  nuxtApp.hook('app:mounted', () => {
    open(router.currentRoute.value.path);
    router.afterEach((to) => open(to.path));
  });

  document.addEventListener('visibilitychange', () => {
    if (document.visibilityState === 'visible') {
      current?.clock.start();
    } else {
      current?.clock.stop();
      flush();
    }
  });
  window.addEventListener('pagehide', flush);
  watch(() => session.value.isAdmin, excluded);

  return {
    provide: {
      track(kind: 'cv' | 'message') {
        if (current) {
          send(kind, randomId(), current.path, 0);
        }
      },
    },
  };
});
