export interface Box {
  left: number;
  top: number;
  width: number;
  height: number;
}

export function morphFrom(source: Box, target: Box, radius: string) {
  const scaleX = source.width / target.width;
  const scaleY = source.height / target.height;
  const value = parseFloat(radius) || 0;
  const corner = radius.endsWith('%') ? (value / 100) * Math.min(source.width, source.height) : value;

  return {
    transform: `translate(${source.left - target.left}px, ${source.top - target.top}px) scale(${scaleX}, ${scaleY})`,
    borderRadius: `${corner / scaleX}px / ${corner / scaleY}px`,
  };
}

export const solidColor = (color: string, fallback: string) => (color === 'transparent' || /,\s*0\)$/.test(color) ? fallback : color);

export const reducedMotion = () => window.matchMedia('(prefers-reduced-motion: reduce)').matches;
