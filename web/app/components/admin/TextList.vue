<script setup lang="ts">
const props = defineProps<{
  list: 'technologies' | 'social-links' | 'hobbies';
  title: string;
  hint: string;
  addLabel: string;
  columns: { key: string; label: string; placeholder?: string }[];
  required: string[];
  badgeLabel?: string;
  badge?: (row: Row) => string;
}>();

const route = useRoute();
const { show, clear } = useFlash();
const { failure, busy, errorFor, run } = useForm();
const rows = ref<Row[]>([]);
const saved = ref('');
const problem = ref('');
const loaded = ref(false);
const editor = ref<{ add: () => void }>();
const url = `/api/admin/content/${props.list}`;
const keys = props.columns.map((column) => column.key);
const dirty = computed(() => loaded.value && serializeRows(rows.value, keys) !== saved.value);

async function load() {
  loaded.value = await run(async () => {
    rows.value = parseRows((await apiGet<{ items: string }>(url)).items, keys);
    saved.value = serializeRows(rows.value, keys);
  });
}

async function discard() {
  problem.value = '';
  clear();
  await load();
}

async function save() {
  clear();
  problem.value = rowsProblem(rows.value, props.columns, props.required);
  if (problem.value) {
    return;
  }

  if (await run(() => apiSend('PUT', url, { items: serializeRows(rows.value, keys) }))) {
    await load();
    show('Zapisano zmiany.', route.path);
  }
}

onMounted(load);
</script>

<template>
  <AdminPage :title="title" :hint="hint" :failure="failure || problem || errorFor('items')">
    <template #actions>
      <button type="button" class="btn btn-tint" :disabled="!loaded" @click="editor?.add()">
        <AdminIcon name="plus" />
        {{ addLabel }}
      </button>
    </template>

    <form novalidate @submit.prevent="save">
      <AdminRowsEditor ref="editor" v-model="rows" :columns="columns" :badge-label="badgeLabel" :badge="badge" />
      <div class="admin-footer">
        <button type="submit" class="btn btn-primary" :disabled="busy || !dirty">Zapisz</button>
        <button type="button" class="btn btn-outline-dark" :disabled="busy || !dirty" @click="discard">Odrzuć zmiany</button>
        <span v-if="dirty" class="admin-hint mb-0">Masz niezapisane zmiany.</span>
      </div>
    </form>
  </AdminPage>
</template>
