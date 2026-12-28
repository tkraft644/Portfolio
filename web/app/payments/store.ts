import { reactive, toRaw } from 'vue';
import { ApiError, apiGet, apiSend } from '../utils/api';
import { applyNorm, monthKey } from './calculator';
import type { PaymentMonth, PaymentsView } from './types';

const base = '/api/admin/payments';
const today = new Date();

export const current = { year: today.getFullYear(), month: today.getMonth() + 1 };

export const state = reactive({
  loaded: false,
  revision: 0,
  months: [] as PaymentMonth[],
  year: current.year,
  month: current.month,
  error: '',
  notice: '',
  unsaved: false,
});

let queue: Promise<unknown> = Promise.resolve();
let conflicts = 0;
let failed = { year: 0, month: 0 };

export const findMonth = (year: number, month: number) =>
  state.months.find((item) => item.year === year && item.month === month);

function apply(view: PaymentsView) {
  state.revision = view.revision;
  state.months = view.months.map((month) => ({
    ...month,
    incomes: month.incomes.map((income) => ({ ...income, name: income.name ?? '' })),
    fixed: month.fixed.map((item) => ({ ...item, name: item.name ?? '', account: item.account ?? '' })),
    variable: month.variable.map((item) => ({ ...item, name: item.name ?? '', account: item.account ?? '' })),
  }));
}

const reload = async () => apply(await apiGet<PaymentsView>(base));

function enqueue(work: () => Promise<void>): Promise<boolean> {
  const seen = conflicts;
  const result = queue.then(async () => {
    try {
      await work();
      if (seen === conflicts) {
        state.error = '';
      }

      return true;
    } catch (error) {
      state.error = error instanceof ApiError ? error.message : 'Brak połączenia z serwerem. Zmiana nie została zapisana.';
      if (error instanceof ApiError && error.status === 409) {
        conflicts += 1;
        state.unsaved = false;
        await reload().catch(() => undefined);
        state.error = 'Dane zmieniły się w innym oknie. Wczytano aktualne, wprowadź zmianę jeszcze raz.';
      }

      return false;
    }
  });
  queue = result;
  return result;
}

export async function load() {
  state.notice = '';
  state.loaded = await enqueue(reload);
  if (state.loaded && !findMonth(state.year, state.month)) {
    showLatest();
  }
}

export function showLatest() {
  const earlier = state.months.filter((item) => monthKey(item.year, item.month) <= monthKey(current.year, current.month));
  const latest = findMonth(current.year, current.month) ?? earlier.at(-1) ?? state.months.at(-1);
  if (latest) {
    state.year = latest.year;
    state.month = latest.month;
  }
}

export function shift(delta: number) {
  const key = monthKey(state.year, state.month) + delta;
  state.year = Math.floor(key / 12);
  state.month = (key % 12) + 1;
  state.notice = '';
}

function save(year: number, month: number) {
  const seen = conflicts;
  return enqueue(async () => {
    const data = findMonth(year, month);
    if (data) {
      const view = await apiSend<{ revision: number; norm: number }>('PUT', `${base}/months/${year}/${month}`, {
        revision: state.revision,
        month: toRaw(data),
      });
      state.revision = view.revision;
      const latest = findMonth(year, month);
      if (latest) {
        applyNorm(latest, view.norm);
      }
    }
  }).then((saved) => {
    if (saved) {
      state.unsaved = false;
    } else if (seen === conflicts) {
      failed = { year, month };
      state.unsaved = true;
    }

    return saved;
  });
}

export function put(data: PaymentMonth) {
  const key = monthKey(data.year, data.month);
  state.months = [...state.months.filter((item) => monthKey(item.year, item.month) !== key), data].sort(
    (a, b) => monthKey(a.year, a.month) - monthKey(b.year, b.month),
  );
  state.notice = '';
  return save(data.year, data.month);
}

export function update(change: (draft: PaymentMonth) => void) {
  const data = findMonth(state.year, state.month);
  if (!data) {
    return Promise.resolve(false);
  }

  const draft = JSON.parse(JSON.stringify(data)) as PaymentMonth;
  change(draft);
  return put(draft);
}

export const retry = () => save(failed.year, failed.month);

export const removeMonth = () =>
  enqueue(async () => {
    const view = await apiSend<{ revision: number }>('DELETE', `${base}/months/${state.year}/${state.month}`, {
      revision: state.revision,
    });
    await reload();
    state.revision = view.revision;
  });

export const importFile = (file: File) =>
  enqueue(async () => {
    const form = new FormData();
    form.append('revision', String(state.revision));
    form.append('file', file);
    apply(await apiSend<PaymentsView>('POST', `${base}/import`, form));
    showLatest();
    state.notice = `Zaimportowano. Miesięcy w panelu: ${state.months.length}.`;
  });

export const restore = (id: number) =>
  enqueue(async () => {
    await apiSend('POST', `${base}/backups/${id}/restore`, { revision: state.revision });
    await reload();
    state.notice = 'Przywrócono kopię.';
  });
