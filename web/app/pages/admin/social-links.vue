<script setup lang="ts">
definePageMeta({ middleware: 'admin' });
</script>

<template>
  <AdminTextList list="social-links" title="Social links" hint="Format: Name | Url (jedna pozycja na linię). Zapis nadpisze listę w bazie." />
</template>
