export interface VisitEvent {
  visitId: string;
  kind: 'page' | 'cv' | 'message';
  path: string;
  seconds: number;
  referrer: string | null;
  device: 'mobile' | 'desktop';
  language: 'pl' | 'en';
  createdAtUtc: string;
}

export interface Visit {
  id: string;
  startedAt: Date;
  seconds: number;
  device: VisitEvent['device'];
  language: VisitEvent['language'];
  referrer: string | null;
  steps: { kind: VisitEvent['kind']; path: string; seconds: number }[];
}

export const pageNames: Record<string, string> = {
  '/': 'Strona główna',
  '/about': 'O mnie',
  '/projects': 'Projekty',
  '/contact': 'Kontakt',
  '/fun': 'Mini gra',
};

export function duration(seconds: number): string {
  if (seconds < 60) {
    return `${seconds} s`;
  }

  const minutes = Math.floor(seconds / 60);
  return seconds % 60 ? `${minutes} min ${seconds % 60} s` : `${minutes} min`;
}

const dayKey = (date: Date) => `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;

function ranked(values: string[]) {
  const counts = new Map<string, number>();
  for (const value of values) {
    counts.set(value, (counts.get(value) ?? 0) + 1);
  }

  return [...counts].map(([name, count]) => ({ name, count })).sort((a, b) => b.count - a.count || a.name.localeCompare(b.name));
}

export function summarize(events: VisitEvent[], days: number, now: Date) {
  const byVisit = new Map<string, Visit>();
  const ordered = [...events].sort((a, b) => a.createdAtUtc.localeCompare(b.createdAtUtc));
  for (const event of ordered) {
    let visit = byVisit.get(event.visitId);
    if (!visit) {
      visit = { id: event.visitId, startedAt: new Date(event.createdAtUtc), seconds: 0, device: event.device, language: event.language, referrer: event.referrer, steps: [] };
      byVisit.set(event.visitId, visit);
    }

    visit.seconds += event.seconds;
    visit.steps.push({ kind: event.kind, path: event.path, seconds: event.seconds });
  }

  const visits = [...byVisit.values()].sort((a, b) => b.startedAt.getTime() - a.startedAt.getTime());
  const views = events.filter((event) => event.kind === 'page');
  const perDay = ranked(visits.map((visit) => dayKey(visit.startedAt)));

  return {
    visits,
    views: views.length,
    averageSeconds: visits.length ? Math.round(visits.reduce((sum, visit) => sum + visit.seconds, 0) / visits.length) : 0,
    cvDownloads: events.filter((event) => event.kind === 'cv').length,
    messages: events.filter((event) => event.kind === 'message').length,
    pages: ranked(views.map((event) => event.path)).map(({ name, count }) => ({
      path: name,
      views: count,
      averageSeconds: Math.round(views.filter((event) => event.path === name).reduce((sum, event) => sum + event.seconds, 0) / count),
    })),
    daily: Array.from({ length: days }, (_, index) => {
      const date = new Date(now.getFullYear(), now.getMonth(), now.getDate() - (days - 1 - index));
      return { date, count: perDay.find((day) => day.name === dayKey(date))?.count ?? 0 };
    }),
    sources: ranked(visits.map((visit) => visit.referrer ?? 'wejście bezpośrednie')),
    devices: ranked(visits.map((visit) => (visit.device === 'mobile' ? 'telefon' : 'komputer'))),
  };
}
