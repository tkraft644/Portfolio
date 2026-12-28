export interface Session {
  adminEnabled: boolean;
  isAdmin: boolean;
}

export function useSession() {
  const session = useState<Session>('session', () => ({ adminEnabled: false, isAdmin: false }));

  async function refresh() {
    session.value = await $fetch<Session>('/api/session');
  }

  async function logout() {
    await apiSend('POST', '/api/admin/logout');
    resetAntiforgery();
    await refresh();
    await navigateTo('/admin/login');
  }

  return { session, refresh, logout };
}
