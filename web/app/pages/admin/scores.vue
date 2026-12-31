<script setup lang="ts">
import { playedOn } from '~/game/leaderboard';

definePageMeta({ middleware: 'admin' });

interface Item {
  id: number;
  playerName: string;
  score: number;
  createdAtUtc: string;
}

const route = useRoute();
const { show, clear } = useFlash();
const { failure, busy, run } = useForm();
const items = ref<Item[] | null>(null);
const url = '/api/admin/scores';

const load = () =>
  run(async () => {
    items.value = await apiGet<Item[]>(url);
  });

async function remove(item: Item) {
  if (!confirm(`Usunąć wynik ${item.score} gracza „${item.playerName}”?`)) {
    return;
  }

  clear();
  if (await run(() => apiSend('DELETE', `${url}/${item.id}`))) {
    await load();
    show('Usunięto wynik.', route.path);
  }
}

onMounted(load);
</script>

<template>
  <AdminPage title="Mini gra" hint="Tabela rekordów gry. Na stronie widać 10 najlepszych wyników." :failure="failure">
    <div class="admin-table">
      <div class="admin-row admin-row-head admin-row-list">
        <span>Gracz</span>
        <span class="admin-period">Data</span>
        <span></span>
      </div>

      <div v-if="items && !items.length" class="admin-empty">Brak wyników.</div>

      <div v-for="item in items ?? []" :key="item.id" class="admin-row admin-row-list">
        <span>
          <span class="admin-name">{{ item.playerName }}</span>
          <span class="admin-sub">wynik: {{ item.score }}</span>
        </span>
        <span class="admin-period">{{ playedOn(item.createdAtUtc, 'pl') }}</span>
        <span class="admin-actions">
          <button type="button" class="row-action danger" :disabled="busy" :aria-label="`Usuń wynik gracza ${item.playerName}`" title="Usuń" @click="remove(item)">
            <AdminIcon name="trash" />
          </button>
        </span>
      </div>
    </div>
  </AdminPage>
</template>
