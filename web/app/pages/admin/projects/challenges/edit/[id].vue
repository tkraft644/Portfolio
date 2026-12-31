<script setup lang="ts">
definePageMeta({ middleware: 'admin' });

const route = useRoute();
const id = String(route.params.id);
</script>

<template>
  <AdminProjectForm kind="challenges" :id="id" />
</template>
