<script setup lang="ts">
const props = defineProps<{ id?: string }>();

const { show } = useFlash();
const { failure, busy, errorFor, run } = useForm();
const model = reactive({ company: '', position: '', from: new Date().toLocaleDateString('sv-SE'), to: '' });
const columns = [
  { key: 'pl', label: 'Po polsku', multiline: true },
  { key: 'en', label: 'Po angielsku', multiline: true },
];
const keys = columns.map((column) => column.key);
const responsibilities = ref<Row[]>([]);
const problem = ref('');
const editor = ref<{ add: () => void }>();
const loaded = ref(!props.id);
const url = '/api/admin/content/experience';

onMounted(async () => {
  if (props.id) {
    loaded.value = await run(async () => {
      const item = await apiGet<typeof model & { to: string | null; responsibilities: string }>(`${url}/${props.id}`);
      Object.assign(model, {
        company: item.company,
        position: item.position,
        from: item.from.slice(0, 10),
        to: item.to?.slice(0, 10) ?? '',
      });
      responsibilities.value = parseRows(item.responsibilities, keys);
    });
  }
});

async function save() {
  problem.value = rowsProblem(responsibilities.value, columns, ['pl']);
  if (problem.value) {
    return;
  }

  const body = { ...model, from: model.from || null, to: model.to || null, responsibilities: serializeRows(responsibilities.value, keys) };
  if (await run(() => apiSend(props.id ? 'PUT' : 'POST', props.id ? `${url}/${props.id}` : url, body))) {
    show('Zapisano zmiany.', '/admin/experience');
    await navigateTo('/admin/experience');
  }
}
</script>

<template>
  <AdminPage :title="id ? 'Edytuj doświadczenie' : 'Dodaj doświadczenie'" :crumb="id ? 'Edycja' : 'Nowa pozycja'" hint="Pusta data końcowa oznacza obecną pracę." :failure="failure || problem">
    <form novalidate @submit.prevent="save">
      <div class="admin-card row g-3">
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
      </div>

      <header class="admin-head mt-4 mb-3">
        <h3>Odpowiedzialności</h3>
        <button type="button" class="btn btn-tint" :disabled="!loaded" @click="editor?.add()">
          <AdminIcon name="plus" />
          Dodaj punkt
        </button>
      </header>
      <AdminRowsEditor ref="editor" v-model="responsibilities" :columns="columns" />
      <span class="text-danger">{{ errorFor('responsibilities') }}</span>

      <div class="admin-footer">
        <button type="submit" class="btn btn-primary" :disabled="busy || !loaded">Zapisz</button>
        <NuxtLink class="btn btn-outline-dark" to="/admin/experience">Anuluj</NuxtLink>
      </div>
    </form>
  </AdminPage>
</template>
