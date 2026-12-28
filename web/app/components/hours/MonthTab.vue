<script setup lang="ts">
import { computed, ref } from 'vue';
import { duration, formatMoney, fromIso, fullDay, signedDuration, toIso } from '~/hours/format';
import { select, state } from '~/hours/store';
import type { DayView, MonthView } from '~/hours/types';
import DayPanel from './DayPanel.vue';
import ManyDaysPanel from './ManyDaysPanel.vue';
import StatTile from './StatTile.vue';

const props = defineProps<{ view: MonthView }>();
defineEmits<{ settings: [] }>();

const weekDays = ['pon', 'wt', 'śr', 'czw', 'pt', 'sob', 'nd'];
const today = toIso(new Date());
const many = ref(false);
const marked = ref(new Set<string>());

const offset = computed(() => (fromIso(props.view.days[0]!.date).getDay() + 6) % 7);
const selectedDay = computed(() => props.view.days.find((day) => day.date === state.selected));
const tone = (minutes: number) => (minutes > 0 ? 'good' : minutes < 0 ? 'bad' : '');
const isSelected = (day: DayView) => (many.value ? marked.value.has(day.date) : day.date === state.selected);

function toggleMany() {
  many.value = !many.value;
  marked.value = new Set();
}

function pick(day: DayView) {
  if (!many.value) {
    select(day.date);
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
      <div class="tiles">
        <StatTile label="Wyrobione" :value="duration(view.stats.worked)" :hint="`z ${duration(view.stats.target)} · ${view.stats.workdays} dni rob.`" />
        <StatTile label="Odstępstwa od 8h" :value="signedDuration(view.stats.deviation)" :hint="`wpisane dni: ${view.stats.enteredDays}`" :tone="tone(view.stats.deviation)" />
        <StatTile label="Bank godzin" :value="signedDuration(view.stats.bank)" :hint="view.stats.bank >= 0 ? 'do odebrania' : 'na minusie'" :tone="tone(view.stats.bank)" />
        <StatTile label="Odbiór" :value="duration(view.stats.timeOff)" :hint="`od początku roku: ${duration(view.yearToDate.timeOff)}`" />
        <StatTile label="Netto miesiąc" :value="formatMoney(view.stats.net)" :hint="`plan ${formatMoney(view.stats.plan)}`" />
        <StatTile label="Netto rok" :value="formatMoney(view.yearToDate.net)" :hint="`plan ${formatMoney(view.yearToDate.plan)}`" />
        <button type="button" class="tile-button" @click="$emit('settings')">
          <StatTile label="Stawka" :value="formatMoney(view.stats.rate)" hint="za godzinę · zmień" />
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
        <div v-if="view.stats.missingProjects" class="warn fw-bold small mt-1">
          Dni bez klienta lub projektu: {{ view.stats.missingProjects }}
        </div>
      </div>

      <div class="text-end">
        <button type="button" class="btn btn-sm" :class="many ? 'btn-secondary' : 'btn-outline-dark'" @click="toggleMany">
          {{ many ? 'Koniec zaznaczania' : 'Zaznacz wiele dni' }}
        </button>
      </div>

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
    </div>

    <ManyDaysPanel v-if="many" :view="view" :dates="[...marked]" @applied="marked = new Set()" />
    <DayPanel v-else-if="selectedDay" :key="selectedDay.date" :day="selectedDay" :recent="view.recent" />
  </div>
</template>
