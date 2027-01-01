// What search engines and links shared on social media show about a page
import { defineRouteMiddleware } from '@astrojs/starlight/route-data';

const site = 'https://mortrop.github.io/glossover';
const repository = 'https://github.com/mortrop/glossover';

export const onRequest = defineRouteMiddleware(({ locals }) => {
  const { entry, head, lang } = locals.starlightRoute;
  const isPolish = lang === 'pl';
  const isStartPage = entry.data.template === 'splash' && entry.id !== '404';

  const add = (property: string, content: string) => head.push({ tag: 'meta', attrs: { property, content } });
  add('og:image', `${site}/social-${isPolish ? 'pl' : 'en'}.png`);
  add('og:image:width', '1200');
  add('og:image:height', '630');
  add('og:image:alt', isPolish ? 'Gra przetłumaczona przez Glossover' : 'A game translated by Glossover');
  if (!isStartPage) return;

  const type = head.find((tag) => tag.attrs?.property === 'og:type');
  if (type) type.attrs!.content = 'website';

  head.push({
    tag: 'script',
    attrs: { type: 'application/ld+json' },
    content: JSON.stringify({
      '@context': 'https://schema.org',
      '@type': 'SoftwareApplication',
      name: 'Glossover',
      description: entry.data.description,
      url: isPolish ? `${site}/pl/` : `${site}/`,
      image: `${site}/social-${isPolish ? 'pl' : 'en'}.png`,
      applicationCategory: 'UtilitiesApplication',
      operatingSystem: 'Windows 10, Windows 11, Linux',
      downloadUrl: `${repository}/releases/latest`,
      license: `${repository}/blob/main/LICENSE`,
      sameAs: repository,
      offers: { '@type': 'Offer', price: '0', priceCurrency: 'USD' },
    }),
  });
});
