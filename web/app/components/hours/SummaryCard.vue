<script setup lang="ts">
import { computed, ref } from 'vue';
import { duration, formatMoney, signedDuration } from '~/hours/format';
import type { MonthView } from '~/hours/types';

const props = defineProps<{ view: MonthView }>();
defineEmits<{ settings: [] }>();

const open = ref(localStorage.getItem('hours_summary') === 'open');
const share = computed(() => {
  const { worked, target } = props.view.stats;
  return target ? Math.min(100, Math.round((worked / target) * 100)) : 0;
});
const tone = computed(() => (props.view.stats.bank > 0 ? 'good' : props.view.stats.bank < 0 ? 'bad' : ''));

const details = computed(() => {
  const { stats, yearToDate } = props.view;
  return [
    ['Dni robocze', `${stats.workdays}`],
    ['Wpisane dni', `${stats.enteredDays}`],
    ['Odstępstwa od 8h', signedDuration(stats.deviation)],
    ['Odbiór w miesiącu', duration(stats.timeOff)],
    ['Odbiór od początku roku', duration(yearToDate.timeOff)],
    ['Plan miesiąca', formatMoney(stats.plan)],
    ['Netto rok', formatMoney(yearToDate.net)],
    ['Plan roku', formatMoney(yearToDate.plan)],
  ];
});

function toggle() {
  open.value = !open.value;
  localStorage.setItem('hours_summary', open.value ? 'open' : 'closed');
}
</script>

<template>
  <div class="vs-panel compact summary">
    <div class="between">
      <div>
        <span class="summary-value">{{ duration(view.stats.worked) }}</span>
        <span class="muted"> z {{ duration(view.stats.target) }}</span>
      </div>
      <button type="button" class="btn btn-sm btn-outline-dark" :aria-expanded="open" @click="toggle">
        {{ open ? 'Mniej' : 'Więcej' }}
      </button>
    </div>
    <div class="summary-track" role="progressbar" aria-label="Wyrobione godziny" :aria-valuenow="share" aria-valuemin="0" aria-valuemax="100">
      <div :style="{ width: `${share}%` }"></div>
    </div>
    <div class="between">
      <span class="muted">Bank <strong :class="tone">{{ signedDuration(view.stats.bank) }}</strong></span>
      <span class="muted">Netto <strong class="summary-strong">{{ formatMoney(view.stats.net) }}</strong></span>
    </div>
    <div v-if="view.stats.missingProjects" class="warn fw-bold small">
      Dni bez klienta lub projektu: {{ view.stats.missingProjects }}
    </div>
    <dl v-if="open" class="summary-more">
      <template v-for="[label, value] in details" :key="label">
        <dt>{{ label }}</dt>
        <dd>{{ value }}</dd>
      </template>
      <dt>Stawka</dt>
      <dd>
        <button type="button" class="btn btn-link summary-rate" @click="$emit('settings')">{{ formatMoney(view.stats.rate) }} · zmień</button>
      </dd>
    </dl>
  </div>
</template>
