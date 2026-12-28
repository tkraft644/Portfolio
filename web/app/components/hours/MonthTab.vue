<script setup lang="ts">
import { computed, ref } from 'vue';
import { duration, fromIso, fullDay, toIso } from '~/hours/format';
import { usePhone } from '~/hours/phone';
import { select, state } from '~/hours/store';
import type { DayView, MonthView } from '~/hours/types';
import DayPanel from './DayPanel.vue';
import DaySheet from './DaySheet.vue';
import ManyDaysPanel from './ManyDaysPanel.vue';
import SummaryCard from './SummaryCard.vue';

const props = defineProps<{ view: MonthView }>();
defineEmits<{ settings: [] }>();

const weekDays = ['pon', 'wt', 'śr', 'czw', 'pt', 'sob', 'nd'];
const today = toIso(new Date());
const many = ref(false);
const marked = ref(new Set<string>());
const phone = usePhone();

const offset = computed(() => (fromIso(props.view.days[0]!.date).getDay() + 6) % 7);
const selectedDay = computed(() => props.view.days.find((day) => day.date === state.selected));
const sheetShown = computed(() => (!phone.value || state.sheet) && (many.value || Boolean(selectedDay.value)));
const isSelected = (day: DayView) => (many.value ? marked.value.has(day.date) : day.date === state.selected);

function toggleMany() {
  many.value = !many.value;
  marked.value = new Set();
  state.sheet = false;
}

function applied() {
  marked.value = new Set();
  state.sheet = false;
}

function pick(day: DayView) {
  if (!many.value) {
    select(day.date);
    state.sheet = true;
    return;
  }

  const next = new Set(marked.value);
  if (!next.delete(day.date)) {
    next.add(day.date);
  }

  marked.value = next;
}
</script>

<template>
  <div class="month">
    <div class="stack">
      <SummaryCard :view="view" @settings="$emit('settings')" />

      <div class="calendar">
        <div v-for="name in weekDays" :key="name" class="muted small text-center">{{ name }}</div>
        <div v-for="index in offset" :key="`empty-${index}`"></div>
        <button
          v-for="day in view.days"
          :key="day.date"
          type="button"
          class="cell"
          :class="[day.kind.toLowerCase(), { selected: isSelected(day) }]"
          :data-date="day.date"
          :aria-pressed="isSelected(day)"
          @click="pick(day)"
        >
          <span class="cell-head">
            <strong :class="{ accent: day.date === today }">{{ fromIso(day.date).getDate() }}</strong>
            <span class="muted cell-note">{{ day.date === today ? 'dziś' : day.holiday ? 'święto' : '' }}</span>
          </span>
          <span v-if="day.kind === 'TimeOff'" class="info fw-bold small">odbiór {{ duration(day.timeOffMinutes) }}</span>
          <template v-else-if="day.kind === 'Work' && day.totalMinutes !== null">
            <span class="cell-hours" :class="day.totalMinutes >= fullDay ? 'good' : 'bad'">{{ duration(day.totalMinutes) }}</span>
            <span v-for="(entry, index) in day.projects.slice(0, 2)" :key="index" class="muted cell-project">
              {{ entry.client ? `${entry.client} · ${entry.project}` : entry.project }}
            </span>
            <span v-if="day.projects.length > 2" class="muted cell-note">+{{ day.projects.length - 2 }}</span>
            <span v-if="day.missingProject" class="warn cell-note">● brak projektu</span>
          </template>
        </button>
      </div>

      <div class="text-end">
        <button type="button" class="btn btn-sm" :class="many ? 'btn-secondary' : 'btn-outline-dark'" @click="toggleMany">
          {{ many ? 'Koniec zaznaczania' : 'Zaznacz wiele dni' }}
        </button>
      </div>

      <div class="vs-panel compact">
        <div class="fw-bold mb-1">Projekty w miesiącu</div>
        <div v-if="!view.clients.length" class="muted">Brak wpisów</div>
        <template v-for="client in view.clients" :key="client.client">
          <div class="between fw-bold">
            <span>{{ client.projects.length === 1 ? `${client.client} · ${client.projects[0]?.project}` : client.client }}</span>
            <span>{{ duration(client.minutes) }}</span>
          </div>
          <template v-if="client.projects.length > 1">
            <div v-for="project in client.projects" :key="project.project" class="between small ps-3">
              <span>{{ project.project }}</span>
              <span>{{ duration(project.minutes) }}</span>
            </div>
          </template>
        </template>
      </div>
    </div>

    <DaySheet v-if="sheetShown" :phone="phone" :label="many ? 'Wybrane dni' : 'Wpis dnia'" @close="state.sheet = false">
      <ManyDaysPanel v-if="many" :view="view" :dates="[...marked]" @applied="applied" />
      <DayPanel v-else-if="selectedDay" :key="selectedDay.date" :day="selectedDay" :recent="view.recent" />
    </DaySheet>

    <div v-if="phone && many && !state.sheet" class="many-bar">
      <strong>Wybrane dni: {{ marked.size }}</strong>
      <button type="button" class="btn btn-secondary ms-auto" :disabled="!marked.size" @click="state.sheet = true">Wpisz</button>
      <button type="button" class="btn btn-outline-dark" @click="toggleMany">Koniec</button>
    </div>
  </div>
</template>
