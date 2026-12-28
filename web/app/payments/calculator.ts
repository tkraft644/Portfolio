import type { Income, PaymentItem, PaymentMonth } from './types';

export const savingsAccount = 'Oszczędnościowe';

const cents = (value: number) => Math.round(value * 100) / 100;
const sum = (values: number[]) => cents(values.reduce((total, value) => total + value, 0));

export const incomeAmount = (income: Income) =>
  income.hours !== null && income.rate !== null ? cents(income.hours * income.rate) : income.amount;

export function applyNorm(month: PaymentMonth, norm: number) {
  month.norm = norm;
  for (const income of month.incomes) {
    if (income.fromHours && income.rate !== null) {
      income.hours = norm;
      income.amount = cents(norm * income.rate);
    }
  }
}

export const taxBase = (month: PaymentMonth) => sum(month.incomes.filter((income) => income.taxed).map(incomeAmount));

export const itemAmount = (item: PaymentItem, base: number) =>
  item.percent === null ? item.amount : cents((base * item.percent) / 100);

export function totals(month: PaymentMonth) {
  const base = taxBase(month);
  const items = [...month.fixed, ...month.variable].map((item) => ({ ...item, amount: itemAmount(item, base) }));
  const due = items.filter((item) => item.amount > 0);
  const open = due.filter((item) => item.status === 'Open');
  const income = sum(month.incomes.map(incomeAmount));
  const costs = sum(items.filter((item) => !item.outsideBudget).map((item) => item.amount));
  const accounts = [...new Set(items.map((item) => item.account).filter(Boolean))].sort((a, b) => a.localeCompare(b, 'pl'));

  return {
    base,
    income,
    costs,
    remaining: cents(income - costs),
    total: sum(due.map((item) => item.amount)),
    open: sum(open.map((item) => item.amount)),
    count: due.length,
    done: due.length - open.length,
    accounts: accounts.map((name) => ({ name, amount: sum(items.filter((item) => item.account === name).map((item) => item.amount)) })),
  };
}

export const monthKey = (year: number, month: number) => year * 12 + month - 1;

export function savingsBalances(months: PaymentMonth[]): Map<number, number> {
  const balances = new Map<number, number>();
  let balance = 0;
  for (const month of [...months].sort((a, b) => monthKey(a.year, a.month) - monthKey(b.year, b.month))) {
    const base = taxBase(month);
    const added = [...month.fixed, ...month.variable]
      .filter((item) => item.account === savingsAccount)
      .map((item) => itemAmount(item, base));
    balance = month.savings ?? sum([balance, ...added]);
    balances.set(monthKey(month.year, month.month), balance);
  }

  return balances;
}

export function copyMonth(source: PaymentMonth, year: number, month: number): PaymentMonth {
  const reset = (item: PaymentItem): PaymentItem => ({ ...item, status: 'Open' });
  return {
    year,
    month,
    incomes: source.incomes.map((income) => ({ ...income })),
    fixed: source.fixed.map(reset),
    variable: source.variable.map(reset),
    savings: null,
    norm: 0,
  };
}

export const emptyMonth = (year: number, month: number): PaymentMonth => ({
  year,
  month,
  incomes: [],
  fixed: [],
  variable: [],
  savings: null,
  norm: 0,
});

export function parseAmount(text: string): number | null {
  let normalized = text.replace(/\s|zł/gi, '');
  if (normalized.includes(',')) {
    normalized = normalized.replace(/\./g, '').replace(',', '.');
  }

  if (!normalized) {
    return 0;
  }

  return /^\d+(\.\d*)?$|^\.\d+$/.test(normalized) && Number(normalized) <= 100_000_000 ? cents(Number(normalized)) : null;
}

const plain = new Intl.NumberFormat('pl-PL', { minimumFractionDigits: 2, maximumFractionDigits: 2 });

export const formatAmount = (value: number) => plain.format(value);

export const money = (value: number) => `${plain.format(value)} zł`;
