<script setup lang="ts">
const props = defineProps<{ list: 'technologies' | 'social-links' | 'hobbies'; title: string; hint: string }>();

const route = useRoute();
const { show, clear } = useFlash();
const { failure, busy, errorFor, run } = useForm();
const items = ref('');
const loaded = ref(false);
const url = `/api/admin/content/${props.list}`;

async function load() {
  loaded.value = await run(async () => {
    items.value = (await apiGet<{ items: string }>(url)).items;
  });
}

async function save() {
  clear();
  if (await run(() => apiSend('PUT', url, { items: items.value }))) {
    await load();
    show('Zapisano zmiany.', route.path);
  }
}

onMounted(load);
</script>

<template>
  <AdminPage :title="title" :hint="hint" :failure="failure">
    <template #actions>
      <NuxtLink class="btn btn-outline-dark btn-sm" to="/admin">Powrót</NuxtLink>
    </template>

    <form class="mt-4" @submit.prevent="save">
      <div class="mb-3">
        <textarea v-model="items" class="form-control" rows="14" spellcheck="false" :aria-label="title"></textarea>
        <span class="text-danger">{{ errorFor('items') }}</span>
      </div>
      <div class="d-flex gap-2">
        <button type="submit" class="btn btn-secondary" :disabled="busy || !loaded">Zapisz</button>
        <NuxtLink class="btn btn-outline-dark" to="/admin">Anuluj</NuxtLink>
      </div>
    </form>
  </AdminPage>
</template>
