import { useEffect } from 'react';

export interface SeoConfig {
  title: string;
  description?: string;
  canonicalPath?: string;
  image?: string;
  type?: 'website' | 'article' | 'profile';
  publishedTime?: string;
  jsonLd?: Record<string, unknown> | Record<string, unknown>[];
  noindex?: boolean;
}

const MANAGED_ATTRIBUTES = 'data-alpha-seo';

function upsertMeta(attribute: 'name' | 'property', key: string, content: string): void {
  let element = document.head.querySelector<HTMLMetaElement>(`meta[${attribute}="${key}"]`);
  if (!element) {
    element = document.createElement('meta');
    element.setAttribute(attribute, key);
    element.setAttribute(MANAGED_ATTRIBUTES, 'true');
    document.head.appendChild(element);
  }
  element.setAttribute('content', content);
}

function upsertLink(rel: string, href: string): void {
  let element = document.head.querySelector<HTMLLinkElement>(`link[rel="${rel}"]`);
  if (!element) {
    element = document.createElement('link');
    element.setAttribute('rel', rel);
    element.setAttribute(MANAGED_ATTRIBUTES, 'true');
    document.head.appendChild(element);
  }
  element.setAttribute('href', href);
}

function upsertJsonLd(data: Record<string, unknown> | Record<string, unknown>[]): void {
  const id = 'alpha-structured-data';
  let script = document.getElementById(id) as HTMLScriptElement | null;
  if (!script) {
    script = document.createElement('script');
    script.id = id;
    script.setAttribute('type', 'application/ld+json');
    document.head.appendChild(script);
  }
  script.textContent = JSON.stringify(data);
}

export function useSeo(config: SeoConfig): void {
  const {
    title,
    description,
    canonicalPath,
    image,
    type = 'website',
    publishedTime,
    jsonLd,
    noindex,
  } = config;

  useEffect(() => {
    const origin = window.location.origin;
    const canonical = canonicalPath ? `${origin}${canonicalPath}` : `${origin}${window.location.pathname}`;
    document.title = title;

    if (description) {
      upsertMeta('name', 'description', description);
      upsertMeta('property', 'og:description', description);
      upsertMeta('name', 'twitter:description', description);
    }
    upsertMeta('property', 'og:title', title);
    upsertMeta('name', 'twitter:title', title);
    upsertMeta('property', 'og:type', type);
    upsertMeta('name', 'twitter:card', 'summary_large_image');
    upsertLink('canonical', canonical);
    upsertMeta('property', 'og:url', canonical);

    if (image) {
      const absoluteImage = image.startsWith('http') ? image : `${origin}${image}`;
      upsertMeta('property', 'og:image', absoluteImage);
      upsertMeta('name', 'twitter:image', absoluteImage);
    }
    if (publishedTime) {
      upsertMeta('property', 'article:published_time', publishedTime);
    }
    upsertMeta('name', 'robots', noindex ? 'noindex, nofollow' : 'index, follow');

    if (jsonLd) {
      upsertJsonLd(jsonLd);
    } else {
      document.getElementById('alpha-structured-data')?.remove();
    }
  }, [title, description, canonicalPath, image, type, publishedTime, jsonLd, noindex]);
}

export function absoluteUrl(path: string): string {
  if (path.startsWith('http')) return path;
  return `${window.location.origin}${path}`;
}