<script setup lang="ts">
import { computed, reactive, ref } from 'vue';
import { formatAmount, money, parseAmount } from '~/payments/calculator';
import type { Income } from '~/payments/types';
import Dialog from './Dialog.vue';

const props = defineProps<{ income: Income | null; norm: number; normMonth: string }>();
const emit = defineEmits<{ close: []; save: [income: Income]; remove: [] }>();

const source = props.income;
const text = (value: number | null | undefined) => (value === null || value === undefined ? '' : String(value).replace('.', ','));
const draft = reactive({
  name: source?.name ?? '',
  hourly: source ? source.hours !== null && source.rate !== null : false,
  amount: source?.amount ? formatAmount(source.amount) : '',
  hours: text(source?.hours),
  rate: text(source?.rate),
  taxed: source?.taxed ?? false,
  fromHours: source?.fromHours ?? false,
  manual: source?.manual ?? false,
});
const problem = ref('');

const linked = computed(() => draft.hourly && draft.fromHours);
const workedHours = () => (linked.value ? props.norm : parseAmount(draft.hours));
const preview = computed(() => money((workedHours() ?? 0) * (parseAmount(draft.rate) ?? 0)));

function submit() {
  const amount = parseAmount(draft.amount);
  const hours = workedHours();
  const rate = parseAmount(draft.rate);
  if (!draft.name.trim()) {
    problem.value = 'Wpisz nazwę.';
    return;
  }

  if (draft.hourly ? hours === null || hours > 1000 || rate === null || rate > 100000 : amount === null) {
    problem.value = draft.hourly ? 'Wpisz godziny i stawkę jako liczby.' : 'Wpisz kwotę, np. 5000.';
    return;
  }

  const manual = draft.hourly && draft.manual;
  emit('save', {
    name: draft.name.trim(),
    amount: manual ? source!.amount : draft.hourly ? Math.round(hours! * rate! * 100) / 100 : amount!,
    hours: draft.hourly ? hours : null,
    rate: draft.hourly ? rate : null,
    taxed: draft.taxed,
    fromHours: linked.value,
    manual,
  });
}
</script>

<template>
  <Dialog :title="income ? 'Edytuj przychód' : 'Nowy przychód'" @close="emit('close')">
    <form class="pay-form" novalidate @submit.prevent="submit">
      <label class="form-label" for="income-name">Nazwa</label>
      <input id="income-name" v-model="draft.name" class="form-control" maxlength="100" autocomplete="off" />

      <label class="pay-check-line">
        <input v-model="draft.hourly" type="checkbox" class="form-check-input" />
        Licz z godzin i stawki
      </label>

      <template v-if="draft.hourly">
        <label class="pay-check-line">
          <input v-model="draft.fromHours" type="checkbox" class="form-check-input" />
          Godziny z zakładki „Godziny pracy” (norma poprzedniego miesiąca)
        </label>
        <template v-if="draft.fromHours">
          <span class="pay-muted">Norma za {{ normMonth }}: {{ norm }} h. Dni wolne i odbiór oznaczone w „Godzinach pracy” ją zmniejszają.</span>
        </template>
        <template v-else>
          <label class="form-label" for="income-hours">Godziny</label>
          <input id="income-hours" v-model="draft.hours" class="form-control" inputmode="decimal" autocomplete="off" />
        </template>
        <label class="form-label" for="income-rate">Stawka za godzinę</label>
        <input id="income-rate" v-model="draft.rate" class="form-control" inputmode="decimal" autocomplete="off" />
        <span class="pay-muted">Z wyliczenia: {{ preview }}</span>
        <label v-if="source?.manual" class="pay-check-line">
          <input v-model="draft.manual" type="checkbox" class="form-check-input" />
          Zostaw kwotę wpisaną ręcznie ({{ money(source.amount) }})
        </label>
      </template>
      <template v-else>
        <label class="form-label" for="income-amount">Kwota</label>
        <input id="income-amount" v-model="draft.amount" class="form-control" inputmode="decimal" autocomplete="off" />
      </template>

      <label class="pay-check-line">
        <input v-model="draft.taxed" type="checkbox" class="form-check-input" />
        Od tego liczą się pozycje procentowe (PIT, ZUS, VAT)
      </label>

      <div v-if="problem" class="alert alert-danger mb-0 py-2" role="alert">{{ problem }}</div>

      <div class="pay-dialog-actions">
        <button type="submit" class="btn btn-secondary">Zapisz</button>
        <button type="button" class="btn btn-outline-dark" @click="emit('close')">Anuluj</button>
        <button v-if="income" type="button" class="btn btn-outline-dark pay-danger ms-auto" @click="emit('remove')">Usuń</button>
      </div>
    </form>
  </Dialog>
</template>
