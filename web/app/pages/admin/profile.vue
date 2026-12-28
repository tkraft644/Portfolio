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

const fields = [
  ['name', 'Imię i nazwisko', 'text'],
  ['role', 'Rola', 'text'],
  ['experienceStartDate', 'Start doświadczenia', 'date'],
  ['heroBackgroundUrl', 'Hero background URL', 'text'],
  ['contactEmail', 'E-mail', 'email'],
  ['contactPhone', 'Telefon', 'text'],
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
  <AdminPage title="Profil" hint="Edycja głównych danych w bazie." :failure="failure">
    <template #actions>
      <NuxtLink class="btn btn-outline-dark btn-sm" to="/admin">Powrót</NuxtLink>
    </template>

    <form class="mt-4" novalidate @submit.prevent="save">
      <div class="row g-3">
        <div v-for="[field, label, type] in fields" :key="field" class="col-md-6">
          <label class="form-label" :for="field">{{ label }}</label>
          <input :id="field" v-model="model[field]" class="form-control" :type="type" />
          <span class="text-danger">{{ errorFor(field) }}</span>
        </div>
        <div v-for="[field, label] in bios" :key="field" class="col-12">
          <label class="form-label" :for="field">{{ label }}</label>
          <textarea :id="field" v-model="model[field]" class="form-control" rows="4" maxlength="4000"></textarea>
          <span class="text-danger">{{ errorFor(field) }}</span>
        </div>
      </div>
      <div class="mt-4 d-flex gap-2">
        <button type="submit" class="btn btn-secondary" :disabled="busy || !loaded">Zapisz</button>
        <NuxtLink class="btn btn-outline-dark" to="/admin">Anuluj</NuxtLink>
      </div>
    </form>
  </AdminPage>
</template>
