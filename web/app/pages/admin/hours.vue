<script setup lang="ts">
import HoursApp from '~/components/hours/HoursApp.vue';
import '~/hours/style.css';

definePageMeta({ middleware: 'admin' });
useHead({ title: 'Godziny pracy' });
</script>

<template>
  <div class="page-bg">
    <div class="container-fluid py-3 px-3 px-lg-4">
      <div id="hours-app">
        <HoursApp />
      </div>
    </div>
  </div>
</template>
