import { CAR, type Game, type Obstacle } from './engine';

export interface Palette {
  text: string;
  muted: string;
  accent: string;
  border: string;
  surface: string;
}

export interface View {
  width: number;
  height: number;
}

export const groundOf = (view: View) => view.height - 46;

const wrap = (value: number, size: number) => ((value % size) + size) % size;

function ridge(ctx: CanvasRenderingContext2D, view: View, offset: number, period: number, points: [number, number][]) {
  const ground = groundOf(view);
  ctx.beginPath();
  ctx.moveTo(0, ground);
  for (let start = -wrap(offset, period); start < view.width + period; start += period) {
    for (const [x, y] of points) {
      ctx.lineTo(start + x * period, ground - y);
    }
  }
  ctx.lineTo(view.width + period, ground);
  ctx.closePath();
  ctx.fill();
}

function cloud(ctx: CanvasRenderingContext2D, x: number, y: number, size: number) {
  ctx.beginPath();
  ctx.arc(x, y, size, Math.PI * 0.5, Math.PI * 1.5);
  ctx.arc(x + size, y - size * 0.7, size, Math.PI, Math.PI * 1.85);
  ctx.arc(x + size * 2.2, y - size * 0.3, size * 0.8, Math.PI * 1.35, Math.PI * 0.2);
  ctx.arc(x + size * 2.4, y + size * 0.35, size * 0.65, Math.PI * 1.6, Math.PI * 0.5);
  ctx.closePath();
  ctx.fill();
}

function backdrop(ctx: CanvasRenderingContext2D, game: Game, view: View, palette: Palette) {
  ctx.fillStyle = palette.accent;
  ctx.globalAlpha = 0.18;
  ctx.beginPath();
  ctx.arc(view.width - 70, 48, 20, 0, Math.PI * 2);
  ctx.fill();

  ctx.fillStyle = palette.muted;
  ctx.globalAlpha = 0.2;
  const span = view.width + 160;
  [[0.1, 46, 14], [0.45, 76, 10], [0.78, 34, 12]].forEach(([at, y, size]) => {
    cloud(ctx, wrap(at! * span - game.distance * 0.08, span) - 80, y!, size!);
  });

  ctx.globalAlpha = 0.14;
  ridge(ctx, view, game.distance * 0.15, 420, [[0, 0], [0.22, 92], [0.36, 48], [0.55, 116], [0.8, 34], [1, 0]]);
  ctx.globalAlpha = 0.2;
  ridge(ctx, view, game.distance * 0.35, 300, [[0, 0], [0.18, 34], [0.34, 24], [0.58, 52], [0.82, 16], [1, 0]]);
  ctx.globalAlpha = 1;
}

function trail(ctx: CanvasRenderingContext2D, game: Game, view: View, palette: Palette) {
  const ground = groundOf(view);
  ctx.strokeStyle = palette.muted;
  ctx.lineWidth = 2;
  ctx.beginPath();
  ctx.moveTo(0, ground + 1);
  ctx.lineTo(view.width, ground + 1);
  ctx.stroke();

  ctx.fillStyle = palette.muted;
  ctx.globalAlpha = 0.5;
  for (let index = 0; index < view.width / 40 + 2; index++) {
    const x = wrap(index * 40 + ((index * 17) % 23) - game.distance, view.width + 40) - 20;
    ctx.fillRect(x, ground + 9 + ((index * 13) % 24), 3 + (index % 3) * 2, 2);
  }
  ctx.globalAlpha = 1;
}

