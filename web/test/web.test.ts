import { describe, expect, it } from 'vitest';
import { cultureCookieValue, resolveLang } from '../app/utils/lang';
import { messages } from '../app/utils/messages';
import { localPath } from '../app/utils/paths';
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
