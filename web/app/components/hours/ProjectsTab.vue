<script setup lang="ts">
import { computed, reactive, ref } from 'vue';
import { decimalHours, duration, formatDate, formatMoney } from '~/hours/format';
import { rename } from '~/hours/store';
import type { MonthView, ProjectTotal } from '~/hours/types';

const props = defineProps<{ view: MonthView }>();
defineEmits<{ open: [date: string] }>();

const expanded = ref(new Set<string>());
const copied = ref('');
const editing = reactive({ key: '', client: '', project: '' });

const total = computed(() => props.view.clients.reduce((sum, client) => sum + client.minutes, 0));
const amount = computed(() => props.view.clients.reduce((sum, client) => sum + client.amount, 0));
const keyOf = (project: ProjectTotal) => `${project.client}\n${project.project}`;
const position = (project: ProjectTotal) => `${project.client} – ${project.project}: ${decimalHours(project.minutes)} h`;
const placeholder = (project: ProjectTotal) => project.client === 'Bez klienta' || project.project === 'Bez projektu';

function toggle(project: ProjectTotal) {
  const next = new Set(expanded.value);
  if (!next.delete(keyOf(project))) {
    next.add(keyOf(project));
  }

  expanded.value = next;
}

async function copy(key: string, value: string) {
  await navigator.clipboard.writeText(value);
  copied.value = key;
  setTimeout(() => (copied.value = ''), 1500);
}

const copyAll = () => copy('all', props.view.clients.flatMap((client) => client.projects).map(position).join('\n'));

function startRename(project: ProjectTotal) {
  Object.assign(editing, { key: keyOf(project), client: project.client, project: project.project });
}

async function confirmRename(project: ProjectTotal) {
  if (!editing.client.trim() || !editing.project.trim()) {
    return;
  }

  if (await rename(project.client, project.project, editing.client, editing.project)) {
    editing.key = '';
  }
}
</script>

<template>
  <div class="stack">
    <div v-if="!view.clients.length" class="vs-panel muted">Brak wpisów w tym miesiącu</div>
    <template v-else>
      <div class="between">
        <strong>Razem {{ duration(total) }} · {{ decimalHours(total) }} h · {{ formatMoney(amount) }}</strong>
        <button type="button" class="btn btn-sm btn-secondary" @click="copyAll">{{ copied === 'all' ? 'Skopiowano' : 'Kopiuj wszystko' }}</button>
      </div>

      <div v-for="client in view.clients" :key="client.client" class="vs-panel compact">
        <div class="project-row fw-bold">
          <span>{{ client.client }}</span>
          <span>{{ duration(client.minutes) }}</span>
          <span>{{ decimalHours(client.minutes) }} h</span>
          <span>{{ formatMoney(client.amount) }}</span>
          <span></span>
        </div>

        <template v-for="project in client.projects" :key="project.project">
          <div class="project-row">
            <button type="button" class="btn btn-sm btn-outline-dark justify-self-start" :aria-expanded="expanded.has(keyOf(project))" @click="toggle(project)">
              {{ expanded.has(keyOf(project)) ? '▾' : '▸' }} {{ project.project }}
            </button>
            <span>{{ duration(project.minutes) }}</span>
            <span>{{ decimalHours(project.minutes) }} h</span>
            <span>{{ formatMoney(project.amount) }}</span>
            <span class="row-gap">
              <button type="button" class="btn btn-sm btn-outline-dark" @click="copy(keyOf(project), position(project))">
                {{ copied === keyOf(project) ? 'Skopiowano' : 'Kopiuj' }}
              </button>
              <button type="button" class="btn btn-sm btn-outline-dark" :disabled="placeholder(project)" :title="placeholder(project) ? 'Najpierw uzupełnij klienta i projekt w dniach' : ''" @click="startRename(project)">
                Zmień nazwę
              </button>
            </span>
          </div>

          <form v-if="editing.key === keyOf(project)" class="row-gap mb-2" @submit.prevent="confirmRename(project)">
            <input v-model="editing.client" class="form-control form-control-sm" aria-label="Nowy klient" maxlength="200" />
            <input v-model="editing.project" class="form-control form-control-sm" aria-label="Nowy projekt" maxlength="200" />
            <button type="submit" class="btn btn-sm btn-secondary">Zapisz</button>
            <button type="button" class="btn btn-sm btn-outline-dark" @click="editing.key = ''">Anuluj</button>
            <span class="muted small">Zmiana dotyczy wszystkich miesięcy</span>
          </form>

          <template v-if="expanded.has(keyOf(project))">
            <button v-for="(item, index) in project.items" :key="index" type="button" class="item-row" @click="$emit('open', item.date)">
              <span class="accent">{{ formatDate(item.date, { weekday: 'short', day: 'numeric', month: 'short' }) }}</span>
              <span>{{ duration(item.minutes) }}</span>
              <span class="muted">{{ [item.tickets, item.note].filter(Boolean).join('  ·  ') }}</span>
            </button>
          </template>
        </template>
      </div>
    </template>
  </div>
</template>
