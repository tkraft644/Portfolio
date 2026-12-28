<script setup lang="ts">
definePageMeta({ middleware: 'admin' });
</script>

<template>
  <AdminTextList list="technologies" title="Technologie" hint="Jedna technologia na linię. Zapis nadpisze listę w bazie." />
</template>
