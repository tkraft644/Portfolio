const month = new Intl.DateTimeFormat('pl-PL', { month: 'short', year: 'numeric', timeZone: 'UTC' });

export function period(from: string, to: string | null): string {
  const format = (value: string) => month.format(new Date(`${value.slice(0, 10)}T00:00:00Z`));
  return `${format(from)} – ${to ? format(to) : 'obecnie'}`;
}
