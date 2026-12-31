<script setup lang="ts">
import { contactProblem, type ContactField } from '~/utils/contact';
import type { MessageKey } from '~/utils/messages';

const { t, lang } = useLang();
const { open, origin } = useContactForm();
const { $track } = useNuxtApp();

const dialog = ref<HTMLDialogElement>();
const body = ref<HTMLElement>();
const { closing, show, close, closed } = useMorphDialog(dialog, body, origin);
const values = reactive({ name: '', email: '', message: '' });
const website = ref('');
const invalid = ref<ContactField | null>(null);
const failure = ref<MessageKey | null>(null);
const sending = ref(false);
const sent = ref(false);

const problems = { name: 'ContactForm.NameInvalid', email: 'Validation.EmailInvalid', message: 'ContactForm.MessageInvalid' } as const;

watch(open, async (value) => {
  if (value) {
    sent.value = false;
    failure.value = null;
    invalid.value = null;
    await show();
  }
});

function dismissed() {
  closed();
  open.value = false;
}

async function send() {
  failure.value = null;
  invalid.value = contactProblem(values);
  if (invalid.value) {
    failure.value = problems[invalid.value];
    return;
  }

  sending.value = true;
  try {
    await apiSend('POST', `/api/portfolio/contact/message?culture=${lang.value}&ui-culture=${lang.value}`, {
      name: values.name.trim(),
      email: values.email.trim(),
      message: values.message.trim(),
      website: website.value,
    });
    sent.value = true;
    $track('message');
    values.message = '';
  } catch (error) {
    failure.value = error instanceof ApiError && error.status === 429 ? 'Contact.TooMany' : 'ContactForm.SendError';
  } finally {
    sending.value = false;
  }
}

function edit() {
  invalid.value = null;
  failure.value = null;
}
</script>

<template>
  <dialog ref="dialog" class="site-dialog morph-dialog contact-dialog" :class="{ closing }" aria-labelledby="contact-form-title" @cancel.prevent="close" @close="dismissed" @mousedown.self="close">
    <div ref="body" class="site-dialog-body">
      <h2 id="contact-form-title">{{ t('ContactForm.Title') }}</h2>

      <template v-if="sent">
        <p class="text-success mb-0" role="status">{{ t('ContactForm.Sent') }}</p>
        <button type="button" class="btn btn-primary" @click="close">{{ t('ContactForm.Close') }}</button>
      </template>

      <form v-else class="contact-form" novalidate @submit.prevent="send" @input="edit">
        <label class="form-label" for="contact-name">{{ t('ContactForm.Name') }}</label>
        <input id="contact-name" v-model="values.name" class="form-control" :class="{ 'is-invalid': invalid === 'name' }" maxlength="80" autocomplete="name" />

        <label class="form-label" for="contact-email">{{ t('Contact.EmailLabel') }}</label>
        <input id="contact-email" v-model="values.email" class="form-control" :class="{ 'is-invalid': invalid === 'email' }" type="email" maxlength="254" autocomplete="email" />

        <label class="form-label" for="contact-message">{{ t('ContactForm.Message') }}</label>
        <textarea id="contact-message" v-model="values.message" class="form-control" :class="{ 'is-invalid': invalid === 'message' }" rows="5" maxlength="4000"></textarea>

        <input v-model="website" class="contact-trap" name="website" tabindex="-1" autocomplete="off" aria-hidden="true" />

        <p v-if="failure" class="text-danger mb-0" role="alert">{{ t(failure) }}</p>
        <p class="contact-note">{{ t('ContactForm.Note') }}</p>

        <button type="submit" class="btn btn-primary" :disabled="sending">{{ t(sending ? 'ContactForm.Sending' : 'ContactForm.Send') }}</button>
        <button type="button" class="btn btn-link" @click="close">{{ t('ContactForm.Cancel') }}</button>
      </form>
    </div>
  </dialog>
</template>
