<script setup lang="ts">
interface About {
  bio: string;
  hobbies: string[];
  education: { school: string; from: string; periodText: string }[];
  experience: { position: string; company: string; from: string; periodText: string; responsibilities: string[] }[];
}

const { t } = useLang();
const about = await useContent<About>('about');

const newestFirst = <T extends { from: string }>(items: T[]) => [...items].sort((a, b) => b.from.localeCompare(a.from));
const experience = computed(() => newestFirst(about.value?.experience ?? []));
const education = computed(() => newestFirst(about.value?.education ?? []));

useHead({ title: () => t('About.Title') });
useSeoMeta({ description: () => about.value?.bio, ogDescription: () => about.value?.bio });
</script>

<template>
  <div class="page-bg">
    <div v-if="about" class="container py-5 container-max-900">
      <div class="about-intro">
        <h1 class="page-title">{{ t('About.Heading') }}</h1>
        <img class="about-photo" src="/img/tomasz-kraft.jpg" width="720" height="1080" alt="Tomasz Kraft" />
        <p class="page-lead">{{ about.bio }}</p>
      </div>

      <h2 class="section-title">{{ t('About.Experience') }}</h2>
      <ol class="timeline">
        <li v-for="item in experience" :key="`${item.company}-${item.periodText}`" class="timeline-item">
          <div class="vs-panel">
            <div class="timeline-period">{{ item.periodText }}</div>
            <h3 class="timeline-title">{{ item.position }}</h3>
            <div class="timeline-place">{{ item.company }}</div>
            <ul class="mt-3 mb-0">
              <li v-for="responsibility in item.responsibilities" :key="responsibility">{{ responsibility }}</li>
            </ul>
          </div>
        </li>
      </ol>

      <h2 class="section-title">{{ t('About.Education') }}</h2>
      <ol class="timeline">
        <li v-for="item in education" :key="`${item.school}-${item.periodText}`" class="timeline-item">
          <div class="vs-panel">
            <div class="timeline-period">{{ item.periodText }}</div>
            <h3 class="timeline-title">{{ item.school }}</h3>
          </div>
        </li>
      </ol>

      <h2 class="section-title">{{ t('About.Interests') }}</h2>
      <ul class="chips">
        <li v-for="hobby in about.hobbies" :key="hobby" class="chip">{{ hobby }}</li>
      </ul>
    </div>
  </div>
</template>
