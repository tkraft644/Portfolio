<script setup lang="ts">
import { onMounted, reactive, ref } from 'vue';
import { ApiError, dataUrl, request } from '~/hours/api';
import { formatMoney, monthName } from '~/hours/format';
import { enqueue, loadMonth, state } from '~/hours/store';
import type { Backup, Settings } from '~/hours/types';

const settings = ref<Settings | null>(null);
const backups = ref<Backup[]>([]);
const notice = ref('');
const now = new Date();
const added = reactive({ month: now.getMonth() + 1, year: now.getFullYear(), rate: null as number | null });

async function fetchAll() {
  settings.value = await request<Settings>('GET', '/settings');
  backups.value = await request<Backup[]>('GET', '/backups');
}

const load = () => enqueue(fetchAll);

function addRate() {
  if (!settings.value || !added.rate || added.rate <= 0) {
    return;
  }

  settings.value.rates = [
    ...settings.value.rates.filter((rate) => rate.year !== added.year || rate.month !== added.month),
    { year: added.year, month: added.month, rate: added.rate },
  ].sort((a, b) => a.year - b.year || a.month - b.month);
  added.rate = null;
  save();
}

async function refresh(message: string) {
  await loadMonth();
  await load();
  notice.value = message;
}

async function save() {
  notice.value = '';
  const saved = await enqueue(async () => {
    try {
      settings.value = await request<Settings>('PUT', '/settings', settings.value);
      return true;
    } catch (error) {
      if (error instanceof ApiError && error.status === 409) {
        await fetchAll();
      }

      throw error;
    }
  });
  if (saved) {
    await refresh('Zapisano');
  }
}

async function replaceData(question: string, work: () => Promise<unknown>) {
  if (!confirm(question)) {
    return;
  }

  notice.value = '';
  const done = await enqueue(async () => {
    await work();
    return true;
  });
  if (done) {
    await refresh('Wczytano dane');
  }
}

async function importFile(event: Event) {
  const input = event.target as HTMLInputElement;
  const file = input.files?.[0];
  if (!file) {
    return;
  }

  await replaceData(`Zastąpić dane w panelu zawartością pliku ${file.name}? Obecne trafią do kopii.`, () => {
    const form = new FormData();
    form.append('revision', String(state.view?.revision ?? 0));
    form.append('file', file);
    return request('POST', '/import', form);
  });
  input.value = '';
}

const restore = (backup: Backup) =>
  replaceData(`Przywrócić kopię ${backup.name}? Obecne dane trafią do osobnej kopii.`, () =>
    request('POST', `/backups/${backup.id}/restore`, { revision: state.view?.revision ?? 0 }),
  );

onMounted(load);
</script>

<template>
  <div v-if="settings" class="stack settings">
    <div v-if="notice" class="alert alert-success py-2 mb-0" role="status">{{ notice }}</div>

    <div class="vs-panel compact stack">
      <div class="fw-bold">Stawka godzinowa</div>
      <div v-for="(rate, index) in settings.rates" :key="`${rate.year}-${rate.month}`" class="row-gap">
        <span class="grow">od: {{ monthName(rate.month) }} {{ rate.year }}</span>
        <strong>{{ formatMoney(rate.rate) }}</strong>
        <button type="button" class="btn btn-sm btn-outline-dark" aria-label="Usuń stawkę" @click="settings.rates.splice(index, 1); save()">✕</button>
      </div>
      <div v-if="!settings.rates.length" class="warn small">Brak stawki, kwoty będą zerowe.</div>
      <div class="muted small">Nowa stawka obowiązuje od wybranego miesiąca. Wcześniejsze miesiące się nie zmieniają.</div>
      <form class="row-gap" @submit.prevent="addRate">
        <select v-model.number="added.month" class="form-select form-select-sm" aria-label="Miesiąc">
          <option v-for="month in 12" :key="month" :value="month">{{ monthName(month) }}</option>
        </select>
        <input v-model.number="added.year" type="number" min="2000" max="2100" class="form-control form-control-sm time" aria-label="Rok" />
        <input v-model.number="added.rate" type="number" min="0.01" step="0.01" class="form-control form-control-sm time" placeholder="zł/h" aria-label="Stawka" />
        <button type="submit" class="btn btn-sm btn-secondary">Ustaw stawkę</button>
      </form>
    </div>

    <form class="vs-panel compact stack" @submit.prevent="save">
      <div class="fw-bold">Podatki i składki</div>
      <label class="row-gap"><span class="label">PIT %</span><input v-model.number="settings.pitRate" type="number" min="0" max="100" step="0.01" required class="form-control form-control-sm time" /></label>
      <label class="row-gap"><span class="label">ZUS %</span><input v-model.number="settings.zusRate" type="number" min="0" max="100" step="0.01" required class="form-control form-control-sm time" /></label>
      <label class="row-gap"><span class="label">VAT %</span><input v-model.number="settings.vatRate" type="number" min="0" max="100" step="0.01" required class="form-control form-control-sm time" /></label>

      <div class="fw-bold mt-2">Koszty stałe (miesięcznie)</div>
      <div v-for="(cost, index) in settings.fixedCosts" :key="index" class="row-gap">
        <input v-model="cost.name" class="form-control form-control-sm grow" placeholder="Nazwa" aria-label="Nazwa kosztu" maxlength="200" />
        <input v-model.number="cost.amount" type="number" min="0" step="0.01" required class="form-control form-control-sm time" aria-label="Kwota" />
        <button type="button" class="btn btn-sm btn-outline-dark" aria-label="Usuń koszt" @click="settings.fixedCosts.splice(index, 1)">✕</button>
      </div>
      <div class="row-gap">
        <button type="button" class="btn btn-sm btn-outline-dark" @click="settings.fixedCosts.push({ name: '', amount: 0 })">+ Koszt</button>
        <button type="submit" class="btn btn-sm btn-secondary">Zapisz podatki i koszty</button>
      </div>
    </form>

    <div class="vs-panel compact stack">
      <div class="fw-bold">Dane</div>
      <label class="muted small" for="hours-import">Import pliku dane2.json z aplikacji na Macu (Documents/Godziny pracy)</label>
      <input id="hours-import" type="file" accept=".json,application/json" class="form-control form-control-sm" @change="importFile" />
      <div><a class="btn btn-sm btn-outline-dark" :href="dataUrl">Pobierz dane2.json</a></div>

      <div class="fw-bold small mt-2">Kopie zapasowe (tworzone przy pierwszej zmianie dnia)</div>
      <div v-if="!backups.length" class="muted small">Jeszcze nie ma kopii</div>
      <div v-for="backup in backups" :key="backup.id" class="row-gap">
        <span class="grow small">{{ backup.name }}</span>
        <button type="button" class="btn btn-sm btn-outline-dark" @click="restore(backup)">Przywróć</button>
      </div>
    </div>
  </div>
</template>
