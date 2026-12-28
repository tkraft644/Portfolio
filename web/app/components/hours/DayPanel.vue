<script setup lang="ts">
import { computed, onBeforeUnmount, reactive, ref, watch } from 'vue';
import { duration, formatDate, fullDay, parseDuration } from '~/hours/format';
import { usePhone } from '~/hours/phone';
import { act, saveDay, state } from '~/hours/store';
import type { DayActionType, DayKind, DayView, MonthView, ProjectName } from '~/hours/types';
import KindButtons from './KindButtons.vue';

const props = defineProps<{ day: DayView; recent: ProjectName[] }>();

interface Line {
  client: string;
  project: string;
  time: string;
}

const text = (minutes: number | null) => (minutes === null ? '' : duration(minutes));

const fromDay = (day: DayView) => ({
  time: text(day.minutes),
  note: day.note,
  tickets: day.tickets,
  lines: day.projects.map<Line>((entry) => ({ client: entry.client, project: entry.project, time: text(entry.minutes) })),
});

const draft = reactive(fromDay(props.day));
const step = ref(Number(localStorage.getItem('hours_step')) || 15);

const invalid = (value: string) => value.trim() !== '' && parseDuration(value) === null;
const blank = (line: Line) => !line.client.trim() && !line.project.trim() && !parseDuration(line.time);
const total = computed(() => draft.lines.reduce((sum, line) => sum + (parseDuration(line.time) ?? 0), 0));
const missing = computed(() => props.day.missingProject);
const clients = computed(() => [...new Set(props.recent.map((item) => item.client))]);
const projectsOf = (client: string) =>
  props.recent.filter((item) => item.client.toLowerCase() === client.trim().toLowerCase()).map((item) => item.project);

const phone = usePhone();
const empty = computed(() => props.day.kind === 'Work' && props.day.minutes === null && !props.day.projects.length);
const quick = computed(() => props.recent.slice(0, 2));
const others = computed(() => props.recent.slice(empty.value ? 2 : 0, 8));
const expanded = ref(Boolean(props.day.note || props.day.tickets));
const showDetails = computed(() => !phone.value || expanded.value);
const showExtras = computed(() => showDetails.value || (props.day.kind === 'Work' && !empty.value));

const addRecent = (item: ProjectName) => run('AddProjectTime', { client: item.client, project: item.project });
const shortDate = (date: string) => formatDate(date, { day: 'numeric', month: 'short' });

async function save() {
  if (invalid(draft.time) || draft.lines.some((line) => invalid(line.time))) {
    return;
  }

  const sent = draft.lines.map((line) => ({ client: line.client, project: line.project, minutes: parseDuration(line.time) }));
  const view = await saveDay(props.day.date, {
    minutes: parseDuration(draft.time),
    note: draft.note,
    tickets: draft.tickets,
    projects: sent,
  });
  merge(view, sent);
}

function merge(view: MonthView | undefined, sent: { client: string; project: string }[]) {
  const stored = view?.days.find((day) => day.date === props.day.date);
  stored?.projects.forEach((entry, index) => {
    const line = draft.lines[index];
    if (line && line.client === sent[index]?.client && line.project === sent[index]?.project) {
      line.client = entry.client;
      line.project = entry.project;
    }
  });
}

async function run(type: DayActionType, extra: { kind?: DayKind; client?: string; project?: string; index?: number } = {}) {
  const view = await act({ type, dates: [props.day.date], ...extra });
  const stored = view?.days.find((day) => day.date === props.day.date);
  if (stored) {
    Object.assign(draft, fromDay(stored));
  }
}

function tidyTime(target: { time: string }) {
  const minutes = parseDuration(target.time);
  if (minutes !== null) {
    target.time = duration(minutes);
  }

  save();
}

function nudge(target: { time: string }, delta: number, fallback: number) {
  const current = parseDuration(target.time) ?? fallback;
  target.time = duration(Math.min(Math.max(current + delta, 0), 24 * 60));
  save();
}

function setStep(value: number) {
  step.value = value;
  localStorage.setItem('hours_step', String(value));
}

async function copyPrevious() {
  const filled = props.day.minutes !== null || draft.lines.length > 0 || draft.note.trim() || draft.tickets.trim();
  if (!filled || confirm('Ten dzień ma już dane. Zastąpić wpis?')) {
    await run('CopyPrevious');
  }
}

watch(
  () => state.conflicts,
  () => Object.assign(draft, fromDay(props.day)),
  { flush: 'post' },
);

onBeforeUnmount(() => {
  if (draft.lines.some(blank)) {
    act({ type: 'Tidy', dates: [props.day.date] });
  }
});
</script>

