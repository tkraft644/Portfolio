<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { monthName } from '~/hours/format';
import { apiGet } from '~/utils/api';
import { copyMonth, emptyMonth, formatAmount, incomeAmount, money, monthKey, parseAmount, savingsAccount, savingsBalances, totals } from '~/payments/calculator';
import { current, findMonth, importFile, load, put, removeMonth, restore, retry, shift, state, update } from '~/payments/store';
import type { Group, Income, PaymentItem, PaymentStatus, PaymentsBackup } from '~/payments/types';
import Dialog from './Dialog.vue';
import IncomeDialog from './IncomeDialog.vue';
import ItemDialog from './ItemDialog.vue';
import ItemList from './ItemList.vue';

type Open =
  | { type: 'item'; group: Group; index: number | null }
  | { type: 'income'; index: number | null }
  | { type: 'savings' }
  | { type: 'menu' }
  | { type: 'backups' }
  | null;

const groups: { key: Group; title: string }[] = [
  { key: 'fixed', title: 'Koszty stałe' },
  { key: 'variable', title: 'Koszty zmienne' },
];

const open = ref<Open>(null);
const onlyOpen = ref(false);
const picker = ref<HTMLInputElement>();
const savingsText = ref('');
const backups = ref<PaymentsBackup[]>([]);

const month = computed(() => findMonth(state.year, state.month));
const summary = computed(() => (month.value ? totals(month.value) : null));
const balance = computed(() => savingsBalances(state.months).get(monthKey(state.year, state.month)) ?? 0);
const title = computed(() => `${monthName(state.month)} ${state.year}`);
const normMonth = computed(() => monthName(state.month === 1 ? 12 : state.month - 1).toLowerCase());
const template = computed(() => {
  const earlier = state.months.filter((item) => monthKey(item.year, item.month) < monthKey(state.year, state.month));
  return earlier.at(-1) ?? state.months[0];
});
const share = computed(() => (summary.value?.count ? Math.round((summary.value.done / summary.value.count) * 100) : 0));
const accounts = computed(() => [
  ...new Set([
    'Firmowe',
    savingsAccount,
    ...state.months.flatMap((item) => [...item.fixed, ...item.variable].map((entry) => entry.account)).filter(Boolean),
  ]),
]);
const editedItem = computed(() =>
  open.value?.type === 'item' && open.value.index !== null ? (month.value?.[open.value.group][open.value.index] ?? null) : null,
);
const editedIncome = computed(() =>
  open.value?.type === 'income' && open.value.index !== null ? (month.value?.incomes[open.value.index] ?? null) : null,
);

const close = () => (open.value = null);

const setStatus = (group: Group, index: number, status: PaymentStatus) => update((draft) => (draft[group][index]!.status = status));
const setAmount = (group: Group, index: number, amount: number) => update((draft) => (draft[group][index]!.amount = amount));

function saveItem(item: PaymentItem, group: Group) {
  const target = open.value;
  if (target?.type !== 'item') {
    return;
  }

  update((draft) => {
    if (target.index === null) {
      draft[group].push(item);
    } else if (group === target.group) {
      draft[group][target.index] = item;
    } else {
      draft[target.group].splice(target.index, 1);
      draft[group].push(item);
    }
  });
  close();
}

function removeItem() {
  const target = open.value;
  if (target?.type !== 'item' || target.index === null || !confirm('Usunąć tę pozycję?')) {
    return;
  }

  update((draft) => draft[target.group].splice(target.index!, 1));
  close();
}

function moveItem(delta: number) {
  const target = open.value;
  if (target?.type !== 'item' || target.index === null) {
    return;
  }

  const from = target.index;
  update((draft) => draft[target.group].splice(from + delta, 0, ...draft[target.group].splice(from, 1)));
  open.value = { ...target, index: from + delta };
}

function saveIncome(income: Income) {
  const target = open.value;
  if (target?.type !== 'income') {
    return;
  }

  update((draft) => {
    if (target.index === null) {
      draft.incomes.push(income);
    } else {
      draft.incomes[target.index] = income;
    }
  });
  close();
}

function removeIncome() {
  const target = open.value;
  if (target?.type !== 'income' || target.index === null || !confirm('Usunąć ten przychód?')) {
    return;
  }

  update((draft) => draft.incomes.splice(target.index!, 1));
  close();
}

function editSavings() {
  savingsText.value = formatAmount(balance.value);
  open.value = { type: 'savings' };
}

