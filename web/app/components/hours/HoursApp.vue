<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { exportUrl } from '~/hours/api';
import FinanceTab from './FinanceTab.vue';
import MonthTab from './MonthTab.vue';
import ProjectsTab from './ProjectsTab.vue';
import SettingsTab from './SettingsTab.vue';
import YearTab from './YearTab.vue';
import { monthName, toIso } from '~/hours/format';
import { loadMonth, select, shiftMonth, state } from '~/hours/store';

const tabs = ['Miesiąc', 'Projekty', 'Rok', 'Finanse', 'Ustawienia'] as const;
const tab = ref<(typeof tabs)[number]>('Miesiąc');
const usesMonth = computed(() => tab.value !== 'Rok' && tab.value !== 'Ustawienia');
const title = computed(() =>
  usesMonth.value && state.view ? `${monthName(state.view.month)} ${state.view.year}` : tab.value,
);

function openDay(date: string) {
  select(date);
  tab.value = 'Miesiąc';
}

onMounted(loadMonth);
</script>

<template>
  <div class="hours">
    <div class="hours-bar">
      <NuxtLink class="btn btn-sm btn-outline-dark" to="/admin">← Panel</NuxtLink>
      <nav class="hours-tabs">
        <button
          v-for="name in tabs"
          :key="name"
          type="button"
          class="btn btn-sm"
          :class="tab === name ? 'btn-secondary' : 'btn-outline-dark'"
          @click="tab = name"
        >
          {{ name }}
        </button>
      </nav>
    </div>

    <div class="hours-bar">
      <h1 class="h4 mb-0">{{ title }}</h1>
      <div v-if="usesMonth && state.view" class="hours-tabs">
        <button type="button" class="btn btn-sm btn-outline-dark" aria-label="Poprzedni miesiąc" @click="shiftMonth(-1)">‹</button>
        <button type="button" class="btn btn-sm btn-outline-dark" @click="select(toIso(new Date()))">Dziś</button>
        <button type="button" class="btn btn-sm btn-outline-dark" aria-label="Następny miesiąc" @click="shiftMonth(1)">›</button>
        <a class="btn btn-sm btn-outline-dark" :href="exportUrl(state.view.year, state.view.month, 'xlsx')">Excel</a>
        <a class="btn btn-sm btn-outline-dark" :href="exportUrl(state.view.year, state.view.month, 'pdf')">PDF</a>
      </div>
    </div>

    <div v-if="state.error" class="alert alert-danger py-2 mb-0" role="alert">{{ state.error }}</div>

    <template v-if="state.view">
      <MonthTab v-if="tab === 'Miesiąc'" :view="state.view" @settings="tab = 'Ustawienia'" />
      <ProjectsTab v-else-if="tab === 'Projekty'" :view="state.view" @open="openDay" />
      <YearTab v-else-if="tab === 'Rok'" @open="openDay" />
      <FinanceTab v-else-if="tab === 'Finanse'" :view="state.view" />
      <SettingsTab v-else />
    </template>
    <div v-else-if="!state.error" class="vs-panel">Ładowanie…</div>
  </div>
</template>
