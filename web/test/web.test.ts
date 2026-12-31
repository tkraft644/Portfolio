import { describe, expect, it } from 'vitest';
import { contactProblem } from '../app/utils/contact';
import { cvVersions } from '../app/utils/cv';
import { cultureCookieValue, resolveLang } from '../app/utils/lang';
import { messages } from '../app/utils/messages';
import { morphFrom, solidColor } from '../app/utils/morph';
import { localPath } from '../app/utils/paths';
import { applyNorm, copyMonth, incomeAmount, monthSavings, parseAmount, savingsBalances, totals } from '../app/payments/calculator';
import type { PaymentItem, PaymentMonth } from '../app/payments/types';
import { period } from '../app/utils/period';
import { parseRows, rowsProblem, serializeRows } from '../app/utils/rows';
import { groupTechnologies } from '../app/utils/technologies';
import { addNonce, contentSecurityPolicy, isProxied, legacyTarget } from '../server/utils/http';

describe('resolveLang', () => {
  it.each([
    [cultureCookieValue('en'), 'pl', 'en'],
    ['c=pl|uic=pl', 'en-US', 'pl'],
    [null, 'en-GB,en;q=0.9,pl;q=0.8', 'en'],
    [null, 'de-DE,de;q=0.9,pl;q=0.4,en;q=0.6', 'en'],
    [null, 'de-DE', 'pl'],
    ['c=fr|uic=fr', undefined, 'pl'],
  ])('cookie %s, header %s', (cookie, header, expected) => {
    expect(resolveLang(cookie, header)).toBe(expected);
  });
});

describe('contactProblem', () => {
  it('points at the first field that needs fixing', () => {
    const filled = { name: 'Jan', email: 'jan@example.com', message: 'Dzień dobry, mam pytanie.' };
    expect(contactProblem(filled)).toBeNull();
    expect(contactProblem({ ...filled, name: ' J ' })).toBe('name');
    expect(contactProblem({ ...filled, email: 'jan@' })).toBe('email');
    expect(contactProblem({ ...filled, message: 'krótko' })).toBe('message');
  });
});

describe('morphFrom', () => {
  it('starts exactly on the button and keeps its corners round despite the stretch', () => {
    const bubble = { left: 900, top: 700, width: 50, height: 50 };
    const panel = { left: 300, top: 100, width: 500, height: 400 };
    expect(morphFrom(bubble, panel, '50%')).toEqual({
      transform: 'translate(600px, 600px) scale(0.1, 0.125)',
      borderRadius: '250px / 200px',
    });
  });
});

describe('solidColor', () => {
  it('replaces the see-through background of an outline button', () => {
    const colors = ['rgba(0, 0, 0, 0)', 'transparent', 'rgb(19, 102, 214)', 'rgba(19, 102, 214, 0.5)'];
    expect(colors.map((color) => solidColor(color, '#000'))).toEqual(['#000', '#000', 'rgb(19, 102, 214)', 'rgba(19, 102, 214, 0.5)']);
  });
});

describe('cvVersions', () => {
  it('puts the version in the page language first and keeps both', () => {
    expect(cvVersions('pl').map((version) => version.fileName)).toEqual(['Tomasz_Kraft_CV_PL.pdf', 'Tomasz_Kraft_CV_EN.pdf']);
    expect(cvVersions('en').map((version) => version.fileName)).toEqual(['Tomasz_Kraft_CV_EN.pdf', 'Tomasz_Kraft_CV_PL.pdf']);
  });
});

describe('localPath', () => {
  it('keeps only paths on this site', () => {
    const paths = ['/admin/hours', '//evil.example', '/\\evil.example', 'https://evil.example', undefined];
    expect(paths.map((path) => localPath(path, '/admin'))).toEqual(['/admin/hours', '/admin', '/admin', '/admin', '/admin']);
  });
});

