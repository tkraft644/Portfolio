export function useForm() {
  const errors = ref<Record<string, string[]>>({});
  const failure = ref('');
  const busy = ref(false);

  function errorFor(field: string): string {
    const wanted = field.toLowerCase();
    return Object.entries(errors.value)
      .filter(([key]) => key.replace(/^\$\./, '').toLowerCase() === wanted)
      .flatMap(([, messages]) => messages)
      .join(' ');
  }

  async function run(work: () => Promise<unknown>): Promise<boolean> {
    busy.value = true;
    errors.value = {};
    failure.value = '';
    try {
      await work();
      return true;
    } catch (error) {
      if (error instanceof ApiError && Object.keys(error.errors).length) {
        errors.value = error.errors;
      } else {
        failure.value = error instanceof ApiError ? error.message : 'Brak połączenia z serwerem.';
      }

      return false;
    } finally {
      busy.value = false;
    }
  }

  return { errors, failure, busy, errorFor, run };
}
