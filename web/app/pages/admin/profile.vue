<script setup lang="ts">
definePageMeta({ middleware: 'admin' });

const route = useRoute();
const { show, clear } = useFlash();
const { failure, busy, errorFor, run } = useForm();
const loaded = ref(false);
const url = '/api/admin/content/profile';

const model = reactive({
  name: '',
  role: '',
  experienceStartDate: '',
  heroBackgroundUrl: '',
  contactEmail: '',
  contactPhone: '',
  aboutBioTemplatePl: '',
  aboutBioTemplateEn: '',
});

const groups = [
  {
    title: 'Dane',
    fields: [
      ['name', 'Imię i nazwisko', 'text'],
      ['role', 'Rola', 'text'],
      ['experienceStartDate', 'Start doświadczenia', 'date'],
      ['heroBackgroundUrl', 'Hero background URL', 'text'],
    ],
  },
  {
    title: 'Kontakt',
    fields: [
      ['contactEmail', 'E-mail', 'email'],
      ['contactPhone', 'Telefon', 'text'],
    ],
  },
] as const;

const bios = [
  ['aboutBioTemplatePl', 'Bio (PL) — użyj {0} jako lata doświadczenia'],
  ['aboutBioTemplateEn', 'Bio (EN) — use {0} for years of experience'],
] as const;

async function load() {
  loaded.value = await run(async () => {
    const profile = await apiGet<typeof model>(url);
    Object.assign(model, profile, { experienceStartDate: profile.experienceStartDate.slice(0, 10) });
  });
}

async function save() {
  clear();
  const body = { ...model, experienceStartDate: model.experienceStartDate || null };
  if (await run(() => apiSend('PUT', url, body))) {
    await load();
    show('Zapisano zmiany.', route.path);
  }
}

onMounted(load);
</script>

<template>
  <AdminPage title="Profil" hint="Dane widoczne na stronie głównej, w „O mnie” i w kontakcie." :failure="failure">
    <form novalidate @submit.prevent="save">
      <section v-for="group in groups" :key="group.title" class="admin-card mb-3">
        <h3>{{ group.title }}</h3>
        <div class="row g-3">
          <div v-for="[field, label, type] in group.fields" :key="field" class="col-md-6">
            <label class="form-label" :for="field">{{ label }}</label>
            <input :id="field" v-model="model[field]" class="form-control" :type="type" />
            <span class="text-danger">{{ errorFor(field) }}</span>
          </div>
        </div>
      </section>

      <section class="admin-card">
        <h3>Bio</h3>
        <div class="row g-3">
          <div v-for="[field, label] in bios" :key="field" class="col-12">
            <label class="form-label" :for="field">{{ label }}</label>
            <textarea :id="field" v-model="model[field]" class="form-control" rows="4" maxlength="4000"></textarea>
            <span class="text-danger">{{ errorFor(field) }}</span>
          </div>
        </div>
      </section>

      <div class="admin-footer">
        <button type="submit" class="btn btn-primary" :disabled="busy || !loaded">Zapisz</button>
      </div>
    </form>
  </AdminPage>
</template>
