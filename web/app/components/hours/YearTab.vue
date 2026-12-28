<script setup lang="ts">
import { onMounted, ref } from 'vue';
import { request } from '~/hours/api';
import { duration, formatMoney, monthName, signedDuration } from '~/hours/format';
import { enqueue, state } from '~/hours/store';
import type { YearView } from '~/hours/types';

defineEmits<{ open: [date: string] }>();

const year = ref(state.view?.year ?? new Date().getFullYear());
const data = ref<YearView | null>(null);

const load = () =>
  enqueue(async () => {
    data.value = await request<YearView>('GET', `/year/${year.value}`);
  });

function move(delta: number) {
  year.value = Math.min(Math.max(year.value + delta, 2000), 2100);
  load();
}

const firstDay = (month: number) => `${year.value}-${String(month).padStart(2, '0')}-01`;

onMounted(load);
</script>

<template>
  <div class="stack">
    <div class="row-gap">
      <button type="button" class="btn btn-sm btn-outline-dark" aria-label="Poprzedni rok" @click="move(-1)">‹</button>
      <strong class="h5 mb-0">{{ year }}</strong>
      <button type="button" class="btn btn-sm btn-outline-dark" aria-label="Następny rok" @click="move(1)">›</button>
    </div>

    <template v-if="data">
      <strong>Wyrobione {{ duration(data.worked) }} · netto {{ formatMoney(data.net) }}</strong>
      <div class="tiles">
        <button v-for="item in data.months" :key="item.month" type="button" class="tile-button" @click="$emit('open', firstDay(item.month))">
          <div class="tile">
            <div class="muted small">{{ monthName(item.month) }}</div>
            <div class="tile-value">{{ formatMoney(item.net) }}</div>
            <div class="muted small">{{ duration(item.worked) }} · bank {{ signedDuration(item.bank) }}</div>
          </div>
        </button>
      </div>

      <div class="vs-panel compact">
        <div class="fw-bold mb-1">Klienci w roku</div>
        <div v-if="!data.clients.length" class="muted">Brak wpisów</div>
        <div v-for="client in data.clients" :key="client.client" class="project-row">
          <span>{{ client.client }}</span>
          <span>{{ duration(client.minutes) }}</span>
          <span>{{ formatMoney(client.amount) }}</span>
        </div>
      </div>
    </template>
  </div>
</template>
