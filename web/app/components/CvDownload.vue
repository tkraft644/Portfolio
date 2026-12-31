<script setup lang="ts">
defineOptions({ inheritAttrs: false });

const { t, lang } = useLang();
const versions = computed(() => cvVersions(lang.value));
const preferred = computed(() => versions.value[0]!);
const titleId = useId();
const dialog = ref<HTMLDialogElement>();

const open = () => dialog.value?.showModal();
const close = () => dialog.value?.close();
</script>

<template>
  <a v-bind="$attrs" :href="preferred.href" :download="preferred.fileName" aria-haspopup="dialog" @click.prevent="open">
    <slot />
  </a>

  <dialog ref="dialog" class="site-dialog" :aria-labelledby="titleId" @click.self="close">
    <div class="site-dialog-body">
      <h2 :id="titleId">{{ t('Cv.Choose') }}</h2>
      <a
        v-for="version in versions"
        :key="version.lang"
        class="btn"
        :class="version.lang === lang ? 'btn-primary' : 'btn-outline-dark'"
        :href="version.href"
        :download="version.fileName"
        :lang="version.lang"
        @click="close"
      >{{ version.label }}</a>
      <button type="button" class="btn btn-link" @click="close">{{ t('Cv.Cancel') }}</button>
    </div>
  </dialog>
</template>