describe('groupTechnologies', () => {
  it('splits the list and skips empty groups', () => {
    expect(groupTechnologies(['C#', 'Vue 3', 'Docker', 'ASP.NET Core', 'WPF + MVVM', 'xUnit', 'Digital signatures'])).toEqual([
      { key: 'backend', items: ['C#', 'ASP.NET Core', 'Digital signatures'] },
      { key: 'frontend', items: ['Vue 3', 'WPF + MVVM'] },
      { key: 'tools', items: ['Docker', 'xUnit'] },
    ]);
    expect(groupTechnologies(['SQL Server'])).toEqual([{ key: 'backend', items: ['SQL Server'] }]);
  });
});

describe('admin rows', () => {
  const columns = [
    { key: 'name', label: 'Nazwa' },
    { key: 'url', label: 'Adres' },
  ];

  it('reads and writes the line format of the API', () => {
    const rows = parseRows('GitHub | https://github.com/a?x=1|2\n\n Solo ', ['name', 'url']);
    expect(rows).toEqual([
      { name: 'GitHub', url: 'https://github.com/a?x=1|2' },
      { name: 'Solo', url: '' },
    ]);
    expect(serializeRows([...rows, { name: ' ', url: '' }], ['name', 'url'])).toBe('GitHub | https://github.com/a?x=1|2\nSolo | ');
    expect(serializeRows(parseRows('C# | F#', ['name']), ['name'])).toBe('C# | F#');
    expect(serializeRows([{ pl: 'pierwsza\ndruga', en: 'x' }], ['pl', 'en'])).toBe('pierwsza druga | x');
  });

  it('names the first row that the API would drop or split wrongly', () => {
    expect(rowsProblem([{ name: '', url: '' }], columns, ['name', 'url'])).toBe('');
    expect(rowsProblem([{ name: 'GitHub', url: '' }], columns, ['name', 'url'])).toBe('Pozycja 1: uzupełnij pole „Adres”.');
    expect(rowsProblem([{ name: 'a|b', url: 'x' }], columns, ['name'])).toBe('Pozycja 1: pole „Nazwa” nie może zawierać znaku |.');
  });

  it('formats the period', () => {
    expect(period('2024-02-01T00:00:00', null)).toBe('lut 2024 – obecnie');
    expect(period('2022-11-01', '2023-09-30')).toBe('lis 2022 – wrz 2023');
  });
});

