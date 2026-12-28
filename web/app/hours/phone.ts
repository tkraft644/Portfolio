import { onBeforeUnmount, ref } from 'vue';

export function usePhone() {
  const media = window.matchMedia('(max-width: 575.98px)');
  const phone = ref(media.matches);
  const update = () => (phone.value = media.matches);

  media.addEventListener('change', update);
  onBeforeUnmount(() => media.removeEventListener('change', update));

  return phone;
}
