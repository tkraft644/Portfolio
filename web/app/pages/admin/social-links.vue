<script setup lang="ts">
definePageMeta({ middleware: 'admin' });

const columns = [
  { key: 'name', label: 'Nazwa', placeholder: 'np. GitHub' },
  { key: 'url', label: 'Adres', placeholder: 'https://…' },
];
</script>

<template>
  <AdminTextList
    list="social-links"
    title="Linki"
    hint="Profile widoczne w kontakcie i w stopce strony."
    add-label="Dodaj link"
    :columns="columns"
    :required="['name', 'url']"
  />
</template>
