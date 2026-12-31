<script setup lang="ts">
const props = defineProps<{ score: number; name: string }>();
const emit = defineEmits<{ saved: [name: string]; close: [] }>();

const { t } = useLang();
const dialog = ref<HTMLDialogElement>();
const player = ref(props.name);
const problem = ref<'Fun.RecordModalValidation' | 'Fun.RecordModalSaveError' | null>(null);
const saving = ref(false);

async function save() {
  const value = player.value.replace(/\s+/g, ' ').trim();
  if (value.length < 2) {
    problem.value = 'Fun.RecordModalValidation';
    return;
  }

  problem.value = null;
  saving.value = true;
  try {
    await apiSend('POST', '/api/fun/leaderboard', { playerName: value, score: props.score });
    emit('saved', value);
  } catch {
    problem.value = 'Fun.RecordModalSaveError';
  } finally {
    saving.value = false;
  }
}

onMounted(() => dialog.value?.showModal());
</script>

<template>
  <dialog ref="dialog" class="site-dialog" aria-labelledby="record-title" @cancel.prevent="emit('close')">
    <form class="site-dialog-body" novalidate @submit.prevent="save">
      <h2 id="record-title">{{ t('Fun.RecordModalTitle') }}</h2>
      <p class="mb-0">{{ t('Fun.RecordModalPrompt', score) }}</p>
      <label class="visually-hidden" for="player-name">{{ t('Fun.RecordModalNameLabel') }}</label>
      <input id="player-name" v-model="player" class="form-control" :class="{ 'is-invalid': problem }" maxlength="80" autocomplete="nickname" :placeholder="t('Fun.RecordModalNameLabel')" autofocus @input="problem = null" />
      <span v-if="problem" class="text-danger" role="alert">{{ t(problem) }}</span>
      <button type="submit" class="btn btn-primary" :disabled="saving">{{ t(saving ? 'Fun.RecordModalSaving' : 'Fun.RecordModalSave') }}</button>
      <button type="button" class="btn btn-link" @click="emit('close')">{{ t('Fun.RecordModalCancel') }}</button>
    </form>
  </dialog>
</template>
