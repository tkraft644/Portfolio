<script setup lang="ts">
import { medal, playedOn, type Entry } from '~/game/leaderboard';

defineProps<{ entries: Entry[] | null; failed: boolean; player: string }>();

const { t, lang } = useLang();
</script>

<template>
  <section class="game-board mt-4">
    <div class="d-flex justify-content-between align-items-end flex-wrap gap-2 mb-2">
      <h2 class="h5 mb-0">{{ t('Fun.LeaderboardTitle') }}</h2>
      <span class="small game-muted">{{ t('Fun.LeaderboardSubtitle') }}</span>
    </div>

    <p v-if="failed" class="game-board-note">{{ t('Fun.LeaderboardError') }}</p>
    <p v-else-if="!entries" class="game-board-note">{{ t('Fun.LeaderboardLoading') }}</p>
    <p v-else-if="!entries.length" class="game-board-note">{{ t('Fun.LeaderboardEmpty') }}</p>
    <ol v-else class="game-ranking">
      <li v-for="entry in entries" :key="entry.rank" :class="{ own: player && entry.playerName === player }">
        <span class="game-rank">{{ medal(entry.rank) }}</span>
        <span class="game-player">
          {{ entry.playerName }}
          <small class="game-muted">{{ playedOn(entry.createdAtUtc, lang) }}</small>
        </span>
        <span class="game-points">{{ entry.score }}</span>
      </li>
    </ol>
  </section>
</template>
