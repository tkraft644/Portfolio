import { describe, expect, it } from 'vitest';
import { duration, summarize, type VisitEvent } from '../app/utils/stats';
import { randomId, stopwatch } from '../app/utils/visits';

describe('stopwatch', () => {
  it('counts only the time the page was visible', () => {
    let now = 0;
    const clock = stopwatch(() => now);
    clock.start();
    now = 4000;
    clock.stop();
    now = 60000;
    clock.start();
    now = 63000;
    expect(clock.seconds()).toBe(7);
  });

  it('makes ids the server accepts', () => {
    expect(randomId()).toMatch(/^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/);
  });
});

describe('summarize', () => {
  const event = (changes: Partial<VisitEvent>): VisitEvent => ({
    visitId: 'a',
    kind: 'page',
    path: '/',
    seconds: 10,
    referrer: null,
    device: 'desktop',
    language: 'pl',
    createdAtUtc: '2026-05-10T12:00:00Z',
    ...changes,
  });

  it('groups events into visits and counts pages and downloads', () => {
    const result = summarize(
      [
        event({ path: '/projects', seconds: 50, createdAtUtc: '2026-05-10T12:01:00Z' }),
        event({ referrer: 'google.com' }),
        event({ kind: 'cv', seconds: 0, createdAtUtc: '2026-05-10T12:02:00Z' }),
        event({ visitId: 'b', device: 'mobile', seconds: 20, createdAtUtc: '2026-05-09T12:00:00Z' }),
      ],
      3,
      new Date('2026-05-10T18:00:00Z'),
    );

    expect([result.visits.length, result.views, result.averageSeconds, result.cvDownloads]).toEqual([2, 3, 40, 1]);
    expect(result.visits[0]!.steps.map((step) => step.path)).toEqual(['/', '/projects', '/']);
    expect(result.pages[0]).toEqual({ path: '/', views: 2, averageSeconds: 15 });
    expect(result.daily.map((day) => day.count)).toEqual([0, 1, 1]);
    expect(result.sources.map((source) => source.name)).toEqual(['google.com', 'wejście bezpośrednie']);
  });

  it('shows time in seconds and minutes', () => {
    expect([duration(45), duration(120), duration(125)]).toEqual(['45 s', '2 min', '2 min 5 s']);
  });
});
