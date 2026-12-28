<script setup lang="ts">
import { computed, onBeforeUnmount, onMounted, ref } from 'vue';
import { exportUrl } from '~/hours/api';
import FinanceTab from './FinanceTab.vue';
import MonthTab from './MonthTab.vue';
import ProjectsTab from './ProjectsTab.vue';
import SettingsTab from './SettingsTab.vue';
import YearTab from './YearTab.vue';
import { monthName, toIso } from '~/hours/format';
import { usePhone } from '~/hours/phone';
import { loadMonth, select, shiftMonth, state } from '~/hours/store';

const tabs = ['Miesiąc', 'Projekty', 'Rok', 'Finanse', 'Ustawienia'] as const;
type Tab = (typeof tabs)[number];
const bottomTabs = [
  { name: 'Miesiąc', icon: 'calendar' },
  { name: 'Projekty', icon: 'folder' },
  { name: 'Rok', icon: 'chart' },
  { name: 'Finanse', icon: 'coin' },
] as const;

const phone = usePhone();
const tab = ref<Tab>('Miesiąc');
const menu = ref(false);
const more = ref<HTMLElement>();
const usesMonth = computed(() => tab.value !== 'Rok' && tab.value !== 'Ustawienia');
const title = computed(() =>
  usesMonth.value && state.view ? `${monthName(state.view.month)} ${state.view.year}` : tab.value,
);
const hasMonth = computed(() => usesMonth.value && state.view);

function openTab(name: Tab) {
  tab.value = name;
  state.sheet = false;
  menu.value = false;
}

function openDay(date: string) {
  select(date);
  tab.value = 'Miesiąc';
  state.sheet = true;
}

function shift(delta: number) {
  state.sheet = false;
  shiftMonth(delta);
}

async function goToday() {
  await select(toIso(new Date()));
  state.sheet = tab.value === 'Miesiąc';
}

function dismiss(event: Event) {
  if (event instanceof KeyboardEvent ? event.key === 'Escape' : !more.value?.contains(event.target as Node)) {
    menu.value = false;
  }
}

onMounted(() => {
  state.sheet = false;
  loadMonth();
  window.addEventListener('pointerdown', dismiss);
  window.addEventListener('keydown', dismiss);
});

onBeforeUnmount(() => {
  window.removeEventListener('pointerdown', dismiss);
  window.removeEventListener('keydown', dismiss);
});
</script>

<template>
  <div class="hours">
    <div v-if="phone" class="phone-bar">
      <button v-if="hasMonth" type="button" class="btn btn-outline-dark" aria-label="Poprzedni miesiąc" @click="shift(-1)">
        <AdminIcon name="left" />
      </button>
      <h2 class="phone-title">{{ title }}</h2>
      <template v-if="hasMonth">
        <button type="button" class="btn btn-outline-dark" aria-label="Następny miesiąc" @click="shift(1)">
          <AdminIcon name="right" />
        </button>
        <button type="button" class="btn btn-outline-dark" @click="goToday">Dziś</button>
      </template>
      <div ref="more" class="more">
        <button type="button" class="btn btn-outline-dark" aria-label="Więcej opcji" :aria-expanded="menu" @click="menu = !menu">
          <AdminIcon name="more" />
        </button>
        <div v-if="menu" class="more-menu">
          <template v-if="hasMonth">
            <a :href="exportUrl(state.view!.year, state.view!.month, 'xlsx')" @click="menu = false">Eksport Excel</a>
            <a :href="exportUrl(state.view!.year, state.view!.month, 'pdf')" @click="menu = false">Eksport PDF</a>
          </template>
          <button type="button" @click="openTab('Ustawienia')">Ustawienia</button>
        </div>
      </div>
    </div>

    <template v-else>
      <div class="hours-bar">
        <nav class="hours-tabs">
          <button
            v-for="name in tabs"
            :key="name"
            type="button"
            class="btn btn-sm"
            :class="tab === name ? 'btn-secondary' : 'btn-outline-dark'"
            @click="openTab(name)"
          >
            {{ name }}
          </button>
        </nav>
      </div>

      <div class="hours-bar">
        <h2 class="h4 mb-0">{{ title }}</h2>
        <div v-if="usesMonth && state.view" class="hours-tabs">
          <button type="button" class="btn btn-sm btn-outline-dark" aria-label="Poprzedni miesiąc" @click="shift(-1)">‹</button>
          <button type="button" class="btn btn-sm btn-outline-dark" @click="goToday">Dziś</button>
          <button type="button" class="btn btn-sm btn-outline-dark" aria-label="Następny miesiąc" @click="shift(1)">›</button>
          <a class="btn btn-sm btn-outline-dark" :href="exportUrl(state.view.year, state.view.month, 'xlsx')">Excel</a>
          <a class="btn btn-sm btn-outline-dark" :href="exportUrl(state.view.year, state.view.month, 'pdf')">PDF</a>
        </div>
      </div>
    </template>

    <div v-if="state.error" class="alert alert-danger py-2 mb-0" role="alert">{{ state.error }}</div>

    <template v-if="state.view">
      <MonthTab v-if="tab === 'Miesiąc'" :view="state.view" @settings="openTab('Ustawienia')" />
      <ProjectsTab v-else-if="tab === 'Projekty'" :view="state.view" @open="openDay" />
      <YearTab v-else-if="tab === 'Rok'" @open="openDay" />
      <FinanceTab v-else-if="tab === 'Finanse'" :view="state.view" />
      <SettingsTab v-else />
    </template>
    <div v-else-if="!state.error" class="vs-panel">Ładowanie…</div>

    <nav v-if="phone" class="bottom-tabs" aria-label="Godziny pracy">
      <button
        v-for="item in bottomTabs"
        :key="item.name"
        type="button"
        :class="{ active: tab === item.name }"
        :aria-current="tab === item.name ? 'page' : undefined"
        @click="openTab(item.name)"
      >
        <AdminIcon :name="item.icon" />
        <span>{{ item.name }}</span>
      </button>
    </nav>
  </div>
</template>
