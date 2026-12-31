export type Phase = 'ready' | 'running' | 'paused' | 'over';

export interface Obstacle {
  kind: 'rock' | 'stump';
  x: number;
  w: number;
  h: number;
}

export interface Game {
  phase: Phase;
  width: number;
  lift: number;
  velocity: number;
  obstacles: Obstacle[];
  distance: number;
  score: number;
  spawnIn: number;
}

export const CAR = { x: 70, w: 64, h: 40 };
export const FULL_WIDTH = 900;
export const MIN_GAP_SECONDS = 0.75;

const GRAVITY = 2300;
const JUMP_VELOCITY = 760;
const SPEED = { base: 360, ramp: 0.85, max: 820 };
const SPAWN = { min: 0.85, max: 1.35 };

const between = (min: number, max: number, random: () => number) => min + random() * (max - min);

export function newGame(width: number, random: () => number = Math.random): Game {
  return {
    phase: 'ready',
    width,
    lift: 0,
    velocity: 0,
    obstacles: [],
    distance: 0,
    score: 0,
    spawnIn: between(SPAWN.min, SPAWN.max, random),
  };
}

export function speedOf(game: Game): number {
  const narrowness = Math.min(1, Math.max(0.65, game.width / FULL_WIDTH));
  return Math.min(SPEED.max, SPEED.base + game.score * SPEED.ramp) * narrowness;
}

export function jump(game: Game): void {
  if (game.phase === 'running' && game.lift === 0) {
    game.velocity = JUMP_VELOCITY;
  }
}

export function hits(game: Game, obstacle: Obstacle): boolean {
  const overlaps = CAR.x + 6 < obstacle.x + obstacle.w - 3 && CAR.x + CAR.w - 6 > obstacle.x + 3;
  return overlaps && game.lift + 6 < obstacle.h;
}

function obstacle(x: number, random: () => number): Obstacle {
  return random() < 0.6
    ? { kind: 'rock', x, w: between(30, 46, random), h: between(22, 36, random) }
    : { kind: 'stump', x, w: between(18, 26, random), h: between(30, 46, random) };
}

export function step(game: Game, seconds: number, random: () => number = Math.random): void {
  if (game.phase !== 'running') {
    return;
  }

  const speed = speedOf(game);
  game.score += seconds * 10;
  game.distance += speed * seconds;

  game.velocity -= GRAVITY * seconds;
  game.lift += game.velocity * seconds;
  if (game.lift <= 0) {
    game.lift = 0;
    game.velocity = 0;
  }

  for (const item of game.obstacles) {
    item.x -= speed * seconds;
  }
  game.obstacles = game.obstacles.filter((item) => item.x + item.w > -20);

  game.spawnIn -= seconds;
  if (game.spawnIn <= 0) {
    const difficulty = Math.min(2.3, 1 + game.score / 220);
    game.spawnIn = Math.max(MIN_GAP_SECONDS, between(SPAWN.min, SPAWN.max, random) / difficulty);
    game.obstacles.push(obstacle(game.width + 16, random));
  }

  if (game.obstacles.some((item) => hits(game, item))) {
    game.phase = 'over';
  }
}
