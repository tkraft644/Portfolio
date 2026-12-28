<script setup lang="ts">
const props = defineProps<{ id?: string }>();

const { show } = useFlash();
const { failure, busy, errorFor, run } = useForm();
const model = reactive({ company: '', position: '', from: new Date().toLocaleDateString('sv-SE'), to: '', responsibilities: '' });
const loaded = ref(!props.id);
const url = '/api/admin/content/experience';

onMounted(async () => {
  if (props.id) {
    loaded.value = await run(async () => {
      const item = await apiGet<typeof model & { to: string | null }>(`${url}/${props.id}`);
      Object.assign(model, {
        company: item.company,
        position: item.position,
        from: item.from.slice(0, 10),
        to: item.to?.slice(0, 10) ?? '',
        responsibilities: item.responsibilities,
      });
    });
  }
});

async function save() {
  const body = { ...model, from: model.from || null, to: model.to || null };
  if (await run(() => apiSend(props.id ? 'PUT' : 'POST', props.id ? `${url}/${props.id}` : url, body))) {
    show('Zapisano zmiany.', '/admin/experience');
    await navigateTo('/admin/experience');
  }
}
</script>

<template>
  <AdminPage :title="id ? 'Edytuj doświadczenie' : 'Dodaj doświadczenie'" hint="Odpowiedzialności wpisuj w formacie: PL | EN (jedna linia = jedna pozycja)." :failure="failure">
    <template #actions>
      <NuxtLink class="btn btn-outline-dark btn-sm" to="/admin/experience">Powrót</NuxtLink>
    </template>

    <form class="mt-4" novalidate @submit.prevent="save">
      <div class="row g-3">
        <div class="col-md-6">
          <label class="form-label" for="company">Firma</label>
          <input id="company" v-model="model.company" class="form-control" maxlength="200" />
          <span class="text-danger">{{ errorFor('company') }}</span>
        </div>
        <div class="col-md-6">
          <label class="form-label" for="position">Stanowisko</label>
          <input id="position" v-model="model.position" class="form-control" maxlength="200" />
          <span class="text-danger">{{ errorFor('position') }}</span>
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
        <div class="col-12">
          <label class="form-label" for="responsibilities">Odpowiedzialności</label>
          <textarea id="responsibilities" v-model="model.responsibilities" class="form-control" rows="10" spellcheck="false"></textarea>
          <span class="text-danger">{{ errorFor('responsibilities') }}</span>
        </div>
      </div>
      <div class="mt-4 d-flex gap-2">
        <button type="submit" class="btn btn-secondary" :disabled="busy || !loaded">Zapisz</button>
        <NuxtLink class="btn btn-outline-dark" to="/admin/experience">Anuluj</NuxtLink>
      </div>
    </form>
  </AdminPage>
</template>
