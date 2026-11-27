import { Outlet } from 'react-router-dom';
import agedScrollTexture from '../../assets/aged-scroll-texture.jpg';
import Footer from './Footer';
import Navbar from './Navbar';

export default function MainLayout() {
  return (
    <div className="kavyaverse-backdrop relative flex min-h-screen w-full flex-col overflow-x-clip text-[#2A180B] transition-colors dark:text-[#F2E4C6]">
      {/* Fixed aged antique calligraphic scroll texture softly blended underneath */}
      <div
        aria-hidden="true"
        style={{ backgroundImage: `url(${agedScrollTexture})` }}
        className="pointer-events-none fixed inset-0 z-0 bg-cover bg-center opacity-28 mix-blend-multiply dark:opacity-12 dark:mix-blend-soft-light"
      />
      <div
        aria-hidden="true"
        className="paper-grain-overlay pointer-events-none fixed inset-0 z-0"
      />
      {/* Warm burnt vignette along outer edges */}
      <div
        aria-hidden="true"
        className="pointer-events-none fixed inset-0 z-0 shadow-[inset_0_0_90px_rgba(92,55,18,0.18)] dark:shadow-[inset_0_0_110px_rgba(0,0,0,0.55)]"
      />
      <div className="relative z-10 flex min-h-screen w-full min-w-0 flex-col">
        <Navbar />
        <main className="w-full min-w-0 flex-1">
          <Outlet />
        </main>
        <Footer />
      </div>
    </div>
  );
}
