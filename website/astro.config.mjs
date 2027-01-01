import starlight from '@astrojs/starlight';
import { defineConfig } from 'astro/config';
import linksValidator from 'starlight-links-validator';

const repository = 'https://github.com/mortrop/glossover';

const page = (slug, label, polish) => ({ slug, label, translations: { pl: polish } });
const group = (label, polish, items) => ({ label, translations: { pl: polish }, items });

export default defineConfig({
  site: 'https://mortrop.github.io',
  base: '/glossover',
  integrations: [
    starlight({
      title: 'Glossover',
      logo: { src: '../assets/icon.svg', alt: '' },
      favicon: '/favicon.svg',
      social: [{ icon: 'github', label: 'GitHub', href: repository }],
      editLink: { baseUrl: `${repository}/edit/main/website/` },
      routeMiddleware: './src/searchData.ts',
      customCss: ['./src/styles/theme.css'],
      plugins: [linksValidator()],
      locales: {
        root: { label: 'English', lang: 'en' },
        pl: { label: 'Polski', lang: 'pl' },
      },
      sidebar: [
        group('Start here', 'Na początek', [
          page('start/install', 'Installing', 'Instalacja'),
          page('start/linux', 'Linux', 'Linux'),
          page('start/first-steps', 'First steps', 'Pierwsze kroki'),
        ]),
        group('What to translate', 'Co można tłumaczyć', [
          page('how-to/translate-pc-games', 'PC games', 'Gry'),
          page('how-to/translate-video-subtitles', 'Subtitles in films', 'Napisy w filmach'),
          page('how-to/translate-text-in-images', 'Text you cannot copy', 'Tekst, którego nie da się skopiować'),
        ]),
        group('Using Glossover', 'Korzystanie', [
          page('guide/translate', 'Translate a place once', 'Tłumaczenie jednorazowe'),
          page('guide/live', 'Translate live', 'Tłumaczenie na żywo'),
          page('guide/reply', 'Write a reply', 'Pisanie odpowiedzi'),
          page('guide/glossary', 'Glossary', 'Słownik'),
          page('guide/history', 'History', 'Historia'),
          page('guide/online', 'Online translation', 'Tłumaczenie online'),
          page('guide/settings', 'Settings', 'Ustawienia'),
        ]),
        group('Good to know', 'Warto wiedzieć', [
          page('reference/troubleshooting', 'When something does not work', 'Gdy coś nie działa'),
          page('reference/languages', 'Languages', 'Języki'),
          page('reference/privacy', 'Privacy', 'Prywatność'),
        ]),
        group('For developers', 'Dla programistów', [
          {
            label: 'Architecture',
            translations: { pl: 'Architektura (po angielsku)' },
            link: `${repository}/blob/main/docs/architecture.md`,
          },
          {
            label: 'Contributing',
            translations: { pl: 'Jak pomóc (po angielsku)' },
            link: `${repository}/blob/main/CONTRIBUTING.md`,
          },
        ]),
      ],
    }),
  ],
});
