<script setup lang="ts">
import { reactive } from 'vue';
import { act } from '~/hours/store';
import type { DayActionType, DayKind, MonthView } from '~/hours/types';
import KindButtons from './KindButtons.vue';

const props = defineProps<{ view: MonthView; dates: string[] }>();
const emit = defineEmits<{ applied: [] }>();

const custom = reactive({ client: '', project: '' });

async function apply(type: DayActionType, extra: { kind?: DayKind; client?: string; project?: string }) {
  if (!props.dates.length) {
    return;
  }

  if (await act({ type, dates: props.dates, ...extra })) {
    emit('applied');
  }
}

function wholeDay(client: string, project: string) {
  if (!client.trim() || !project.trim()) {
    return;
  }

  const overwritten = props.view.days.filter((day) => props.dates.includes(day.date) && day.projects.length).length;
  if (!overwritten || confirm(`Dni z wpisanymi projektami: ${overwritten}. Zastąpić?`)) {
    apply('WholeDay', { client, project });
  }
}
</script>

<template>
  <div class="vs-panel compact day-panel">
    <div class="h5 mb-0">Wybrane dni: {{ dates.length }}</div>
    <div class="muted small">Klikaj dni w kalendarzu, a potem wybierz projekt na cały dzień albo typ dnia.</div>

    <template v-if="view.recent.length">
      <div class="muted small">Wpisz cały dzień</div>
      <div class="chips">
        <button
          v-for="item in view.recent.slice(0, 8)"
          :key="`${item.client}/${item.project}`"
          type="button"
          class="btn btn-sm btn-outline-dark"
          :disabled="!dates.length"
          @click="wholeDay(item.client, item.project)"
        >
          {{ item.client }} / {{ item.project }}
        </button>
      </div>
    </template>

    <form class="line" @submit.prevent="wholeDay(custom.client, custom.project)">
      <div class="muted small">Nowy klient / projekt</div>
      <div class="row-gap">
        <input v-model="custom.client" class="form-control form-control-sm" placeholder="Klient" aria-label="Klient" maxlength="200" />
        <input v-model="custom.project" class="form-control form-control-sm" placeholder="Projekt" aria-label="Projekt" maxlength="200" />
      </div>
      <button type="submit" class="btn btn-sm btn-secondary" :disabled="!dates.length || !custom.client.trim() || !custom.project.trim()">
        Wpisz
      </button>
    </form>

    <div class="muted small">Typ dnia</div>
    <KindButtons @pick="(kind) => apply('Kind', { kind })" />
  </div>
</template>
