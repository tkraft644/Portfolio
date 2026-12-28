<script setup lang="ts">
import PaymentsApp from '~/components/payments/PaymentsApp.vue';
import '~/payments/style.css';

definePageMeta({ middleware: 'admin' });
useHead({ title: 'Opłaty' });
</script>

<template>
  <AdminShell compact>
    <div id="payments-app">
      <PaymentsApp />
    </div>
  </AdminShell>
</template>
