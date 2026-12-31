import type { Ref } from 'vue';
import { morphFrom, reducedMotion, solidColor } from '~/utils/morph';

export function useMorphDialog(dialog: Ref<HTMLDialogElement | undefined>, body: Ref<HTMLElement | undefined>, origin: () => HTMLElement | null) {
  const closing = ref(false);
  let hidden: HTMLElement | null = null;

  function frames() {
    const element = dialog.value!;
    const from = origin();
    if (!from?.isConnected || reducedMotion()) {
      return null;
    }

    const button = getComputedStyle(from);
    const panel = getComputedStyle(element);
    const color = solidColor(button.backgroundColor, panel.getPropertyValue('--accent').trim());
    return {
      from,
      keyframes: [
        { ...morphFrom(from.getBoundingClientRect(), element.getBoundingClientRect(), button.borderTopLeftRadius), backgroundColor: color },
        { transform: 'none', borderRadius: panel.borderTopLeftRadius, backgroundColor: panel.backgroundColor },
      ],
    };
  }

  function stopAnimations() {
    dialog.value?.getAnimations({ subtree: true }).forEach((animation) => animation.cancel());
  }

  function reveal() {
    hidden?.style.removeProperty('visibility');
    hidden = null;
  }

  async function show() {
    const element = dialog.value;
    if (!element || element.open) {
      return;
    }

    element.showModal();
    await nextTick();

    const morph = frames();
    if (morph) {
      const duration = 440;
      hidden = morph.from;
      hidden.style.visibility = 'hidden';
      element.animate(morph.keyframes, { duration, easing: 'cubic-bezier(0.3, 1.25, 0.5, 1)' });
      body.value?.animate([{ opacity: 0 }, { opacity: 0, offset: 0.3 }, { opacity: 1 }], { duration });
    }
  }

  async function close() {
    const element = dialog.value;
    if (!element?.open || closing.value) {
      return;
    }

    stopAnimations();
    const morph = frames();
    if (morph) {
      const timing = { duration: 300, easing: 'cubic-bezier(0.4, 0, 0.2, 1)', fill: 'forwards' } as const;
      closing.value = true;
      body.value?.animate([{ opacity: 1 }, { opacity: 0, offset: 0.4 }, { opacity: 0 }], timing);
      await element.animate(morph.keyframes.reverse(), timing).finished.catch(() => {});
    }

    reveal();
    element.close();
  }

  function closed() {
    stopAnimations();
    reveal();
    closing.value = false;
  }

  onBeforeUnmount(reveal);

  return { closing, show, close, closed };
}
