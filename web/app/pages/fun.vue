<script setup lang="ts">
const { t, lang } = useLang();

let stop: (() => void) | undefined;
let latest = 0;

function halt() {
  latest++;
  stop?.();
  stop = undefined;
}

async function start() {
  halt();
  const request = latest;
  const [{ startDino }, { default: Modal }] = await Promise.all([
    import('~/game/dino'),
    import('bootstrap/js/dist/modal'),
  ]);
  if (request === latest) {
    stop = startDino(Modal);
  }
}

onMounted(start);
watch(lang, start, { flush: 'post' });
onBeforeUnmount(halt);

useHead({ title: () => t('Fun.Title') });
useSeoMeta({ description: () => t('Fun.Description'), ogDescription: () => t('Fun.Description') });
</script>

<template>
  <div class="page-bg">
    <div :key="lang">
      <div class="container py-5 container-max-900">
        <div class="vs-panel">
          <h1 class="mb-2">{{ t('Fun.Heading') }}</h1>
          <p class="text-muted mb-4">{{ t('Fun.Subtitle') }}</p>

          <div data-dino-api-config data-leaderboard-url="/api/fun/leaderboard" data-submit-url="/api/fun/leaderboard"></div>

          <div class="d-flex flex-wrap gap-2 align-items-center mb-3">
            <span class="badge bg-secondary">{{ t('Fun.Score') }}: <span data-dino-score>0</span></span>
            <span class="badge bg-secondary">{{ t('Fun.Best') }}: <span data-dino-best>0</span></span>
            <button type="button" class="btn btn-secondary btn-sm" data-dino-restart>{{ t('Fun.Restart') }}</button>
          </div>

          <div class="dino-canvas-container">
            <canvas id="dino-canvas" class="dino-canvas" width="900" height="240" role="img" :aria-label="t('Fun.CanvasLabel')"></canvas>
            <div class="dino-overlay" data-dino-overlay>
              <div class="h5 mb-1">{{ t('Fun.OverlayTitle') }}</div>
              <div class="dino-overlay-subtitle" :data-dino-start="t('Fun.OverlayStart')" :data-dino-gameover="t('Fun.OverlayGameOver')" :data-dino-paused="t('Fun.OverlayPaused')"></div>
              <div class="small text-muted mt-2">{{ t('Fun.Controls') }}</div>
            </div>
          </div>

          <div class="dino-leaderboard mt-4">
            <div class="d-flex justify-content-between align-items-end flex-wrap gap-2 mb-2">
              <h2 class="h5 mb-0">{{ t('Fun.LeaderboardTitle') }}</h2>
              <span class="small text-muted">{{ t('Fun.LeaderboardSubtitle') }}</span>
            </div>
            <div class="table-responsive">
              <table class="table table-sm align-middle dino-leaderboard-table mb-0">
                <thead>
                  <tr>
                    <th scope="col" class="text-muted">{{ t('Fun.LeaderboardPlace') }}</th>
                    <th scope="col" class="text-muted">{{ t('Fun.LeaderboardPlayer') }}</th>
                    <th scope="col" class="text-muted text-end">{{ t('Fun.LeaderboardScore') }}</th>
                    <th scope="col" class="text-muted">{{ t('Fun.LeaderboardWhen') }}</th>
                  </tr>
                </thead>
                <tbody data-dino-leaderboard-body :data-loading="t('Fun.LeaderboardLoading')" :data-empty="t('Fun.LeaderboardEmpty')" :data-error="t('Fun.LeaderboardError')"></tbody>
              </table>
            </div>
            <div class="small mt-2 text-muted" data-dino-leaderboard-status></div>
          </div>
        </div>
      </div>

      <div
        id="dino-record-modal"
        class="modal fade"
        tabindex="-1"
        aria-hidden="true"
        data-dino-record-modal
        :data-prompt="t('Fun.RecordModalPrompt')"
        :data-score-prefix="t('Fun.RecordModalScorePrefix')"
        :data-validation="t('Fun.RecordModalValidation')"
        :data-save-error="t('Fun.RecordModalSaveError')"
        :data-save-success="t('Fun.RecordModalSaved')"
        :data-save-label="t('Fun.RecordModalSave')"
        :data-saving-label="t('Fun.RecordModalSaving')"
      >
        <div class="modal-dialog modal-dialog-centered">
          <div class="modal-content dino-record-modal-content">
            <div class="modal-header">
              <h3 class="modal-title fs-5">{{ t('Fun.RecordModalTitle') }}</h3>
              <button type="button" class="btn-close" data-bs-dismiss="modal" :aria-label="t('Fun.RecordModalCancel')"></button>
            </div>
            <div class="modal-body">
              <p class="mb-3" data-dino-record-modal-text></p>
              <form data-dino-record-form novalidate>
                <label class="form-label" for="dino-player-name">{{ t('Fun.RecordModalNameLabel') }}</label>
                <input id="dino-player-name" type="text" class="form-control" maxlength="80" autocomplete="nickname" :placeholder="t('Fun.RecordModalNamePlaceholder')" data-dino-record-name />
                <div class="invalid-feedback" data-dino-record-validation></div>
              </form>
            </div>
            <div class="modal-footer">
              <button type="button" class="btn btn-secondary" data-bs-dismiss="modal">{{ t('Fun.RecordModalCancel') }}</button>
              <button type="button" class="btn btn-primary" data-dino-record-save>{{ t('Fun.RecordModalSave') }}</button>
            </div>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
