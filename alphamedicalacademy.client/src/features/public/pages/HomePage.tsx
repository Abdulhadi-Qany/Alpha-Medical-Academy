import { useState } from 'react';
import { useTranslation } from '../../../i18n/LanguageContext';
import { getHomeContent } from '../api';
import { useSeo } from '../useSeo';
import { HeroSection } from '../home/HeroSection';
import { DepartmentTicker } from '../home/DepartmentTicker';
import { StatsSection } from '../home/StatsSection';
import { CoursesSection } from '../home/CoursesSection';
import { DashboardPreviewSection } from '../home/DashboardPreviewSection';
import { HowItWorksSection } from '../home/HowItWorksSection';
import { WhyStudySection } from '../home/WhyStudySection';
import { EducatorsSection } from '../home/EducatorsSection';
import { StoriesSection } from '../home/StoriesSection';
import { LiveClassesSection } from '../home/LiveClassesSection';
import { PWAInstallPrompt } from '../home/PWAInstallPrompt';
import { MembershipSection } from '../home/MembershipSection';
import { JournalSection } from '../home/JournalSection';
import { FaqSection } from '../home/FaqSection';
import { ClosingSection } from '../home/ClosingSection';
import { useHomeResource } from '../home/useHomeResource';

export function HomePage() {
  const { t } = useTranslation();
  const [motionPaused, setMotionPaused] = useState(false);
  const homeContent = useHomeResource(() => getHomeContent());

  const page = homeContent.status === 'ready' ? homeContent.data.page : null;
  const title = page?.metaTitle ?? t('home.seo.title');
  const description = page?.metaDescription ?? t('home.seo.description');

  useSeo({
    title,
    description,
    canonicalPath: '/',
    jsonLd: {
      '@context': 'https://schema.org',
      '@type': 'EducationalOrganization',
      name: 'Alpha Medical Academy',
      description,
      url: window.location.origin,
    },
  });

  return (
    <div className={`home-page${motionPaused ? ' home-motion-paused' : ''}`}>
      <HeroSection subtitle={page?.subtitle} />
      <DepartmentTicker motionPaused={motionPaused} onToggleMotion={() => setMotionPaused((value) => !value)} />
      <StatsSection />
      <CoursesSection />
      <DashboardPreviewSection />
      <HowItWorksSection />
      <WhyStudySection />
      <EducatorsSection />
      <StoriesSection />
      <LiveClassesSection />
      <MembershipSection />
      <JournalSection />
      <FaqSection />
      <ClosingSection />
      <PWAInstallPrompt />
    </div>
  );
}
