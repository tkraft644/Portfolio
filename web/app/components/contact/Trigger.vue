<script setup lang="ts">
const { contact, mailLink, show } = useContactForm();
</script>

<template>
  <button v-if="contact.formEnabled" type="button" aria-haspopup="dialog" @click="show($event.currentTarget)">
    <slot />
  </button>
  <a v-else :href="mailLink">
    <slot />
  </a>
</template>
