import type { Ref } from 'vue';
import { FULL_WIDTH, jump, newGame, step, type Game, type Phase } from '~/game/engine';
import { drawScene, type Palette, type View } from '~/game/scene';

const BEST_KEY = 'portfolio_dino_best';
const NARROW_PIXELS = 576;
const NARROW_WIDTH = 520;
const RESTART_DELAY = 500;

export function useOffroad(canvas: Ref<HTMLCanvasElement | undefined>, onRecord: (score: number) => void) {
  const phase = ref<Phase>('ready');
  const score = ref(0);
  const best = ref(0);

  let game: Game = newGame(FULL_WIDTH);
  let view: View = { width: FULL_WIDTH, height: 280 };
  let frame = 0;
  let last = 0;
  let endedAt = 0;
  let context: CanvasRenderingContext2D | null = null;
  let palette: Palette;
  let cleanup = () => {};

  function sync() {
    phase.value = game.phase;
    score.value = Math.floor(game.score);
  }

  function readPalette() {
    const styles = getComputedStyle(canvas.value!);
    const read = (name: string) => styles.getPropertyValue(name).trim();
    palette = {
      text: read('--text'),
      muted: read('--muted'),
      accent: read('--accent'),
      border: read('--panel-border'),
      surface: read('--main-bg'),
    };
  }

  function resize() {
    const element = canvas.value;
    if (!element || !element.clientWidth) {
      return;
    }

    const width = element.clientWidth < NARROW_PIXELS ? NARROW_WIDTH : FULL_WIDTH;
    const scale = element.clientWidth / width;
    view = { width, height: element.clientHeight / scale };
    game.width = width;

    const density = window.devicePixelRatio || 1;
    element.width = Math.round(element.clientWidth * density);
    element.height = Math.round(element.clientHeight * density);
    context?.setTransform(density * scale, 0, 0, density * scale, 0, 0);
  }

  function finish() {
    endedAt = performance.now();
    const final = Math.floor(game.score);
    if (final <= best.value) {
      return;
    }

    best.value = final;
    try {
      localStorage.setItem(BEST_KEY, String(final));
    } catch {}
    onRecord(final);
  }

  function loop(now: number) {
    const seconds = last ? Math.min(0.05, Math.max(0, (now - last) / 1000)) : 0;
    last = now;

    if (game.phase === 'running') {
      step(game, seconds);
      sync();
      if (phase.value === 'over') {
        finish();
      }
    }

    if (context) {
      drawScene(context, game, view, palette);
    }
    frame = requestAnimationFrame(loop);
  }

  function restart() {
    game = newGame(view.width);
    sync();
  }

  function act() {
    if (game.phase === 'running') {
      jump(game);
      return;
    }

    if (game.phase === 'over') {
      if (performance.now() - endedAt < RESTART_DELAY) {
        return;
      }

      game = newGame(view.width);
    }

    game.phase = 'running';
    sync();
  }

  function pause() {
    if (game.phase === 'running' || game.phase === 'paused') {
      game.phase = game.phase === 'running' ? 'paused' : 'running';
      sync();
    }
  }

  onMounted(() => {
    context = canvas.value!.getContext('2d');
    try {
      best.value = Math.max(0, Math.floor(Number(localStorage.getItem(BEST_KEY)) || 0));
    } catch {}

    const sizes = new ResizeObserver(resize);
    sizes.observe(canvas.value!);
    const themes = new MutationObserver(readPalette);
    themes.observe(document.documentElement, { attributes: true, attributeFilter: ['data-theme'] });
    const system = window.matchMedia('(prefers-color-scheme: dark)');
    system.addEventListener('change', readPalette);

    readPalette();
    resize();
    frame = requestAnimationFrame(loop);

    cleanup = () => {
      cancelAnimationFrame(frame);
      sizes.disconnect();
      themes.disconnect();
      system.removeEventListener('change', readPalette);
    };
  });

  onBeforeUnmount(() => cleanup());

  return { phase, score, best, act, pause, restart };
}
