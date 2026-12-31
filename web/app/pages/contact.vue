<script setup lang="ts">
import type { MessageKey } from '~/utils/messages';

interface Contact {
  info: { email: string; phone: string; socialLinks: { name: string; url: string }[] };
  cvEmailEnabled: boolean;
}

const { t, lang } = useLang();
const contact = await useContent<Contact>('contact');

const email = ref('');
const failure = ref<MessageKey | null>(null);
const sent = ref(false);
const sending = ref(false);

function failureFor(status: number): MessageKey {
  const known: Record<number, MessageKey> = {
    400: 'Validation.EmailInvalid',
    409: 'Contact.CvEmailDisabled',
    429: 'Contact.TooMany',
  };
  return known[status] ?? 'Contact.CvSendError';
}

async function send() {
  sent.value = false;
  failure.value = null;

  const value = email.value.trim();
  if (!value) {
    failure.value = 'Validation.EmailRequired';
    return;
  }

  if (!/^[^\s@]+@[^\s@]+$/.test(value)) {
    failure.value = 'Validation.EmailInvalid';
    return;
  }

  sending.value = true;
  try {
    await apiSend('POST', `/api/portfolio/contact/cv?culture=${lang.value}&ui-culture=${lang.value}`, { email: value });
    sent.value = true;
    email.value = '';
  } catch (error) {
    failure.value = failureFor(error instanceof ApiError ? error.status : 0);
  } finally {
    sending.value = false;
  }
}

useHead({ title: () => t('Contact.Title') });
useSeoMeta({ description: () => t('Contact.Description'), ogDescription: () => t('Contact.Description') });
</script>

<template>
  <div class="page-bg">
    <div v-if="contact" class="container py-5 container-max-700">
      <h1 class="page-title">{{ t('Contact.Heading') }}</h1>

      <div class="vs-panel">
        <div class="contact-grid">
          <div>
            <p class="contact-label">{{ t('Contact.EmailIntro') }}</p>
            <p class="contact-value">{{ contact.info.email }}</p>
            <ContactTrigger class="btn btn-primary btn-sm">{{ t('Contact.SendEmail') }}</ContactTrigger>
          </div>

          <div>
            <p class="contact-label">{{ t('Contact.PhoneIntro') }}</p>
            <p class="contact-value mb-0">{{ contact.info.phone }}</p>
          </div>

          <div>
            <p class="contact-label mb-2">{{ t('Contact.SocialIntro') }}</p>
            <div class="d-flex flex-wrap gap-2">
              <a v-for="link in contact.info.socialLinks" :key="link.url" class="btn btn-outline-dark btn-sm" :href="link.url" target="_blank" rel="noopener noreferrer">{{ link.name }}</a>
            </div>
          </div>

          <div>
            <p class="contact-label mb-2">{{ t('Contact.DownloadCvHeading') }}</p>
            <CvDownload class="btn btn-outline-dark btn-sm">{{ t('Contact.DownloadCvButton') }}</CvDownload>
          </div>
        </div>

        <template v-if="contact.cvEmailEnabled">
          <hr class="my-4" />

          <h2 class="h5 mb-3">{{ t('Contact.EmailCvHeading') }}</h2>

          <div v-if="sent" class="alert alert-success" role="status">{{ t('Contact.CvSentSuccess') }}</div>
          <div v-if="failure" class="alert alert-danger" role="alert">
            <div>{{ t('Contact.ValidationError') }}</div>
            <div>{{ t(failure) }}</div>
          </div>

          <form novalidate @submit.prevent="send">
            <div class="mb-3">
              <label for="cv-email" class="form-label">{{ t('Contact.EmailLabel') }}</label>
              <input id="cv-email" v-model="email" class="form-control" type="email" autocomplete="email" />
            </div>
            <button type="submit" class="btn btn-outline-dark" :disabled="sending">{{ t('Contact.EmailCvButton') }}</button>
          </form>
        </template>
      </div>
    </div>
  </div>
</template>
