<script setup lang="ts">
interface Column {
  key: string;
  label: string;
  placeholder?: string;
  multiline?: boolean;
}

const props = defineProps<{ columns: Column[]; badgeLabel?: string; badge?: (row: Row) => string }>();
const rows = defineModel<Row[]>({ required: true });

const table = ref<HTMLElement>();
const ids = new WeakMap<Row, number>();
let lastId = 0;

function idFor(row: Row) {
  const known = ids.get(row);
  if (known) {
    return known;
  }

  ids.set(row, ++lastId);
  return lastId;
}

function move(index: number, step: number) {
  const next = [...rows.value];
  next.splice(index + step, 0, ...next.splice(index, 1));
  rows.value = next;
}

const remove = (index: number) => (rows.value = rows.value.filter((_, position) => position !== index));

async function add() {
  rows.value = [...rows.value, Object.fromEntries(props.columns.map((column) => [column.key, '']))];
  await nextTick();
  table.value?.querySelector<HTMLElement>('.admin-row:last-child .form-control')?.focus();
}

defineExpose({ add });
</script>

<template>
  <div ref="table" class="admin-table">
    <div class="admin-row admin-row-head" :class="{ 'has-badge': badge }">
      <span></span>
      <span class="admin-fields" :style="{ '--fields': columns.length }">
        <span v-for="column in columns" :key="column.key">{{ column.label }}</span>
      </span>
      <span v-if="badge" class="admin-row-badge">{{ badgeLabel }}</span>
      <span></span>
    </div>

    <div v-if="!rows.length" class="admin-empty">Brak pozycji.</div>

    <div v-for="(row, index) in rows" :key="idFor(row)" class="admin-row" :class="{ 'has-badge': badge }">
      <span class="admin-order">
        <button type="button" class="row-action" :disabled="index === 0" :aria-label="`Przesuń wyżej pozycję ${index + 1}`" @click="move(index, -1)">
          <AdminIcon name="up" />
        </button>
        <button type="button" class="row-action" :disabled="index === rows.length - 1" :aria-label="`Przesuń niżej pozycję ${index + 1}`" @click="move(index, 1)">
          <AdminIcon name="down" />
        </button>
      </span>
      <span class="admin-fields" :style="{ '--fields': columns.length }">
        <template v-for="column in columns" :key="column.key">
          <textarea v-if="column.multiline" v-model="row[column.key]" class="form-control" rows="2" :placeholder="column.placeholder" :aria-label="`${column.label}, pozycja ${index + 1}`" @keydown.enter.prevent></textarea>
          <input v-else v-model="row[column.key]" class="form-control" type="text" :placeholder="column.placeholder" :aria-label="`${column.label}, pozycja ${index + 1}`" />
        </template>
      </span>
      <span v-if="badge" class="admin-row-badge">
        <span v-if="badge(row)" class="admin-badge">{{ badge(row) }}</span>
      </span>
      <span class="admin-actions">
        <button type="button" class="row-action danger" :aria-label="`Usuń pozycję ${index + 1}`" title="Usuń" @click="remove(index)">
          <AdminIcon name="trash" />
        </button>
      </span>
    </div>
  </div>
</template>
