<script setup lang="ts">
defineProps<{ crumb?: string; compact?: boolean }>();

const route = useRoute();

const isActive = (to: string) => route.path === to || route.path.startsWith(`${to}/`);
const current = computed(() => adminSections.find((section) => isActive(section.to)));
const menu = ref<HTMLElement>();

onMounted(() => {
  const active = menu.value?.querySelector<HTMLElement>('.active');
  if (menu.value && active) {
    menu.value.scrollLeft = active.offsetLeft - menu.value.offsetLeft - 8;
  }
});
</script>

<template>
  <div class="page-bg">
    <div class="admin" :class="{ compact }">
      <div class="admin-frame">
        <nav class="admin-crumbs" aria-label="Okruszki">
          <NuxtLink to="/">Strona główna</NuxtLink>
          <span>/</span>
          <span>Administracja</span>
          <template v-if="current">
            <span>/</span>
            <NuxtLink v-if="crumb" :to="current.to">{{ current.label }}</NuxtLink>
            <span v-else aria-current="page">{{ current.label }}</span>
          </template>
          <template v-if="crumb">
            <span>/</span>
            <span aria-current="page">{{ crumb }}</span>
          </template>
        </nav>

        <div class="admin-title">
          <span class="admin-tile"><AdminIcon name="panel" /></span>
          <h1>Panel</h1>
        </div>

        <div class="admin-body">
          <aside ref="menu" class="admin-menu">
            <NuxtLink v-for="section in adminSections" :key="section.to" :to="section.to" :class="{ active: isActive(section.to) }">
              <AdminIcon :name="section.icon" />
              <span>{{ section.label }}</span>
            </NuxtLink>
          </aside>
          <div class="admin-content">
            <slot />
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
