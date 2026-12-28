<script setup lang="ts">
definePageMeta({ middleware: 'admin' });
</script>

<template>
  <AdminTextList list="hobbies" title="Zainteresowania" hint="Format: PL | EN (jedna pozycja na linię). Zapis nadpisze listę w bazie." />
</template>
