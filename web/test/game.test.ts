import { describe, expect, it } from 'vitest';
import { CAR, FULL_WIDTH, jump, MIN_GAP_SECONDS, newGame, speedOf, step, type Game } from '../app/game/engine';
import { medal, playedOn, qualifies } from '../app/game/leaderboard';

const running = (changes: Partial<Game> = {}): Game => ({ ...newGame(FULL_WIDTH), phase: 'running', spawnIn: 100, ...changes });
const run = (game: Game, seconds: number) => {
  for (let time = 0; time < seconds; time += 1 / 60) {
    step(game, 1 / 60);
  }
};

describe('engine', () => {
  it('stays still until it is running', () => {
    const game = newGame(FULL_WIDTH);
    jump(game);
    run(game, 1);
    expect([game.score, game.lift, game.velocity]).toEqual([0, 0, 0]);
  });

  it('jumps once and lands again', () => {
    const game = running();
    jump(game);
    run(game, 0.3);
    const height = game.lift;
    jump(game);
    run(game, 0.6);
    expect(height).toBeGreaterThan(90);
    expect([game.lift, game.velocity]).toEqual([0, 0]);
  });

  it('ends on a crash and clears an obstacle with a jump', () => {
    const rock = () => ({ kind: 'rock' as const, x: CAR.x + CAR.w + 60, w: 36, h: 36 });
    const crashed = running({ obstacles: [rock()] });
    run(crashed, 1);
    const jumped = running({ obstacles: [rock()] });
    jump(jumped);
    run(jumped, 0.65);
    expect([crashed.phase, jumped.phase]).toEqual(['over', 'running']);
  });

  it('never spawns obstacles closer than one jump', () => {
    const game = running({ score: 5000, spawnIn: 0 });
    step(game, 1 / 60, () => 0);
    expect(game.spawnIn).toBe(MIN_GAP_SECONDS);
  });

  it('is slower on a narrow screen', () => {
    expect(speedOf(newGame(520))).toBeLessThan(speedOf(newGame(FULL_WIDTH)));
  });
});

describe('leaderboard', () => {
  const entries = Array.from({ length: 10 }, (_, index) => ({ rank: index + 1, playerName: 'x', score: 100 - index * 10, createdAtUtc: '' }));

  it('offers to save only scores that reach the top ten', () => {
    expect([qualifies(10, entries), qualifies(11, entries), qualifies(1, entries.slice(0, 9)), qualifies(0, [])]).toEqual([false, true, true, false]);
  });

  it('shows medals and the date in the page language', () => {
    expect([medal(1), medal(3), medal(4)]).toEqual(['🥇', '🥉', '4']);
    expect(playedOn('2026-03-05T12:00:00', 'en')).toBe('Mar 5, 2026');
    expect(playedOn('2026-03-05T12:00:00Z', 'pl')).toBe('5 mar 2026');
    expect(playedOn('wrong', 'pl')).toBe('—');
  });
});
