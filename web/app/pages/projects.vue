<script setup lang="ts">
interface Projects {
  projects: { title: string; company: string; description: string; technologies: string[] }[];
  challenges: { title: string; description: string }[];
}

const { t } = useLang();
const data = await useContent<Projects>('projects');

useHead({ title: () => t('Projects.Title') });
useSeoMeta({ description: () => t('Projects.Description'), ogDescription: () => t('Projects.Description') });
</script>

<template>
  <div class="page-bg">
    <div v-if="data" class="container py-5 container-max-1000">
      <h1 class="page-title">{{ t('Projects.Heading') }}</h1>

      <div class="row">
        <div v-for="project in data.projects" :key="project.title" class="col-md-6 mb-4">
          <div class="card h-100">
            <div class="card-body">
              <h4 class="card-title">{{ project.title }}</h4>
              <h6 class="card-subtitle mb-2 text-muted">{{ project.company }}</h6>
              <p class="card-text mt-3">{{ project.description }}</p>
              <p class="mt-3 mb-1">
                <strong>{{ t('Projects.Technologies') }}</strong>
              </p>
              <div class="d-flex flex-wrap gap-2">
                <span v-for="tech in project.technologies" :key="tech" class="badge bg-secondary">{{ tech }}</span>
              </div>
            </div>
          </div>
        </div>
      </div>

      <h2 class="section-title">{{ t('Projects.Challenges') }}</h2>

      <div class="row">
        <div v-for="challenge in data.challenges" :key="challenge.title" class="col-md-12 mb-3">
          <div class="card">
            <div class="card-body">
              <h5 class="card-title">{{ challenge.title }}</h5>
              <p class="card-text">{{ challenge.description }}</p>
            </div>
          </div>
        </div>
      </div>
    </div>
  </div>
</template>
