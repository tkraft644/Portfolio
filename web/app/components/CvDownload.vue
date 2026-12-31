<script setup lang="ts">
defineOptions({ inheritAttrs: false });

const { t, lang } = useLang();
const versions = computed(() => cvVersions(lang.value));
const preferred = computed(() => versions.value[0]!);
const titleId = useId();
const dialog = ref<HTMLDialogElement>();
const body = ref<HTMLElement>();
let trigger: HTMLElement | null = null;
const { closing, show, close, closed } = useMorphDialog(dialog, body, () => trigger);

const { $track } = useNuxtApp();

function picked() {
  $track('cv');
  void close();
}

function open(event: MouseEvent) {
  trigger = event.currentTarget as HTMLElement;
  void show();
}
</script>

<template>
  <a v-bind="$attrs" :href="preferred.href" :download="preferred.fileName" aria-haspopup="dialog" @click.prevent="open">
    <slot />
  </a>

  <dialog ref="dialog" class="site-dialog morph-dialog" :class="{ closing }" :aria-labelledby="titleId" @cancel.prevent="close" @close="closed" @click.self="close">
    <div ref="body" class="site-dialog-body">
      <h2 :id="titleId">{{ t('Cv.Choose') }}</h2>
      <a
        v-for="version in versions"
        :key="version.lang"
        class="btn"
        :class="version.lang === lang ? 'btn-primary' : 'btn-outline-dark'"
        :href="version.href"
        :download="version.fileName"
        :lang="version.lang"
        @click="picked"
      >{{ version.label }}</a>
      <button type="button" class="btn btn-link" @click="close">{{ t('Cv.Cancel') }}</button>
    </div>
  </dialog>
</template>
