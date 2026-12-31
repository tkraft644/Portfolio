<script setup lang="ts">
definePageMeta({ middleware: 'admin' });

type Kind = 'projects' | 'challenges';

interface Item {
  id: number;
  title: string;
  company: string | null;
  technologiesCount: number;
}

const lists = [
  { kind: 'projects', title: 'Projekty', addLabel: 'Dodaj projekt', base: '/admin/projects', empty: 'Brak projektów.' },
  { kind: 'challenges', title: 'Wyzwania', addLabel: 'Dodaj wyzwanie', base: '/admin/projects/challenges', empty: 'Brak wyzwań.' },
] as const;

const route = useRoute();
const { show, clear } = useFlash();
const { failure, busy, errorFor, run } = useForm();
const items = reactive<Record<Kind, Item[] | null>>({ projects: null, challenges: null });
const url = (kind: Kind) => `/api/admin/content/${kind}`;

const load = () =>
  run(async () => {
    [items.projects, items.challenges] = await Promise.all([apiGet<Item[]>(url('projects')), apiGet<Item[]>(url('challenges'))]);
  });

async function change(request: () => Promise<unknown>, message: string) {
  clear();
  if (await run(request)) {
    await load();
    show(message, route.path);
  }
}

function move(kind: Kind, index: number, step: number) {
  const ids = items[kind]!.map((item) => item.id);
  ids.splice(index + step, 0, ...ids.splice(index, 1));
  return change(() => apiSend('PUT', `${url(kind)}/order`, { ids }), 'Zmieniono kolejność.');
}

async function remove(kind: Kind, item: Item) {
  if (confirm(`Usunąć „${item.title}”?`)) {
    await change(() => apiSend('DELETE', `${url(kind)}/${item.id}`), 'Usunięto pozycję.');
  }
}

onMounted(load);
</script>

<template>
  <AdminPage title="Projekty i wyzwania" hint="Strona „Projekty”. Kolejność ustawiasz strzałkami." :failure="failure || errorFor('ids')">
    <section v-for="list in lists" :key="list.kind" class="mb-4">
      <header class="admin-head mb-3">
        <h3>{{ list.title }}</h3>
        <NuxtLink class="btn btn-tint" :to="`${list.base}/new`">
          <AdminIcon name="plus" />
          {{ list.addLabel }}
        </NuxtLink>
      </header>

      <div class="admin-table">
        <div v-if="items[list.kind] && !items[list.kind]!.length" class="admin-empty">{{ list.empty }}</div>

        <div v-for="(item, index) in items[list.kind] ?? []" :key="item.id" class="admin-row admin-row-sort">
          <span class="admin-order">
            <button type="button" class="row-action" :disabled="busy || index === 0" :aria-label="`Przesuń wyżej: ${item.title}`" @click="move(list.kind, index, -1)">
              <AdminIcon name="up" />
            </button>
            <button type="button" class="row-action" :disabled="busy || index === items[list.kind]!.length - 1" :aria-label="`Przesuń niżej: ${item.title}`" @click="move(list.kind, index, 1)">
              <AdminIcon name="down" />
            </button>
          </span>
          <span>
            <span class="admin-name">{{ item.title }}</span>
            <span v-if="item.company" class="admin-sub">{{ item.company }} · technologie: {{ item.technologiesCount }}</span>
          </span>
          <span class="admin-actions">
            <NuxtLink class="row-action" :to="`${list.base}/edit/${item.id}`" :aria-label="`Edytuj ${item.title}`" title="Edytuj">
              <AdminIcon name="edit" />
            </NuxtLink>
            <button type="button" class="row-action danger" :disabled="busy" :aria-label="`Usuń ${item.title}`" title="Usuń" @click="remove(list.kind, item)">
              <AdminIcon name="trash" />
            </button>
          </span>
        </div>
      </div>
    </section>
  </AdminPage>
</template>
