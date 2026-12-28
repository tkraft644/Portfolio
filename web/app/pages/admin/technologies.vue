<script setup lang="ts">
definePageMeta({ middleware: 'admin' });

const columns = [{ key: 'name', label: 'Nazwa', placeholder: 'np. PostgreSQL' }];
const groups = { backend: 'Backend', frontend: 'Frontend i desktop', tools: 'Narzędzia' } as const;

function group(row: Row) {
  const name = row.name?.trim();
  const key = name ? groupTechnologies([name])[0]?.key : undefined;
  return key ? groups[key] : '';
}
</script>

<template>
  <AdminTextList
    list="technologies"
    title="Technologie"
    hint="Etykiety na stronie głównej. Grupa przydziela się sama na podstawie nazwy, a kolejność w grupie jest taka jak tutaj."
    add-label="Dodaj technologię"
    :columns="columns"
    :required="['name']"
    badge-label="Grupa"
    :badge="group"
  />
</template>
