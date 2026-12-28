import { describe, expect, it } from 'vitest';
import { Calculator } from '../app/hours/calculator';
import { parseDuration, signedDuration } from '../app/hours/format';

describe('parseDuration', () => {
  it.each([
    ['8', 480],
    ['7:30', 450],
    ['7,5', 450],
    ['0.25', 15],
    ['8h', 480],
  ])('reads %s', (text, minutes) => {
    expect(parseDuration(text)).toBe(minutes);
  });

  it.each(['', 'abc', '8:60', '-1', '25', '24:30'])('rejects "%s"', (text) => {
    expect(parseDuration(text)).toBeNull();
  });

  it('formats signed durations', () => {
    expect([signedDuration(0), signedDuration(90), signedDuration(-5)]).toEqual(['0:00', '+1:30', '-0:05']);
  });
});

describe('Calculator', () => {
  const run = (keys: string[]) => {
    const calculator = new Calculator();
    keys.forEach((key) => calculator.press(key));
    return calculator.display;
  };

  it('chains operations', () => {
    expect(run(['1', '0', '+', '5', '*', '2', '='])).toBe('30');
  });

  it('adds a percentage of the stored value', () => {
    expect(run(['2', '0', '0', '+', '2', '3', '%', '='])).toBe('246');
  });

  it('avoids binary rounding noise', () => {
    expect(run(['0', ',', '1', '+', '0', ',', '2', '='])).toBe('0,3');
  });

  it('reports division by zero', () => {
    expect(run(['1', '/', '0', '='])).toBe('Błąd');
  });
});
