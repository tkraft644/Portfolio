import type { Lang } from '../utils/lang';

export interface Entry {
  rank: number;
  playerName: string;
  score: number;
  createdAtUtc: string;
}

export const TOP = 10;

export const qualifies = (score: number, entries: Entry[]) =>
  score > 0 && (entries.length < TOP || score > entries[TOP - 1]!.score);

export const medal = (rank: number) => ['🥇', '🥈', '🥉'][rank - 1] ?? String(rank);

export function playedOn(createdAtUtc: string, lang: Lang): string {
  const date = new Date(/Z|[+-]\d\d:\d\d$/.test(createdAtUtc) ? createdAtUtc : `${createdAtUtc}Z`);
  return Number.isNaN(date.getTime())
    ? '—'
    : new Intl.DateTimeFormat(lang, { day: 'numeric', month: 'short', year: 'numeric' }).format(date);
}
