const symbols: Record<string, string> = { '*': '×', '/': '÷' };

const read = (text: string) => Number(text.replace(',', '.'));

const write = (value: number) => String(Number(value.toFixed(8))).replace('.', ',');

export class Calculator {
  display = '0';
  expression = 'Gotowy';
  private stored: number | null = null;
  private operator: string | null = null;
  private reset = false;

  press(key: string): void {
    if (this.display === 'Błąd' && key !== 'C') {
      this.clear();
    }

    if (/^\d$/.test(key)) {
      if (this.reset || this.display === '0') {
        this.display = key;
        this.reset = false;
      } else if (this.display.length < 16) {
        this.display += key;
      }

      return;
    }

    if (key === ',') {
      if (this.reset) {
        this.display = '0,';
        this.reset = false;
      } else if (!this.display.includes(',')) {
        this.display += ',';
      }
    } else if (['+', '-', '*', '/'].includes(key)) {
      this.setOperator(key);
    } else if (key === '%') {
      this.percentage();
    } else if (key === '=') {
      this.complete();
    } else if (key === 'C') {
      this.clear();
    }
  }

  private setOperator(next: string): void {
    const current = read(this.display);
    if (this.stored !== null && this.operator !== null && !this.reset) {
      const result = apply(this.stored, current, this.operator);
      if (result === null) {
        this.fail();
        return;
      }

      this.stored = result;
      this.display = write(result);
    } else {
      this.stored = current;
    }

    this.operator = next;
    this.reset = true;
    this.expression = `${write(this.stored)} ${symbols[next] ?? next}`;
  }

  private percentage(): void {
    const current = read(this.display);
    const relative = this.stored !== null && (this.operator === '+' || this.operator === '-');
    this.display = write(relative ? (this.stored! * current) / 100 : current / 100);
    this.expression = `${write(current)}%`;
    this.reset = true;
  }

  private complete(): void {
    if (this.stored === null || this.operator === null) {
      return;
    }

    const current = read(this.display);
    const result = apply(this.stored, current, this.operator);
    if (result === null) {
      this.fail();
      return;
    }

    this.expression = `${write(this.stored)} ${symbols[this.operator] ?? this.operator} ${write(current)} =`;
    this.display = write(result);
    this.stored = null;
    this.operator = null;
    this.reset = true;
  }

  private clear(): void {
    this.display = '0';
    this.expression = 'Gotowy';
    this.stored = null;
    this.operator = null;
    this.reset = false;
  }

  private fail(): void {
    this.display = 'Błąd';
    this.expression = 'Nie można wykonać działania';
    this.stored = null;
    this.operator = null;
    this.reset = true;
  }
}

function apply(left: number, right: number, operator: string): number | null {
  const result =
    operator === '+' ? left + right : operator === '-' ? left - right : operator === '*' ? left * right : left / right;
  return Number.isFinite(result) ? result : null;
}
