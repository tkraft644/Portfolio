<script setup lang="ts">
definePageMeta({
  middleware: [
    async () => {
      const { session, refresh } = useSession();
      await refresh();
      if (!session.value.adminEnabled) {
        return abortNavigation(createError({ statusCode: 404, fatal: true }));
      }

      if (session.value.isAdmin) {
        return navigateTo('/admin');
      }
    },
  ],
});

const route = useRoute();
const { refresh } = useSession();
const password = ref('');
const failure = ref('');
const busy = ref(false);

async function signIn() {
  failure.value = '';
  if (!password.value) {
    failure.value = 'Podaj hasło.';
    return;
  }

  busy.value = true;
  try {
    await apiSend('POST', '/api/admin/login', { password: password.value });
    resetAntiforgery();
    await refresh();
    await navigateTo(localPath(route.query.returnUrl, '/admin'));
  } catch (error) {
    if (error instanceof ApiError) {
      failure.value = error.status === 429 ? 'Zbyt wiele prób logowania. Spróbuj ponownie za kilka minut.' : error.message;
    } else {
      failure.value = 'Brak połączenia z serwerem.';
    }
  } finally {
    busy.value = false;
  }
}

useHead({ title: 'Admin login' });
</script>

<template>
  <div class="page-bg">
    <div class="container py-5 container-max-700">
      <div class="vs-panel">
        <h1 class="mb-3">Admin</h1>
        <p class="text-muted mb-4">Logowanie do panelu zarządzania danymi w bazie.</p>

        <form class="mb-0" novalidate @submit.prevent="signIn">
          <div class="mb-3">
            <label for="password" class="form-label">Hasło</label>
            <input id="password" v-model="password" class="form-control" type="password" autocomplete="current-password" />
            <span class="text-danger" role="alert">{{ failure }}</span>
          </div>
          <button type="submit" class="btn btn-secondary" :disabled="busy">Zaloguj</button>
        </form>
      </div>
    </div>
  </div>
</template>
