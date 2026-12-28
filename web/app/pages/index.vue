<script setup lang="ts">
interface Summary {
  name: string;
  role: string;
  yearsOfExperience: number;
  mainTechnologies: string[];
}

const { t, lang } = useLang();
const summary = await useContent<Summary>('summary');
const roleLine = computed(() =>
  summary.value
    ? t('Home.RoleExperience', summary.value.role, new Intl.NumberFormat(lang.value).format(summary.value.yearsOfExperience))
    : '',
);

const groups = computed(() => groupTechnologies(summary.value?.mainTechnologies ?? []));
const groupLabels = { backend: 'Home.Backend', frontend: 'Home.Frontend', tools: 'Home.Tools' } as const;

useHead({ title: () => t('Home.Title'), bodyAttrs: { class: 'is-hero' } });
useSeoMeta({
  description: () => roleLine.value,
  ogTitle: () => summary.value?.name,
  ogDescription: () => roleLine.value,
});
</script>

<template>
  <div class="hero">
    <div v-if="summary" class="container container-max-1000">
      <h1 class="hero-name">{{ summary.name }}</h1>
      <p class="hero-role">{{ roleLine }}</p>

      <div class="hero-actions">
        <NuxtLink to="/projects" class="btn btn-primary btn-lg">{{ t('Home.Projects') }}</NuxtLink>
        <a href="/files/TomaszKraftCV.pdf" class="btn btn-outline-dark btn-lg" download="TomaszKraftCV.pdf">{{ t('Home.DownloadCv') }}</a>
      </div>

      <p class="hero-caption">{{ t('Home.DailyTech') }}</p>
      <div class="tech-groups">
        <section v-for="group in groups" :key="group.key">
          <h2 class="tech-title">{{ t(groupLabels[group.key]) }}</h2>
          <ul class="chips">
            <li v-for="tech in group.items" :key="tech" class="chip">{{ tech }}</li>
          </ul>
        </section>
      </div>
    </div>
  </div>
</template>
