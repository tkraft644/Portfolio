<script setup lang="ts">
definePageMeta({ middleware: 'admin' });

const { logout } = useSession();
const { failure, run } = useForm();
const profile = ref<{ name: string; role: string } | null>(null);

const sections = [
  ['/admin/profile', 'Profil'],
  ['/admin/technologies', 'Technologie'],
  ['/admin/hobbies', 'Zainteresowania'],
  ['/admin/education', 'Edukacja'],
  ['/admin/experience', 'Doświadczenie'],
  ['/admin/social-links', 'Social links'],
] as const;

onMounted(() =>
  run(async () => {
    profile.value = await apiGet('/api/admin/content/profile');
  }),
);
</script>

<template>
  <AdminPage title="Admin" hint="Zarządzanie danymi w SQL Server (EF Core)." :failure="failure">
    <template #summary>
      <div v-if="profile" class="mt-2">
        <span class="badge bg-secondary me-1">{{ profile.name }}</span>
        <span class="badge bg-secondary">{{ profile.role }}</span>
      </div>
    </template>
    <template #actions>
      <button type="button" class="btn btn-outline-dark btn-sm" @click="logout">Wyloguj</button>
    </template>

    <hr class="my-4" />
    <div class="mb-3">
      <NuxtLink class="btn btn-secondary" to="/admin/hours">Godziny pracy</NuxtLink>
    </div>
    <div class="d-flex flex-wrap gap-2">
      <NuxtLink v-for="[to, label] in sections" :key="to" class="btn btn-secondary btn-sm" :to="to">{{ label }}</NuxtLink>
    </div>
  </AdminPage>
</template>
