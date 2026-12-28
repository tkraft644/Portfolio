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

const mailLink = computed(
  () => `mailto:${contact.value?.info.email}?subject=${encodeURIComponent(t('Contact.MailSubject'))}`,
);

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
    <div v-if="contact" class="container py-5 container-max-1000">
      <h1 class="page-title">{{ t('Contact.Heading') }}</h1>

      <div class="row g-4">
        <div class="col-lg-6">
          <div class="vs-panel h-100">
            <p class="contact-label">{{ t('Contact.EmailIntro') }}</p>
            <p class="contact-value">{{ contact.info.email }}</p>
            <a class="btn btn-primary btn-sm" :href="mailLink">{{ t('Contact.SendEmail') }}</a>

            <p class="contact-label mt-4">{{ t('Contact.PhoneIntro') }}</p>
            <p class="contact-value">{{ contact.info.phone }}</p>

            <p class="contact-label mt-4">{{ t('Contact.SocialIntro') }}</p>
            <div class="d-flex flex-wrap gap-2">
              <a v-for="link in contact.info.socialLinks" :key="link.url" class="btn btn-outline-dark btn-sm" :href="link.url" target="_blank" rel="noopener noreferrer">{{ link.name }}</a>
            </div>
          </div>
        </div>

        <div class="col-lg-6">
          <div class="vs-panel h-100">
            <h2 class="h5 mb-3">{{ t('Contact.DownloadCvHeading') }}</h2>
            <a class="btn btn-primary" href="/files/TomaszKraftCV.pdf" download="TomaszKraftCV.pdf">{{ t('Contact.DownloadCvButton') }}</a>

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
    </div>
  </div>
</template>