function obstacleShape(ctx: CanvasRenderingContext2D, item: Obstacle, ground: number, palette: Palette) {
  const { x, w, h } = item;
  ctx.fillStyle = palette.text;

  if (item.kind === 'rock') {
    ctx.beginPath();
    ctx.moveTo(x, ground);
    ctx.lineTo(x + w * 0.12, ground - h * 0.55);
    ctx.lineTo(x + w * 0.4, ground - h);
    ctx.lineTo(x + w * 0.72, ground - h * 0.82);
    ctx.lineTo(x + w, ground);
    ctx.closePath();
    ctx.fill();

    ctx.strokeStyle = palette.surface;
    ctx.lineWidth = 2;
    ctx.beginPath();
    ctx.moveTo(x + w * 0.4, ground - h + 3);
    ctx.lineTo(x + w * 0.52, ground - h * 0.45);
    ctx.lineTo(x + w * 0.45, ground - h * 0.2);
    ctx.stroke();
    return;
  }

  ctx.fillRect(x, ground - h, w, h);
  ctx.fillRect(x - 3, ground - 5, w + 6, 5);
  ctx.fillStyle = palette.border;
  ctx.beginPath();
  ctx.ellipse(x + w / 2, ground - h, w / 2, 4, 0, 0, Math.PI * 2);
  ctx.fill();
}

function wheel(ctx: CanvasRenderingContext2D, x: number, y: number, turn: number, palette: Palette) {
  ctx.fillStyle = palette.text;
  ctx.beginPath();
  ctx.arc(x, y, 11, 0, Math.PI * 2);
  ctx.fill();

  ctx.fillStyle = palette.surface;
  ctx.beginPath();
  ctx.arc(x, y, 4.5, 0, Math.PI * 2);
  ctx.fill();

  ctx.strokeStyle = palette.text;
  ctx.lineWidth = 1.5;
  ctx.beginPath();
  ctx.moveTo(x - Math.cos(turn) * 4.5, y - Math.sin(turn) * 4.5);
  ctx.lineTo(x + Math.cos(turn) * 4.5, y + Math.sin(turn) * 4.5);
  ctx.stroke();
}

function car(ctx: CanvasRenderingContext2D, game: Game, ground: number, palette: Palette) {
  const bounce = game.lift === 0 && game.phase === 'running' ? Math.abs(Math.sin(game.distance / 28)) * 1.5 : 0;
  const x = CAR.x;
  const y = ground - CAR.h - game.lift - bounce;

  ctx.fillStyle = palette.text;
  ctx.beginPath();
  ctx.roundRect(x - 5, y + 10, 8, 18, 3);
  ctx.fill();
  ctx.fillRect(x + 8, y - 5, 30, 2);
  ctx.fillRect(x + 11, y - 4, 2, 6);
  ctx.fillRect(x + 33, y - 4, 2, 6);

  ctx.fillStyle = palette.accent;
  ctx.beginPath();
  ctx.moveTo(x + 4, y + 16);
  ctx.lineTo(x + 6, y);
  ctx.lineTo(x + 38, y);
  ctx.lineTo(x + 48, y + 14);
  ctx.lineTo(x + 62, y + 16);
  ctx.lineTo(x + 64, y + 30);
  ctx.lineTo(x + 2, y + 30);
  ctx.closePath();
  ctx.fill();

  ctx.fillStyle = palette.surface;
  ctx.fillRect(x + 10, y + 4, 12, 10);
  ctx.beginPath();
  ctx.moveTo(x + 26, y + 4);
  ctx.lineTo(x + 36, y + 4);
  ctx.lineTo(x + 43, y + 14);
  ctx.lineTo(x + 26, y + 14);
  ctx.closePath();
  ctx.fill();
  ctx.fillRect(x + 59, y + 19, 4, 4);

  ctx.fillStyle = palette.text;
  ctx.fillRect(x + 62, y + 26, 5, 4);

  const turn = game.distance / 11;
  wheel(ctx, x + 15, y + CAR.h - 11, turn, palette);
  wheel(ctx, x + 50, y + CAR.h - 11, turn, palette);
}

export function drawScene(ctx: CanvasRenderingContext2D, game: Game, view: View, palette: Palette) {
  const ground = groundOf(view);
  ctx.clearRect(0, 0, view.width, view.height);
  backdrop(ctx, game, view, palette);
  trail(ctx, game, view, palette);
  for (const item of game.obstacles) {
    obstacleShape(ctx, item, ground, palette);
  }
  car(ctx, game, ground, palette);
}
