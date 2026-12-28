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
const url = '/api/admin/content/experience';
const day = (value: string | null) => value?.slice(0, 10) ?? '—';

const load = () =>
  run(async () => {
    items.value = await apiGet<Item[]>(url);
  });

async function remove(item: Item) {
  if (!confirm('Usunąć tę pozycję?')) {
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
  <AdminPage title="Doświadczenie" hint="Zarządzanie sekcją „Doświadczenie” na stronie „O mnie”." :failure="failure">
    <template #actions>
      <NuxtLink class="btn btn-outline-dark btn-sm" to="/admin">Powrót</NuxtLink>
      <NuxtLink class="btn btn-secondary btn-sm" to="/admin/experience/new">Dodaj</NuxtLink>
    </template>

    <div class="table-responsive mt-4">
      <table class="table table-sm align-middle mb-0">
        <thead>
          <tr>
            <th scope="col">Firma</th>
            <th scope="col">Stanowisko</th>
            <th scope="col">Od</th>
            <th scope="col">Do</th>
            <th scope="col">Odp.</th>
            <th scope="col" class="text-end">Akcje</th>
          </tr>
        </thead>
        <tbody>
          <tr v-if="items && !items.length">
            <td colspan="6" class="text-muted py-4">Brak pozycji doświadczenia.</td>
          </tr>
          <tr v-for="item in items ?? []" :key="item.id">
            <td class="fw-semibold">{{ item.company }}</td>
            <td>{{ item.position }}</td>
            <td>{{ day(item.from) }}</td>
            <td>{{ day(item.to) }}</td>
            <td><span class="badge bg-secondary">{{ item.responsibilitiesCount }}</span></td>
            <td class="text-end">
              <div class="d-inline-flex gap-2">
                <NuxtLink class="btn btn-outline-dark btn-sm" :to="`/admin/experience/edit/${item.id}`">Edytuj</NuxtLink>
                <button type="button" class="btn btn-outline-dark btn-sm" @click="remove(item)">Usuń</button>
              </div>
            </td>
          </tr>
        </tbody>
      </table>
    </div>
  </AdminPage>
</template>