function saveSavings(automatic: boolean) {
  const value = parseAmount(savingsText.value);
  if (!automatic && value === null) {
    return;
  }

  update((draft) => (draft.savings = automatic ? null : value));
  close();
}

function pickFile() {
  close();
  picker.value?.click();
}

async function onFile(event: Event) {
  const input = event.target as HTMLInputElement;
  const file = input.files?.[0];
  input.value = '';
  if (file && (!state.months.length || confirm('Miesiące z pliku zastąpią te same miesiące w panelu. Importować?'))) {
    await importFile(file);
  }
}

async function showBackups() {
  backups.value = await apiGet<PaymentsBackup[]>('/api/admin/payments/backups').catch(() => []);
  open.value = { type: 'backups' };
}

async function restoreBackup(backup: PaymentsBackup) {
  if (confirm(`Przywrócić stan z kopii „${backup.name}”?`)) {
    close();
    await restore(backup.id);
  }
}

async function deleteMonth() {
  if (confirm(`Usunąć cały miesiąc ${title.value}?`)) {
    close();
    await removeMonth();
  }
}

function goToday() {
  state.year = current.year;
  state.month = current.month;
}

onMounted(load);
</script>

<template>
  <div class="payments">
    <header class="pay-bar">
      <h2>Opłaty</h2>
      <div class="pay-nav">
        <button type="button" class="btn btn-outline-dark" aria-label="Poprzedni miesiąc" @click="shift(-1)">
          <AdminIcon name="left" />
        </button>
        <strong class="pay-month">{{ title }}</strong>
        <button type="button" class="btn btn-outline-dark" aria-label="Następny miesiąc" @click="shift(1)">
          <AdminIcon name="right" />
        </button>
        <button type="button" class="btn btn-outline-dark" @click="goToday">Dziś</button>
        <button type="button" class="btn btn-outline-dark pay-more" aria-label="Więcej opcji" @click="open = { type: 'menu' }">
          <AdminIcon name="more" />
        </button>
      </div>
    </header>

    <input ref="picker" type="file" accept=".xlsx" class="d-none" aria-label="Plik Excel" @change="onFile" />

    <div v-if="state.error" class="alert alert-danger mb-0 d-flex justify-content-between align-items-center gap-2" role="alert">
      <span>{{ state.error }}</span>
      <button v-if="state.unsaved" type="button" class="btn btn-sm btn-outline-dark" @click="retry">Ponów</button>
    </div>
    <div v-if="state.notice" class="alert alert-success mb-0" role="status">{{ state.notice }}</div>

    <div v-if="!state.loaded" class="pay-muted">Ładowanie…</div>

    <div v-else-if="!month || !summary" class="vs-panel pay-empty">
      <p class="mb-0">Brak opłat za {{ title.toLowerCase() }}.</p>
      <button v-if="template" type="button" class="btn btn-secondary" @click="put(copyMonth(template, state.year, state.month))">
        Skopiuj z: {{ monthName(template.month).toLowerCase() }} {{ template.year }}
      </button>
      <button type="button" class="btn btn-outline-dark" @click="pickFile">Importuj z Excela</button>
      <button type="button" class="btn btn-outline-dark" @click="put(emptyMonth(state.year, state.month))">Pusty miesiąc</button>
    </div>

    <div v-else class="pay-grid">
      <section class="vs-panel compact pay-summary">
        <div class="pay-muted">Zostaje</div>
        <div class="pay-remaining" :class="{ negative: summary.remaining < 0 }">{{ money(summary.remaining) }}</div>
        <div class="pay-split">
          <span class="pay-muted">Przychody <strong>{{ money(summary.income) }}</strong></span>
          <span class="pay-muted">Koszty <strong>{{ money(summary.costs) }}</strong></span>
        </div>
        <div class="pay-track" role="progressbar" aria-label="Załatwione opłaty" :aria-valuenow="share" aria-valuemin="0" aria-valuemax="100">
          <div :style="{ width: `${share}%` }"></div>
        </div>
        <div class="pay-split">
          <span>Do zapłaty <strong>{{ money(summary.open) }}</strong></span>
          <span class="pay-muted">{{ summary.done }} z {{ summary.count }}</span>
        </div>
        <div class="pay-filter" role="group" aria-label="Filtr pozycji">
          <button type="button" :aria-pressed="!onlyOpen" @click="onlyOpen = false">Wszystkie</button>
          <button type="button" :aria-pressed="onlyOpen" @click="onlyOpen = true">Do zapłaty</button>
        </div>
      </section>

      <div class="pay-lists">
        <ItemList
          v-for="group in groups"
          :key="group.key"
          :title="group.title"
          :items="month[group.key]"
          :base="summary.base"
          :only-open="onlyOpen"
          @add="open = { type: 'item', group: group.key, index: null }"
          @edit="(index) => (open = { type: 'item', group: group.key, index })"
          @status="(index, status) => setStatus(group.key, index, status)"
          @amount="(index, amount) => setAmount(group.key, index, amount)"
        />
      </div>

      <div class="pay-extra">
        <section class="vs-panel compact">
          <h3>Przelewy</h3>
          <dl class="pay-accounts">
            <template v-for="account in summary.accounts" :key="account.name">
              <dt>{{ account.name }}</dt>
              <dd>{{ money(account.amount) }}</dd>
            </template>
          </dl>
          <p v-if="!summary.accounts.length" class="pay-muted">Ustaw konto w pozycji, a pojawi się tu suma.</p>
          <button type="button" class="pay-line" @click="editSavings">
            <span>Saldo oszczędnościowe</span>
            <strong>{{ money(balance) }}</strong>
          </button>
        </section>

        <section class="vs-panel compact">
          <div class="pay-list-head">
            <h3>Przychody</h3>
            <span class="pay-sum">{{ money(summary.income) }}</span>
            <button type="button" class="btn btn-tint" @click="open = { type: 'income', index: null }">
              <AdminIcon name="plus" />
              Dodaj
            </button>
          </div>
          <button v-for="(income, index) in month.incomes" :key="index" type="button" class="pay-line" @click="open = { type: 'income', index }">
            <span>
              {{ income.name }}
              <small v-if="income.hours !== null && income.rate !== null">
                {{ formatAmount(income.hours) }} h × {{ money(income.rate) }}{{ income.fromHours ? ` · norma za ${normMonth}` : '' }}
              </small>
            </span>
            <strong>{{ money(incomeAmount(income)) }}</strong>
          </button>
          <p v-if="!month.incomes.length" class="pay-muted mb-0">Brak przychodów.</p>
        </section>
      </div>
    </div>

    <ItemDialog
      v-if="open?.type === 'item' && summary && month"
      :key="`${open.group}-${open.index}`"
      :item="editedItem"
      :group="open.group"
      :base="summary.base"
      :accounts="accounts"
      :first="open.index === 0"
      :last="open.index === month[open.group].length - 1"
      @close="close"
      @save="saveItem"
      @remove="removeItem"
      @move="moveItem"
    />

    <IncomeDialog
      v-if="open?.type === 'income' && month"
      :income="editedIncome"
      :norm="month.norm"
      :norm-month="normMonth"
      @close="close"
      @save="saveIncome"
      @remove="removeIncome"
    />

    <Dialog v-if="open?.type === 'savings'" title="Saldo oszczędnościowe" @close="close">
      <form class="pay-form" novalidate @submit.prevent="saveSavings(false)">
        <p class="pay-muted mb-0">
          Normalnie saldo liczy się samo: poprzedni miesiąc plus pozycje z kontem „{{ savingsAccount }}”. Wpisz kwotę, jeśli jest inne.
        </p>
        <input v-model="savingsText" class="form-control" inputmode="decimal" aria-label="Saldo" autocomplete="off" />
        <div class="pay-dialog-actions">
          <button type="submit" class="btn btn-secondary">Zapisz</button>
          <button type="button" class="btn btn-outline-dark" @click="saveSavings(true)">Licz automatycznie</button>
        </div>
      </form>
    </Dialog>

    <Dialog v-if="open?.type === 'menu'" title="Więcej" @close="close">
      <div class="pay-form">
        <button type="button" class="btn btn-outline-dark" @click="pickFile">Importuj z Excela</button>
        <button type="button" class="btn btn-outline-dark" @click="showBackups">Kopie zapasowe</button>
        <button v-if="month" type="button" class="btn btn-outline-dark pay-danger" @click="deleteMonth">Usuń ten miesiąc</button>
      </div>
    </Dialog>

    <Dialog v-if="open?.type === 'backups'" title="Kopie zapasowe" @close="close">
      <div class="pay-form">
        <p v-if="!backups.length" class="pay-muted mb-0">Jeszcze nie ma kopii.</p>
        <button v-for="backup in backups" :key="backup.id" type="button" class="btn btn-outline-dark" @click="restoreBackup(backup)">
          {{ backup.name }}
        </button>
      </div>
    </Dialog>
  </div>
</template>
