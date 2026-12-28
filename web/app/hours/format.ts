export const fullDay = 8 * 60;

const money = new Intl.NumberFormat('pl-PL', { style: 'currency', currency: 'PLN' });
const decimal = new Intl.NumberFormat('pl-PL', { minimumFractionDigits: 2, maximumFractionDigits: 2 });

export function parseDuration(text: string): number | null {
  const normalized = text.trim().replace(/[hH]+$/, '').trim();
  if (normalized.includes(':')) {
    const parts = normalized.split(':').map((part) => part.trim());
    if (parts.length !== 2 || !parts.every((part) => /^\d+$/.test(part))) {
      return null;
    }

    const hours = Number(parts[0]);
    const rest = Number(parts[1]);
    const total = hours * 60 + rest;
    return rest > 59 || total > 24 * 60 ? null : total;
  }

  const value = normalized.replace(',', '.');
  if (!/^(\d+(\.\d*)?|\.\d+)$/.test(value) || Number(value) > 24) {
    return null;
  }

  return Math.round(Number(value) * 60);
}

export function duration(minutes: number): string {
  const absolute = Math.abs(minutes);
  return `${Math.floor(absolute / 60)}:${String(absolute % 60).padStart(2, '0')}`;
}

export function signedDuration(minutes: number): string {
  if (minutes === 0) {
    return '0:00';
  }

  return `${minutes > 0 ? '+' : '-'}${duration(minutes)}`;
}

export const formatMoney = (value: number) => money.format(value);

export const decimalHours = (minutes: number) => decimal.format(minutes / 60);

export function toIso(date: Date): string {
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${date.getFullYear()}-${month}-${day}`;
}

export function fromIso(iso: string): Date {
  const [year = 0, month = 1, day = 1] = iso.split('-').map(Number);
  return new Date(year, month - 1, day);
}

export function formatDate(iso: string, options: Intl.DateTimeFormatOptions): string {
  const text = fromIso(iso).toLocaleDateString('pl-PL', options);
  return text.charAt(0).toUpperCase() + text.slice(1);
}

export function monthName(month: number): string {
  const text = new Date(2000, month - 1, 1).toLocaleDateString('pl-PL', { month: 'long' });
  return text.charAt(0).toUpperCase() + text.slice(1);
}
