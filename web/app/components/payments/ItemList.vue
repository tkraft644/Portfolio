<script setup lang="ts">
import { computed } from 'vue';
import { formatAmount, itemAmount, money } from '~/payments/calculator';
import type { PaymentItem, PaymentStatus } from '~/payments/types';
import AmountInput from './AmountInput.vue';

const props = defineProps<{ title: string; items: PaymentItem[]; base: number; onlyOpen: boolean }>();
const emit = defineEmits<{ add: []; edit: [index: number]; status: [index: number, status: PaymentStatus]; amount: [index: number, amount: number] }>();

const rows = computed(() =>
  props.items
    .map((item, index) => ({ item, index, value: itemAmount(item, props.base) }))
    .filter((row) => !props.onlyOpen || (row.item.status === 'Open' && row.value > 0)),
);
const total = computed(() => props.items.reduce((sum, item) => sum + itemAmount(item, props.base), 0));

const toggle = (index: number, item: PaymentItem, status: PaymentStatus) =>
  emit('status', index, item.status === status ? 'Open' : status);

const details = (item: PaymentItem) =>
  [item.percent === null ? '' : `${String(item.percent).replace('.', ',')}%`, item.account, item.outsideBudget ? 'poza „Zostaje”' : '']
    .filter(Boolean)
    .join(' · ');

</script>

<template>
  <section class="vs-panel compact pay-list">
    <div class="pay-list-head">
      <h3>{{ title }}</h3>
      <span class="pay-sum">{{ money(total) }}</span>
      <button type="button" class="btn btn-tint" @click="emit('add')">
        <AdminIcon name="plus" />
        Dodaj
      </button>
    </div>

    <div v-if="rows.length" class="pay-row pay-columns" aria-hidden="true">
      <span>Zapł.</span>
      <span>Nazwa</span>
      <span class="text-end">Kwota</span>
      <span>Firma</span>
    </div>

    <ul class="pay-rows">
      <li v-for="{ item, index, value } in rows" :key="index" class="pay-row" :class="item.status.toLowerCase()">
        <button type="button" class="pay-toggle paid" :aria-pressed="item.status === 'Paid'" :aria-label="`Zapłacone: ${item.name}`" title="Zapłacone" @click="toggle(index, item, 'Paid')">
          <AdminIcon name="check" />
        </button>
        <button type="button" class="pay-name" :aria-label="`Edytuj: ${item.name}`" @click="emit('edit', index)">
          <span>{{ item.name }}</span>
          <small v-if="details(item)">{{ details(item) }}</small>
        </button>
        <AmountInput v-if="item.percent === null" :value="value" :label="`Kwota: ${item.name}`" @commit="(amount) => emit('amount', index, amount)" />
        <button v-else type="button" class="pay-amount pay-computed" :aria-label="`Kwota: ${item.name}`" @click="emit('edit', index)">
          {{ formatAmount(value) }}
        </button>
        <button type="button" class="pay-toggle company" :aria-pressed="item.status === 'Company'" :aria-label="`Na koncie firmowym: ${item.name}`" title="Na koncie firmowym" @click="toggle(index, item, 'Company')">
          <AdminIcon name="bank" />
        </button>
      </li>
    </ul>

    <p v-if="!rows.length" class="pay-muted mb-0">{{ onlyOpen && items.length ? 'Wszystko załatwione.' : 'Brak pozycji.' }}</p>
  </section>
</template>
