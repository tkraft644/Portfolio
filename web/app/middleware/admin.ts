export default defineNuxtRouteMiddleware(async (to) => {
  if (import.meta.server) {
    return;
  }

  const { session, refresh } = useSession();
  await refresh();

  if (!session.value.adminEnabled) {
    return abortNavigation(createError({ statusCode: 404, fatal: true }));
  }

  if (!session.value.isAdmin) {
    return navigateTo({ path: '/admin/login', query: { returnUrl: to.fullPath } });
  }
});
