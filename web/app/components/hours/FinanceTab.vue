<script setup lang="ts">
import { reactive } from 'vue';
import { Calculator } from '~/hours/calculator';
import { formatMoney } from '~/hours/format';
import type { MonthView } from '~/hours/types';
import StatTile from './StatTile.vue';

defineProps<{ view: MonthView }>();

const calculator = reactive(new Calculator());
const keys = ['C', '%', '/', '*', '7', '8', '9', '-', '4', '5', '6', '+', '1', '2', '3', '=', '0', ','];
const labels: Record<string, string> = { '*': '×', '/': '÷' };
</script>

<template>
  <div class="stack">
    <div class="tiles">
      <StatTile label="Netto" :value="formatMoney(view.finance.net)" :hint="`pełne godziny: ${view.finance.billableHours}h`" />
      <StatTile label="Brutto" :value="formatMoney(view.finance.gross)" :hint="`netto + VAT ${view.finance.vatRate}%`" />
      <StatTile label="VAT" :value="formatMoney(view.finance.vat)" :hint="`${view.finance.vatRate}%`" />
      <StatTile label="PIT" :value="formatMoney(view.finance.pit)" :hint="`${view.finance.pitRate}%`" />
      <StatTile label="ZUS" :value="formatMoney(view.finance.zus)" :hint="`${view.finance.zusRate}%`" />
      <StatTile label="Koszty stałe" :value="formatMoney(view.finance.fixedCosts)" :hint="`pozycji: ${view.finance.fixedCostCount}`" />
      <StatTile label="Firmowe" :value="formatMoney(view.finance.company)" hint="brutto − prywatne" />
      <StatTile label="Prywatne" :value="formatMoney(view.finance.private)" hint="po VAT, PIT, ZUS i kosztach" :tone="view.finance.private < 0 ? 'bad' : 'good'" />
    </div>

    <div class="vs-panel compact calculator">
      <div class="fw-bold">Kalkulator</div>
      <div class="muted small">{{ calculator.expression }}</div>
      <div class="h3 mb-1" role="status">{{ calculator.display }}</div>
      <div class="keys">
        <button v-for="key in keys" :key="key" type="button" class="btn btn-sm" :class="key === '=' ? 'btn-secondary' : 'btn-outline-dark'" @click="calculator.press(key)">
          {{ labels[key] ?? key }}
        </button>
      </div>
    </div>
  </div>
</template>
