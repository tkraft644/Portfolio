export type Row = Record<string, string>;

export function parseRows(text: string, keys: string[]): Row[] {
  return text
    .split('\n')
    .map((line) => line.trim())
    .filter(Boolean)
    .map((line) => {
      const separator = keys.length > 1 ? line.indexOf('|') : -1;
      const values = separator < 0 ? [line] : [line.slice(0, separator), line.slice(separator + 1)];
      return Object.fromEntries(keys.map((key, index) => [key, (values[index] ?? '').trim()]));
    });
}

const filled = (row: Row, keys: string[]) => keys.some((key) => row[key]?.trim());

export function serializeRows(rows: Row[], keys: string[]): string {
  return rows
    .filter((row) => filled(row, keys))
    .map((row) => keys.map((key) => (row[key] ?? '').replace(/\s*[\r\n]+\s*/g, ' ').trim()).join(' | '))
    .join('\n');
}

export function rowsProblem(rows: Row[], columns: { key: string; label: string }[], required: string[]): string {
  const keys = columns.map((column) => column.key);
  for (const [index, row] of rows.entries()) {
    if (!filled(row, keys)) {
      continue;
    }

    const missing = columns.find((column) => required.includes(column.key) && !row[column.key]?.trim());
    if (missing) {
      return `Pozycja ${index + 1}: uzupełnij pole „${missing.label}”.`;
    }

    if (columns.length > 1 && row[keys[0]!]?.includes('|')) {
      return `Pozycja ${index + 1}: pole „${columns[0]!.label}” nie może zawierać znaku |.`;
    }
  }

  return '';
}