<template>
  <div class="vs-panel compact day-panel" :class="{ filled: day.kind === 'Work' && !empty }">
    <div class="h5 mb-0 day-title">{{ formatDate(day.date, { weekday: 'long', day: 'numeric', month: 'long' }) }}</div>
    <div v-if="day.holiday" class="muted small">Święto</div>

    <KindButtons :current="day.kind" @pick="(kind) => run('Kind', { kind })" />

    <template v-if="empty">
      <button
        v-for="(item, index) in quick"
        :key="`${item.client}/${item.project}`"
        type="button"
        class="btn quick"
        :class="index ? 'btn-outline-dark' : 'btn-secondary'"
        @click="addRecent(item)"
      >
        8:00 · {{ item.client }} / {{ item.project }}
      </button>
      <button v-if="day.previousWorked" type="button" class="btn btn-outline-dark quick" @click="copyPrevious">
        Tak jak {{ shortDate(day.previousWorked) }}
      </button>
    </template>

    <template v-if="day.kind !== 'Free'">
      <div v-if="day.kind === 'TimeOff' || !draft.lines.length" class="row-gap stepper">
        <button type="button" class="btn btn-sm btn-outline-dark" aria-label="Mniej" @click="nudge(draft, -step, fullDay)">−</button>
        <input v-model="draft.time" class="form-control form-control-sm time" :class="{ 'is-invalid': invalid(draft.time) }" placeholder="0:00" aria-label="Godziny" @change="tidyTime(draft)" />
        <button type="button" class="btn btn-sm btn-outline-dark" aria-label="Więcej" @click="nudge(draft, step, fullDay)">+</button>
        <button type="button" class="btn btn-sm btn-outline-dark" @click="draft.time = '8:00'; save()">8h</button>
        <button type="button" class="btn btn-sm btn-outline-dark ms-auto" :aria-label="`Krok ${step} min, zmień`" @click="setStep(step === 15 ? 1 : 15)">±{{ step }}</button>
      </div>
      <div v-else class="between">
        <div class="h5 mb-0">Razem {{ duration(total) }}</div>
        <button type="button" class="btn btn-sm btn-outline-dark" :aria-label="`Krok ${step} min, zmień`" @click="setStep(step === 15 ? 1 : 15)">±{{ step }}</button>
      </div>
    </template>

    <template v-if="day.kind === 'Work'">
      <div v-for="(line, index) in draft.lines" :key="index" class="line">
        <div class="row-gap">
          <input v-model="line.client" class="form-control form-control-sm" list="hours-clients" placeholder="Klient" aria-label="Klient" @change="save" />
          <input v-model="line.project" class="form-control form-control-sm" :list="`hours-projects-${index}`" placeholder="Projekt" aria-label="Projekt" @change="save" />
          <datalist :id="`hours-projects-${index}`">
            <option v-for="name in projectsOf(line.client)" :key="name" :value="name" />
          </datalist>
        </div>
        <div class="row-gap">
          <button type="button" class="btn btn-sm btn-outline-dark" aria-label="Mniej" @click="nudge(line, -step, 0)">−</button>
          <input v-model="line.time" class="form-control form-control-sm time" :class="{ 'is-invalid': invalid(line.time) }" placeholder="0:00" aria-label="Godziny projektu" @change="tidyTime(line)" />
          <button type="button" class="btn btn-sm btn-outline-dark" aria-label="Więcej" @click="nudge(line, step, 0)">+</button>
          <button type="button" class="btn btn-sm btn-outline-dark ms-auto" aria-label="Usuń projekt" @click="run('RemoveProject', { index })">✕</button>
        </div>
      </div>
      <datalist id="hours-clients">
        <option v-for="name in clients" :key="name" :value="name" />
      </datalist>
    </template>

    <button v-if="phone" type="button" class="btn btn-sm btn-link details-toggle" :aria-expanded="expanded" @click="expanded = !expanded">
      {{ empty ? 'Inny projekt, tickety, notatka' : 'Tickety i notatka' }} {{ expanded ? '▴' : '▾' }}
    </button>

    <template v-if="showExtras">
      <button v-if="day.kind === 'Work'" type="button" class="btn btn-sm btn-outline-dark" @click="run('AddBlankProject')">+ Projekt</button>
      <template v-if="day.kind !== 'TimeOff' && others.length">
        <div class="muted small">Ostatnie projekty</div>
        <div class="chips">
          <button v-for="item in others" :key="`${item.client}/${item.project}`" type="button" class="btn btn-sm btn-outline-dark" @click="addRecent(item)">
            {{ item.client }} / {{ item.project }}
          </button>
        </div>
      </template>
    </template>

    <div v-if="showDetails" class="details">
      <button v-if="!empty && day.previousWorked" type="button" class="btn btn-sm btn-outline-dark" @click="copyPrevious">
        Tak jak {{ shortDate(day.previousWorked) }}
      </button>

      <label class="muted small" for="hours-tickets">Tickety</label>
      <input id="hours-tickets" v-model="draft.tickets" class="form-control form-control-sm" placeholder="np. ABC-123, ABC-124" maxlength="500" @change="save" />

      <label class="muted small" for="hours-note">Notatka</label>
      <textarea id="hours-note" v-model="draft.note" class="form-control form-control-sm" rows="3" maxlength="4000" @change="save"></textarea>
    </div>

    <div v-if="missing" class="warn fw-bold small missing">Uzupełnij klienta i projekt</div>
  </div>
</template>