describe('payments', () => {
  const item = (name: string, changes: Partial<PaymentItem> = {}): PaymentItem => ({
    name,
    amount: 0,
    percent: null,
    account: '',
    outsideBudget: false,
    status: 'Open',
    ...changes,
  });

  const month: PaymentMonth = {
    year: 2026,
    month: 3,
    incomes: [
      { name: 'A', amount: 2000, hours: null, rate: null, taxed: false, fromHours: false, manual: false },
      { name: 'B', amount: 0, hours: 100, rate: 50, taxed: true, fromHours: false, manual: false },
    ],
    fixed: [item('rent', { amount: 1500, status: 'Paid' }), item('lease', { amount: 300, status: 'Company', account: 'Firma' })],
    variable: [
      item('tax', { percent: 12, account: 'Firma' }),
      item('vat', { percent: 23, outsideBudget: true }),
      item('jar', { amount: 400, account: 'Oszczędnościowe' }),
      item('empty'),
    ],
    savingsStart: null,
    norm: 0,
  };

  it('counts the month like the spreadsheet did', () => {
    const result = totals(month);

    expect([result.income, result.base, result.costs, result.remaining]).toEqual([7000, 5000, 2800, 4200]);
    expect([result.total, result.open, result.done, result.count]).toEqual([3950, 2150, 2, 5]);
    expect(result.accounts).toEqual([
      { name: 'Firma', amount: 900 },
      { name: 'Oszczędnościowe', amount: 400 },
    ]);
  });

  it('says how much can go from the company account to the private one', () => {
    const invoiced: PaymentMonth = {
      ...month,
      fixed: [...month.fixed, item('phone', { amount: 100, status: 'Company' })],
      variable: [
        item('tax', { percent: 12, account: 'Firmowe', status: 'Paid' }),
        item('vat', { percent: 23, outsideBudget: true, account: 'Firmowe' }),
        item('jar', { amount: 400, account: 'Oszczędnościowe' }),
      ],
    };

    const { company } = totals(invoiced);

    expect([company.incoming, company.vat, company.keep, company.toPrivate]).toEqual([6150, 1150, 2150, 4000]);
    expect(company.items.map((entry) => entry.name)).toEqual(['lease', 'phone', 'tax', 'vat']);
  });

  it('adds confirmed transfers to the savings balance and remembers a typed one', () => {
    const jar = (status: PaymentItem['status']) => item('jar', { amount: 400, account: 'Oszczędnościowe', status });
    const at = (number: number, status: PaymentItem['status'], savingsStart: number | null = null): PaymentMonth => ({
      ...copyMonth(month, 2026, number),
      variable: [jar(status)],
      savingsStart,
    });

    const balances = savingsBalances([at(5, 'Open'), at(3, 'Paid', 1000), at(4, 'Open'), at(6, 'Paid', 50), at(7, 'Paid')]);

    expect([...balances.values()]).toEqual([1400, 1400, 1400, 450, 850]);
    expect(monthSavings(at(3, 'Paid'))).toEqual({ done: 400, waiting: 0 });
    expect(monthSavings(at(3, 'Company'))).toEqual({ done: 0, waiting: 400 });
    expect(copyMonth(month, 2026, 4).fixed.map((entry) => entry.status)).toEqual(['Open', 'Open']);
    expect(month.fixed[0]!.status).toBe('Paid');
  });

  it('keeps an amount typed by hand until the next month', () => {
    const draft = copyMonth(month, 2026, 4);
    Object.assign(draft.incomes[1]!, { fromHours: true, manual: true, amount: 6000 });

    applyNorm(draft, 168);

    expect([draft.incomes[1]!.hours, incomeAmount(draft.incomes[1]!), totals(draft).base]).toEqual([168, 6000, 6000]);
    expect(copyMonth(draft, 2026, 5).incomes[1]!.manual).toBe(false);
  });

  it('takes hours from the monthly norm only where asked', () => {
    const draft = copyMonth(month, 2026, 4);
    draft.incomes[1]!.fromHours = true;

    applyNorm(draft, 168);

    expect(draft.incomes.map((income) => [income.hours, income.amount])).toEqual([
      [null, 2000],
      [168, 8400],
    ]);
    expect(totals(draft).base).toBe(8400);
  });

  it('reads amounts typed the Polish way', () => {
    expect(['1 234,56', '1.234,5', '99.9', '', '12 zł'].map(parseAmount)).toEqual([1234.56, 1234.5, 99.9, 0, 12]);
    expect(['abc', '-5', '1,2,3'].map(parseAmount)).toEqual([null, null, null]);
  });
});

describe('server helpers', () => {
  it('redirects old addresses', () => {
    const paths = ['/Home/About', '/home/contact/', '/app', '/app/projects', '/about', '/apple'];
    expect(paths.map(legacyTarget)).toEqual(['/about', '/contact', '/', '/', null, null]);
  });

  it('forwards only backend paths', () => {
    const paths = ['/api/session', '/files/cv.pdf', '/health', '/health/ready', '/healthy', '/admin', '/apix'];
    expect(paths.map(isProxied)).toEqual([true, true, true, true, false, false, false]);
  });

  it('allows inline scripts only with the request nonce', () => {
    expect(addNonce('<script>a</script><script type="module" src="x"></script><scripts>', 'n')).toBe(
      '<script nonce="n">a</script><script nonce="n" type="module" src="x"></script><scripts>',
    );
    expect(contentSecurityPolicy('n', false)).toContain("script-src 'self' 'nonce-n'");
    expect(contentSecurityPolicy('n', false)).not.toContain('upgrade-insecure-requests');
    expect(contentSecurityPolicy('n', true)).toContain('upgrade-insecure-requests');
  });
});

describe('messages', () => {
  it('has no empty translations', () => {
    expect(Object.values(messages).flatMap((language) => Object.values(language)).filter((text) => !text)).toEqual([]);
  });
});
