<script setup lang="ts">
definePageMeta({ middleware: 'admin' });

interface Item {
  id: number;
  company: string;
  position: string;
  responsibilitiesCount: number;
  from: string;
  to: string | null;
}

const route = useRoute();
const { show, clear } = useFlash();
const { failure, run } = useForm();
const items = ref<Item[] | null>(null);
const sorted = computed(() => [...(items.value ?? [])].sort((a, b) => b.from.localeCompare(a.from)));
const url = '/api/admin/content/experience';

const load = () =>
  run(async () => {
    items.value = await apiGet<Item[]>(url);
  });

async function remove(item: Item) {
  if (!confirm(`Usunąć pozycję „${item.company}”?`)) {
    return;
  }

  clear();
  if (await run(() => apiSend('DELETE', `${url}/${item.id}`))) {
    await load();
    show('Usunięto pozycję.', route.path);
  }
}

onMounted(load);
</script>

<template>
  <AdminPage title="Doświadczenie" hint="Sekcja „Doświadczenie” na stronie „O mnie”. Kolejność wynika z dat, najnowsze na górze." :failure="failure">
    <template #actions>
      <NuxtLink class="btn btn-tint" to="/admin/experience/new">
        <AdminIcon name="plus" />
        Dodaj doświadczenie
      </NuxtLink>
    </template>

    <div class="admin-table">
      <div class="admin-row admin-row-head admin-row-list">
        <span>Stanowisko</span>
        <span class="admin-period">Okres</span>
        <span></span>
      </div>

      <div v-if="items && !items.length" class="admin-empty">Brak pozycji doświadczenia.</div>

      <div v-for="item in sorted" :key="item.id" class="admin-row admin-row-list">
        <span>
          <span class="admin-name">{{ item.position }}</span>
          <span v-if="!item.to" class="admin-badge">obecna praca</span>
          <span class="admin-sub">{{ item.company }} · punktów: {{ item.responsibilitiesCount }}</span>
        </span>
        <span class="admin-period">{{ period(item.from, item.to) }}</span>
        <span class="admin-actions">
          <NuxtLink class="row-action" :to="`/admin/experience/edit/${item.id}`" :aria-label="`Edytuj ${item.company}`" title="Edytuj">
            <AdminIcon name="edit" />
          </NuxtLink>
          <button type="button" class="row-action danger" :aria-label="`Usuń ${item.company}`" title="Usuń" @click="remove(item)">
            <AdminIcon name="trash" />
          </button>
        </span>
      </div>
    </div>
  </AdminPage>
</template>
