<script setup lang="ts">
import { duration, pageNames, summarize, type VisitEvent } from '~/utils/stats';

definePageMeta({ middleware: 'admin' });

const SHOWN_VISITS = 30;
const periods = [7, 30, 90];

const { failure, run } = useForm();
const days = ref(30);
const events = ref<VisitEvent[] | null>(null);

const summary = computed(() => summarize(events.value ?? [], days.value, new Date()));
const highest = computed(() => Math.max(1, ...summary.value.daily.map((day) => day.count)));
const tiles = computed(() => [
  { label: 'Wizyty', value: summary.value.visits.length },
  { label: 'Odsłony', value: summary.value.views },
  { label: 'Średni czas wizyty', value: duration(summary.value.averageSeconds) },
  { label: 'Pobrania CV', value: summary.value.cvDownloads },
  { label: 'Wiadomości', value: summary.value.messages },
]);

const day = new Intl.DateTimeFormat('pl-PL', { day: 'numeric', month: 'short' });
const moment = new Intl.DateTimeFormat('pl-PL', { day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' });
const actions = { cv: 'pobrał CV', message: 'wysłał wiadomość' };

const load = () =>
  run(async () => {
    events.value = await apiGet<VisitEvent[]>(`/api/admin/stats?days=${days.value}`);
  });

function choose(value: number) {
  days.value = value;
  void load();
}

onMounted(load);
</script>

<template>
  <AdminPage title="Statystyki" hint="Anonimowe odwiedziny publicznych stron, bez Twoich po zalogowaniu." :failure="failure">
    <template #actions>
      <button v-for="value in periods" :key="value" type="button" class="btn btn-sm" :class="days === value ? 'btn-primary' : 'btn-outline-dark'" :aria-pressed="days === value" @click="choose(value)">
        {{ value }} dni
      </button>
    </template>

    <div v-if="events && !events.length" class="admin-table">
      <div class="admin-empty">Brak odwiedzin w tym okresie.</div>
    </div>

    <template v-else-if="events">
      <dl class="stats-tiles">
        <div v-for="tile in tiles" :key="tile.label" class="stats-tile">
          <dt>{{ tile.label }}</dt>
          <dd>{{ tile.value }}</dd>
        </div>
      </dl>

      <section class="admin-card mb-3">
        <h3>Wizyty dziennie</h3>
        <div class="stats-peak">max {{ highest }}</div>
        <div class="stats-bars">
          <div v-for="item in summary.daily" :key="item.date.getTime()" class="stats-bar" :title="`${day.format(item.date)}: ${item.count}`">
            <span :style="{ height: `${(item.count / highest) * 100}%` }"></span>
          </div>
        </div>
        <div class="stats-axis">
          <span>{{ day.format(summary.daily[0]!.date) }}</span>
          <span>{{ day.format(summary.daily.at(-1)!.date) }}</span>
        </div>
      </section>

      <section class="admin-card mb-3">
        <h3>Strony</h3>
        <table class="stats-table">
          <thead>
            <tr><th>Strona</th><th>Odsłony</th><th>Średni czas</th></tr>
          </thead>
          <tbody>
            <tr v-for="page in summary.pages" :key="page.path">
              <td>{{ pageNames[page.path] ?? page.path }}</td>
              <td>{{ page.views }}</td>
              <td>{{ duration(page.averageSeconds) }}</td>
            </tr>
          </tbody>
        </table>
      </section>

      <div class="stats-columns">
        <section v-for="group in [{ title: 'Skąd przyszli', items: summary.sources }, { title: 'Urządzenia', items: summary.devices }]" :key="group.title" class="admin-card">
          <h3>{{ group.title }}</h3>
          <table class="stats-table">
            <tbody>
              <tr v-for="item in group.items" :key="item.name">
                <td>{{ item.name }}</td>
                <td>{{ item.count }}</td>
              </tr>
            </tbody>
          </table>
        </section>
      </div>

      <section class="admin-card mt-3">
        <h3>Ostatnie wizyty</h3>
        <ul class="stats-visits">
          <li v-for="visit in summary.visits.slice(0, SHOWN_VISITS)" :key="visit.id">
            <div class="admin-sub">
              {{ moment.format(visit.startedAt) }} · {{ visit.device === 'mobile' ? 'telefon' : 'komputer' }} · {{ visit.language.toUpperCase() }}
              <template v-if="visit.referrer"> · z {{ visit.referrer }}</template>
              · razem {{ duration(visit.seconds) }}
            </div>
            <ol class="stats-steps">
              <li v-for="(step, index) in visit.steps" :key="index" :class="{ done: step.kind !== 'page' }">
                <template v-if="step.kind === 'page'">{{ pageNames[step.path] ?? step.path }} <small>{{ duration(step.seconds) }}</small></template>
                <template v-else>{{ actions[step.kind] }}</template>
              </li>
            </ol>
          </li>
        </ul>
      </section>
    </template>
  </AdminPage>
</template>
