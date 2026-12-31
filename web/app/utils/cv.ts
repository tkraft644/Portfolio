import type { Lang } from './lang';

export interface CvVersion {
  lang: Lang;
  label: string;
  href: string;
  fileName: string;
}

const versions: CvVersion[] = [
  { lang: 'pl', label: 'Polski', href: '/files/TomaszKraftCV_PL.pdf', fileName: 'Tomasz_Kraft_CV_PL.pdf' },
  { lang: 'en', label: 'English', href: '/files/TomaszKraftCV.pdf', fileName: 'Tomasz_Kraft_CV_EN.pdf' },
];

export const cvVersions = (lang: Lang): CvVersion[] =>
  [...versions].sort((a, b) => Number(b.lang === lang) - Number(a.lang === lang));
