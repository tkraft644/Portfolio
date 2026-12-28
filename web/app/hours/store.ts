import { reactive } from 'vue';
import { ApiError, request } from './api';
import { fromIso, toIso } from './format';
import type { DayAction, MonthView, ProjectEntry } from './types';

export const state = reactive({
  selected: toIso(new Date()),
  view: null as MonthView | null,
  error: '',
  conflicts: 0,
  sheet: false,
});

export interface DayPayload {
  minutes: number | null;
  note: string;
  tickets: string;
  projects: ProjectEntry[];
}

let queue: Promise<unknown> = Promise.resolve();

export function enqueue<T>(work: () => Promise<T>): Promise<T | undefined> {
  const result = queue.then(async () => {
    try {
      const value = await work();
      state.error = '';
      return value;
    } catch (error) {
      state.error = error instanceof ApiError ? error.message : 'Brak połączenia z serwerem.';
      if (error instanceof ApiError && error.status === 409) {
        await fetchMonth().catch(() => undefined);
        state.conflicts++;
        state.error = 'Dane zmieniły się w innym oknie. Wczytano aktualne, wprowadź zmianę jeszcze raz.';
      }

      return undefined;
    }
  });
  queue = result;
  return result;
}

const selectedMonth = () => {
  const date = fromIso(state.selected);
  return { year: date.getFullYear(), month: date.getMonth() + 1 };
};

async function fetchMonth(): Promise<MonthView> {
  const { year, month } = selectedMonth();
  const view = await request<MonthView>('GET', `/month/${year}/${month}`);
  state.view = view;
  return view;
}

function show(view: MonthView): MonthView {
  const { year, month } = selectedMonth();
  if (view.year === year && view.month === month) {
    state.view = view;
  } else if (state.view) {
    state.view = { ...state.view, revision: view.revision };
  }

  return view;
}

export const loadMonth = () => enqueue(fetchMonth);

export function select(date: string): Promise<unknown> {
  const before = selectedMonth();
  state.selected = date;
  const after = selectedMonth();
  return before.year === after.year && before.month === after.month && state.view ? Promise.resolve() : loadMonth();
}

export function shiftMonth(delta: number): Promise<unknown> {
  const date = fromIso(state.selected);
  const last = new Date(date.getFullYear(), date.getMonth() + delta + 1, 0).getDate();
  return select(toIso(new Date(date.getFullYear(), date.getMonth() + delta, Math.min(date.getDate(), last))));
}

export const saveDay = (date: string, payload: DayPayload) =>
  enqueue(async () =>
    show(await request<MonthView>('PUT', `/days/${date}`, { ...payload, revision: state.view?.revision ?? 0 })),
  );

export const act = (action: DayAction) =>
  enqueue(async () =>
    show(await request<MonthView>('POST', '/actions', { ...action, revision: state.view?.revision ?? 0 })),
  );

export const rename = (client: string, project: string, newClient: string, newProject: string) =>
  enqueue(async () =>
    show(
      await request<MonthView>('POST', '/rename', {
        ...selectedMonth(),
        client,
        project,
        newClient,
        newProject,
        revision: state.view?.revision ?? 0,
      }),
    ),
  );
