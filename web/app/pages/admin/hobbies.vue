<script setup lang="ts">
definePageMeta({ middleware: 'admin' });

const columns = [
  { key: 'pl', label: 'Po polsku', placeholder: 'np. Fotografia' },
  { key: 'en', label: 'Po angielsku', placeholder: 'np. Photography' },
];
</script>

<template>
  <AdminTextList
    list="hobbies"
    title="Zainteresowania"
    hint="Lista na stronie „O mnie”. Puste pole angielskie przyjmie polską nazwę."
    add-label="Dodaj zainteresowanie"
    :columns="columns"
    :required="['pl']"
  />
</template>
