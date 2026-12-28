<script setup lang="ts">
const props = defineProps<{ id?: string }>();

const { show } = useFlash();
const { failure, busy, errorFor, run } = useForm();
const model = reactive({ schoolPl: '', schoolEn: '', from: new Date().toLocaleDateString('sv-SE'), to: '' });
const loaded = ref(!props.id);
const url = '/api/admin/content/education';

onMounted(async () => {
  if (props.id) {
    loaded.value = await run(async () => {
      const item = await apiGet<typeof model & { to: string | null }>(`${url}/${props.id}`);
      Object.assign(model, { schoolPl: item.schoolPl, schoolEn: item.schoolEn, from: item.from.slice(0, 10), to: item.to?.slice(0, 10) ?? '' });
    });
  }
});

async function save() {
  const body = { ...model, from: model.from || null, to: model.to || null };
  if (await run(() => apiSend(props.id ? 'PUT' : 'POST', props.id ? `${url}/${props.id}` : url, body))) {
    show('Zapisano zmiany.', '/admin/education');
    await navigateTo('/admin/education');
  }
}
</script>

<template>
  <AdminPage :title="id ? 'Edytuj edukację' : 'Dodaj edukację'" hint="Uzupełnij pola w PL i EN oraz zakres dat." :failure="failure">
    <template #actions>
      <NuxtLink class="btn btn-outline-dark btn-sm" to="/admin/education">Powrót</NuxtLink>
    </template>

    <form class="mt-4" novalidate @submit.prevent="save">
      <div class="row g-3">
        <div class="col-md-6">
          <label class="form-label" for="school-pl">Uczelnia (PL)</label>
          <input id="school-pl" v-model="model.schoolPl" class="form-control" maxlength="300" />
          <span class="text-danger">{{ errorFor('schoolPl') }}</span>
        </div>
        <div class="col-md-6">
          <label class="form-label" for="school-en">University (EN)</label>
          <input id="school-en" v-model="model.schoolEn" class="form-control" maxlength="300" />
          <span class="text-danger">{{ errorFor('schoolEn') }}</span>
        </div>
        <div class="col-md-6">
          <label class="form-label" for="from">Od</label>
          <input id="from" v-model="model.from" class="form-control" type="date" />
          <span class="text-danger">{{ errorFor('from') }}</span>
        </div>
        <div class="col-md-6">
          <label class="form-label" for="to">Do (opcjonalnie)</label>
          <input id="to" v-model="model.to" class="form-control" type="date" />
          <span class="text-danger">{{ errorFor('to') }}</span>
        </div>
      </div>
      <div class="mt-4 d-flex gap-2">
        <button type="submit" class="btn btn-secondary" :disabled="busy || !loaded">Zapisz</button>
        <NuxtLink class="btn btn-outline-dark" to="/admin/education">Anuluj</NuxtLink>
      </div>
    </form>
  </AdminPage>
</template>
