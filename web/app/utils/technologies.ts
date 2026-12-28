export type TechGroup = 'backend' | 'frontend' | 'tools';

const frontend = /vue|nuxt|react|angular|typescript|javascript|html|css|bootstrap|tailwind|blazor|razor|wpf|mvvm|devexpress|winforms|maui|xaml/i;
const tools = /docker|kubernetes|\bgit\b|github|gitlab|xunit|nunit|mstest|vitest|jest|playwright|selenium|azure devops|jenkins|rider|jira|linux|ci\/cd/i;

export function groupTechnologies(names: string[]) {
  const groups: Record<TechGroup, string[]> = { backend: [], frontend: [], tools: [] };
  for (const name of names) {
    groups[frontend.test(name) ? 'frontend' : tools.test(name) ? 'tools' : 'backend'].push(name);
  }

  return (Object.keys(groups) as TechGroup[]).map((key) => ({ key, items: groups[key] })).filter((group) => group.items.length);
}
