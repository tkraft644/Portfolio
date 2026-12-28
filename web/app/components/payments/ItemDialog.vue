<script setup lang="ts">
import { computed, reactive, ref } from 'vue';
import { formatAmount, itemAmount, money, parseAmount } from '~/payments/calculator';
import type { Group, PaymentItem } from '~/payments/types';
import Dialog from './Dialog.vue';

const props = defineProps<{ item: PaymentItem | null; group: Group; base: number; accounts: string[]; first: boolean; last: boolean }>();
const emit = defineEmits<{ close: []; save: [item: PaymentItem, group: Group]; remove: []; move: [delta: number] }>();

const source = props.item;
const draft = reactive({
  name: source?.name ?? '',
  group: props.group,
  kind: source && source.percent !== null ? 'percent' : 'amount',
  amount: source && source.percent === null && source.amount ? formatAmount(source.amount) : '',
  percent: source?.percent === null || source?.percent === undefined ? '' : String(source.percent).replace('.', ','),
  account: source?.account ?? '',
  outsideBudget: source?.outsideBudget ?? false,
});
const problem = ref('');

const preview = computed(() => {
  const percent = parseAmount(draft.percent);
  return percent === null ? '' : money(itemAmount({ percent } as PaymentItem, props.base));
});

function submit() {
  const amount = parseAmount(draft.amount);
  const percent = parseAmount(draft.percent);
  if (!draft.name.trim()) {
    problem.value = 'Wpisz nazwę.';
    return;
  }

  if (draft.kind === 'amount' ? amount === null : percent === null || percent > 100) {
    problem.value = draft.kind === 'amount' ? 'Wpisz kwotę, np. 120,50.' : 'Wpisz procent od 0 do 100.';
    return;
  }

  emit(
    'save',
    {
      name: draft.name.trim(),
      amount: draft.kind === 'amount' ? amount! : 0,
      percent: draft.kind === 'percent' ? percent : null,
      account: draft.account.trim(),
      outsideBudget: draft.outsideBudget,
      status: source?.status ?? 'Open',
    },
    draft.group,
  );
}
</script>

<template>
  <Dialog :title="item ? 'Edytuj pozycję' : 'Nowa pozycja'" @close="emit('close')">
    <form class="pay-form" novalidate @submit.prevent="submit">
      <label class="form-label" for="pay-name">Nazwa</label>
      <input id="pay-name" v-model="draft.name" class="form-control" maxlength="100" autocomplete="off" />

      <label class="form-label" for="pay-group">Grupa</label>
      <select id="pay-group" v-model="draft.group" class="form-select">
        <option value="fixed">Koszty stałe</option>
        <option value="variable">Koszty zmienne</option>
      </select>

      <label class="form-label" for="pay-kind">Jak liczyć</label>
      <select id="pay-kind" v-model="draft.kind" class="form-select">
        <option value="amount">Stała kwota</option>
        <option value="percent">Procent od przychodu</option>
      </select>

      <template v-if="draft.kind === 'amount'">
        <label class="form-label" for="pay-amount">Kwota</label>
        <input id="pay-amount" v-model="draft.amount" class="form-control" inputmode="decimal" autocomplete="off" />
      </template>
      <template v-else>
        <label class="form-label" for="pay-percent">Procent (od {{ money(base) }})</label>
        <input id="pay-percent" v-model="draft.percent" class="form-control" inputmode="decimal" autocomplete="off" />
        <span class="pay-muted">Wyjdzie {{ preview }}</span>
      </template>

      <label class="form-label" for="pay-account">Przelew na konto</label>
      <input id="pay-account" v-model="draft.account" class="form-control" list="pay-accounts" maxlength="60" autocomplete="off" placeholder="np. Firmowe" />
      <datalist id="pay-accounts">
        <option v-for="name in accounts" :key="name" :value="name" />
      </datalist>

      <label class="pay-check-line">
        <input v-model="draft.outsideBudget" type="checkbox" class="form-check-input" />
        Nie odejmuj od „Zostaje” (np. VAT doliczany na fakturze)
      </label>

      <div v-if="problem" class="alert alert-danger mb-0 py-2" role="alert">{{ problem }}</div>

      <div class="pay-dialog-actions">
        <button type="submit" class="btn btn-secondary">Zapisz</button>
        <button type="button" class="btn btn-outline-dark" @click="emit('close')">Anuluj</button>
      </div>
      <div v-if="item" class="pay-dialog-actions">
        <button type="button" class="btn btn-outline-dark" :disabled="first" @click="emit('move', -1)">↑ Wyżej</button>
        <button type="button" class="btn btn-outline-dark" :disabled="last" @click="emit('move', 1)">↓ Niżej</button>
        <button type="button" class="btn btn-outline-dark pay-danger ms-auto" @click="emit('remove')">Usuń</button>
      </div>
    </form>
  </Dialog>
</template>
