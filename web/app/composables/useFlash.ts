export function useFlash() {
  const flash = useState<{ message: string; path: string } | null>('flash', () => null);
  const show = (message: string, path: string) => (flash.value = { message, path });
  const clear = () => (flash.value = null);

  return { flash, show, clear };
}
