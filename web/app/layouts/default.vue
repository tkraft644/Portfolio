<script setup lang="ts">
const { t, lang, setLang } = useLang();
const { session, logout } = useSession();
const { theme, toggle } = useTheme();
const route = useRoute();

const menuOpen = ref(false);
const social = useState<SocialLink[]>('social');
const { contact } = useContactForm();
const showBubble = computed(() => contact.value.email && !/^\/(admin|fun)/.test(route.path));

const links = [
  { to: '/about', label: 'Nav.About' },
  { to: '/projects', label: 'Nav.Projects' },
  { to: '/fun', label: 'Nav.Fun' },
  { to: '/contact', label: 'Nav.Contact' },
] as const;

const languages = [
  { code: 'pl', name: 'Polski' },
  { code: 'en', name: 'English' },
] as const;

watch(
  () => route.fullPath,
  () => (menuOpen.value = false),
);
</script>

<template>
  <a class="visually-hidden-focusable position-absolute top-0 start-0 m-2 p-2 bg-dark text-white rounded" href="#main-content">
    {{ t('Nav.SkipToContent') }}
  </a>
  <header class="site-header">
    <nav class="navbar navbar-expand-sm site-nav">
      <div class="container-fluid px-3 px-lg-4">
        <NuxtLink class="navbar-brand vs-brand me-3" to="/">
          <img class="vs-logo vs-logo-full-light" src="/img/logo-full.png" alt="Tomasz Kraft Solutions" height="32" />
          <img class="vs-logo vs-logo-full-dark" src="/img/logo-full-white.png" alt="Tomasz Kraft Solutions" height="32" />
        </NuxtLink>

        <button class="navbar-toggler" type="button" aria-controls="main-menu" :aria-expanded="menuOpen" aria-label="Toggle navigation" @click="menuOpen = !menuOpen">
          <span class="navbar-toggler-icon"></span>
        </button>

        <div id="main-menu" class="navbar-collapse collapse" :class="{ show: menuOpen }">
          <ul class="navbar-nav me-auto gap-sm-1">
            <li v-for="link in links" :key="link.to" class="nav-item">
              <NuxtLink class="nav-link" :to="link.to" exact-active-class="active">{{ t(link.label) }}</NuxtLink>
            </li>
          </ul>

          <ul v-if="session.isAdmin && route.path.startsWith('/admin')" class="navbar-nav d-sm-none admin-sections">
            <li v-for="section in adminSections" :key="section.to" class="nav-item">
              <NuxtLink class="nav-link" :to="section.to" active-class="active">
                <AdminIcon :name="section.icon" />
                {{ section.label }}
              </NuxtLink>
            </li>
          </ul>

          <div class="nav-actions">
            <button type="button" class="icon-button" :aria-label="t('Theme.Toggle')" :title="t('Theme.Toggle')" :aria-pressed="theme === 'dark'" @click="toggle">
              <svg class="icon-moon" width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
                <path d="M21 12.8A9 9 0 1 1 11.2 3a7 7 0 0 0 9.8 9.8z" />
              </svg>
              <svg class="icon-sun" width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" aria-hidden="true">
                <circle cx="12" cy="12" r="4" />
                <path d="M12 2v2M12 20v2M4.9 4.9l1.4 1.4M17.7 17.7l1.4 1.4M2 12h2M20 12h2M4.9 19.1l1.4-1.4M17.7 6.3l1.4-1.4" />
              </svg>
            </button>

            <div class="lang-switch" role="group" :aria-label="t('Nav.Language')">
              <button v-for="item in languages" :key="item.code" type="button" :aria-pressed="lang === item.code" :title="item.name" @click="setLang(item.code)">
                {{ item.code.toUpperCase() }}
              </button>
            </div>

            <template v-if="session.isAdmin">
              <NuxtLink class="nav-link" to="/admin">{{ t('Nav.Panel') }}</NuxtLink>
              <button type="button" class="btn btn-outline-dark btn-sm" @click="logout">{{ t('Nav.Logout') }}</button>
            </template>
            <NuxtLink v-else-if="session.adminEnabled" class="nav-link" to="/admin/login">{{ t('Nav.Login') }}</NuxtLink>
          </div>
        </div>
      </div>
    </nav>
  </header>

  <main id="main-content" role="main">
    <slot />
  </main>

  <footer class="site-footer" :class="{ 'has-bubble': showBubble }">
    <div class="footer-content">
      <span>&copy; 2026 - Tomasz Kraft Solutions</span>
      <ul class="footer-links">
        <li v-for="item in social" :key="item.url">
          <a :href="item.url" target="_blank" rel="noopener noreferrer">{{ item.name }}</a>
        </li>
      </ul>
    </div>
  </footer>

  <ContactTrigger v-if="showBubble" class="contact-bubble" :aria-label="t('Contact.SendEmail')" :title="t('Contact.SendEmail')">
    <svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">
      <rect x="3" y="5" width="18" height="14" rx="2" />
      <path d="m3.5 7 8.5 6 8.5-6" />
    </svg>
  </ContactTrigger>
  <ContactDialog v-if="contact.formEnabled" />
</template>
