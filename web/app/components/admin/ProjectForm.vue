<script setup lang="ts">
const props = defineProps<{ kind: 'projects' | 'challenges'; id?: string }>();

const project = props.kind === 'projects';
const { show } = useFlash();
const { failure, busy, errorFor, run } = useForm();
const model = reactive({ company: '', titlePl: '', titleEn: '', descriptionPl: '', descriptionEn: '' });
const columns = [{ key: 'name', label: 'Technologia' }];
const technologies = ref<Row[]>([]);
const editor = ref<{ add: () => void }>();
const loaded = ref(!props.id);
const url = `/api/admin/content/${props.kind}`;
const heading = project
  ? props.id ? 'Edytuj projekt' : 'Dodaj projekt'
  : props.id ? 'Edytuj wyzwanie' : 'Dodaj wyzwanie';
const fields = [
  { key: 'titlePl', label: 'Tytuł po polsku', multiline: false, limit: 300 },
  { key: 'titleEn', label: 'Tytuł po angielsku', multiline: false, limit: 300 },
  { key: 'descriptionPl', label: 'Opis po polsku', multiline: true, limit: 4000 },
  { key: 'descriptionEn', label: 'Opis po angielsku', multiline: true, limit: 4000 },
] as const;

onMounted(async () => {
  if (props.id) {
    loaded.value = await run(async () => {
      const { technologies: names, ...item } = await apiGet<typeof model & { technologies?: string }>(`${url}/${props.id}`);
      Object.assign(model, item);
      technologies.value = parseRows(names ?? '', ['name']);
    });
  }
});

async function save() {
  const body = project ? { ...model, technologies: serializeRows(technologies.value, ['name']) } : model;
  if (await run(() => apiSend(props.id ? 'PUT' : 'POST', props.id ? `${url}/${props.id}` : url, body))) {
    show('Zapisano zmiany.', '/admin/projects');
    await navigateTo('/admin/projects');
  }
}
</script>

<template>
  <AdminPage :title="heading" :crumb="id ? 'Edycja' : 'Nowa pozycja'" :failure="failure">
    <form novalidate @submit.prevent="save">
      <div class="admin-card row g-3">
        <div v-if="project" class="col-12">
          <label class="form-label" for="company">Firma</label>
          <input id="company" v-model="model.company" class="form-control" maxlength="200" />
          <span class="text-danger">{{ errorFor('company') }}</span>
        </div>
        <div v-for="field in fields" :key="field.key" class="col-lg-6">
          <label class="form-label" :for="field.key">{{ field.label }}</label>
          <textarea v-if="field.multiline" :id="field.key" v-model="model[field.key]" class="form-control" rows="6" :maxlength="field.limit"></textarea>
          <input v-else :id="field.key" v-model="model[field.key]" class="form-control" :maxlength="field.limit" />
          <span class="text-danger">{{ errorFor(field.key) }}</span>
        </div>
      </div>

      <template v-if="project">
        <header class="admin-head mt-4 mb-3">
          <h3>Technologie</h3>
          <button type="button" class="btn btn-tint" :disabled="!loaded" @click="editor?.add()">
            <AdminIcon name="plus" />
            Dodaj technologię
          </button>
        </header>
        <AdminRowsEditor ref="editor" v-model="technologies" :columns="columns" />
        <span class="text-danger">{{ errorFor('technologies') }}</span>
      </template>

      <div class="admin-footer">
        <button type="submit" class="btn btn-primary" :disabled="busy || !loaded">Zapisz</button>
        <NuxtLink class="btn btn-outline-dark" to="/admin/projects">Anuluj</NuxtLink>
      </div>
    </form>
  </AdminPage>
</template>
