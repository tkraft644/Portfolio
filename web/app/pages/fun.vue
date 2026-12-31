<script setup lang="ts">
import { qualifies, TOP, type Entry } from '~/game/leaderboard';

const NAME_KEY = 'portfolio_dino_player_name';

const { t } = useLang();
const canvas = ref<HTMLCanvasElement>();
const entries = ref<Entry[] | null>(null);
const failed = ref(false);
const player = ref('');
const record = ref<number | null>(null);
const saved = ref(false);

async function load() {
  try {
    entries.value = await apiGet<Entry[]>(`/api/fun/leaderboard?limit=${TOP}`);
    failed.value = false;
  } catch {
    failed.value = true;
  }
}

async function offer(score: number) {
  saved.value = false;
  await load();
  if (!failed.value && entries.value && qualifies(score, entries.value)) {
    record.value = score;
  }
}

const { phase, score, best, act, pause, restart } = useOffroad(canvas, offer);

async function onSaved(name: string) {
  player.value = name;
  try {
    localStorage.setItem(NAME_KEY, name);
  } catch {}
  record.value = null;
  saved.value = true;
  await load();
}

function release(event: Event) {
  (event.currentTarget as HTMLElement).blur();
}

function onKey(event: KeyboardEvent) {
  const target = event.target as HTMLElement;
  if (record.value !== null || event.repeat || event.metaKey || event.ctrlKey || event.altKey || target.closest('a, button, input, textarea, select')) {
    return;
  }

  if (event.key === ' ' || event.key === 'ArrowUp') {
    event.preventDefault();
    act();
  } else if (event.key.toLowerCase() === 'p') {
    pause();
  } else if (event.key.toLowerCase() === 'r') {
    restart();
  }
}

onMounted(() => {
  try {
    player.value = localStorage.getItem(NAME_KEY)?.trim() ?? '';
  } catch {}
  window.addEventListener('keydown', onKey);
  void load();
});

onBeforeUnmount(() => window.removeEventListener('keydown', onKey));

useHead({ title: () => t('Fun.Title') });
useSeoMeta({ description: () => t('Fun.Description'), ogDescription: () => t('Fun.Description') });
</script>

<template>
  <div class="page-bg">
    <div class="container py-4 py-md-5 container-max-900">
      <div class="vs-panel game-panel">
        <h1 class="mb-2">{{ t('Fun.Heading') }}</h1>
        <p class="game-muted mb-3">{{ t('Fun.Subtitle') }}</p>

        <div class="game-hud">
          <span>{{ t('Fun.Score') }} <strong>{{ score }}</strong></span>
          <span>{{ t('Fun.Best') }} <strong>{{ best }}</strong></span>
          <button type="button" class="btn btn-outline-dark btn-sm ms-auto" @click="restart(); release($event)">{{ t('Fun.Restart') }}</button>
        </div>

        <div class="game-stage" @pointerdown.left.prevent="act">
          <canvas ref="canvas" class="game-canvas" role="img" :aria-label="t('Fun.CanvasLabel')"></canvas>

          <div v-if="phase !== 'running'" class="game-overlay">
            <strong v-if="phase === 'over'" class="game-overlay-title">{{ t('Fun.OverlayGameOver') }}</strong>
            <span v-if="phase === 'over'">{{ t('Fun.Score') }}: {{ score }}</span>
            <strong v-if="phase === 'paused'" class="game-overlay-title">{{ t('Fun.OverlayPaused') }}</strong>
            <button type="button" class="btn btn-primary btn-lg" @click="$event.detail === 0 && act()">
              {{ t(phase === 'over' ? 'Fun.PlayAgain' : phase === 'paused' ? 'Fun.Resume' : 'Fun.Play') }}
            </button>
            <span v-if="phase === 'ready'" class="game-hint game-hint-keys">{{ t('Fun.Controls') }}</span>
            <span v-if="phase === 'ready'" class="game-hint game-hint-touch">{{ t('Fun.ControlsTouch') }}</span>
          </div>
        </div>

        <p v-if="saved" class="text-success small mt-2 mb-0" role="status">{{ t('Fun.RecordModalSaved') }}</p>

        <GameLeaderboard :entries="entries" :failed="failed" :player="player" />
      </div>
    </div>

    <GameRecordDialog v-if="record !== null" :score="record" :name="player" @saved="onSaved" @close="record = null" />
  </div>
</template>
