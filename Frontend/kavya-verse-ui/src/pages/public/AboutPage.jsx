import { Link } from 'react-router-dom';
import { Feather } from 'lucide-react';
import heroRoyalDarbarImg from '../../assets/hero-royal-darbar.jpg';

export default function AboutPage() {
  return (
    <div className="mx-auto max-w-4xl px-4 py-10 sm:px-6 sm:py-12">
      <div className="overflow-hidden rounded-3xl border-2 border-[#C8A569] bg-[#F7ECCE] shadow-[0_18px_45px_rgba(42,24,11,0.14)] dark:border-[#5A4223] dark:bg-[#1E1510]">
        <div className="relative h-48 overflow-hidden sm:h-60">
          <img
            src={heroRoyalDarbarImg}
            alt="Royal court poetry desk with oil lamp, peacock feather quill, and sealed parchment scroll"
            className="h-full w-full object-cover"
          />
          <div
            aria-hidden="true"
            className="absolute inset-0 bg-gradient-to-t from-[#F7ECCE] via-transparent to-transparent dark:from-[#1E1510]"
          />
        </div>

        <div className="px-6 pb-8 pt-2 sm:px-12 sm:pb-12">
          <div className="font-royal mb-3 inline-flex items-center gap-2 text-xs font-semibold uppercase tracking-widest text-[#7C1B1B] dark:text-[#E8C678]">
            <Feather className="h-3.5 w-3.5" /> Our Literary Charter
          </div>
          <h1 className="font-display text-4xl font-bold sm:text-5xl">About KavyaVerse</h1>
          <p className="font-poetry mt-5 border-l-2 border-[#B3822B]/65 pl-4 text-lg leading-relaxed text-[#4D3219] dark:border-[#D99B38]/55 dark:text-[#D9C096]">
            KavyaVerse was built on a timeless truth: <strong>Every Word Has a Story. Every Story Deserves to Be Heard.</strong>
          </p>
          <p className="font-poetry mt-4 leading-relaxed text-[#5E4226] dark:text-[#C4AC86]">
            Whether you compose verses in English, हिन्दी (Devanagari), or ગુજરાતી (Gujarati), KavyaVerse unites an illuminated public Sabha with a closely guarded personal manuscript chamber. Authors command complete sovereignty over every single scroll—Public for the world, Unlisted for trusted links, or Private with explicit per-poem access approval.
          </p>

          <div className="mt-8 flex flex-wrap gap-3">
            <Link
              to="/explore"
              className="rounded-full border border-[#B3822B] bg-[#7C1B1B] px-6 py-2.5 text-sm font-semibold text-[#FCF3DE] hover:brightness-110"
            >
              Explore the Anthology
            </Link>
            <Link
              to="/contact"
              className="rounded-full border border-[#C8A569] bg-[#FBF4DF] px-6 py-2.5 text-sm font-semibold text-[#2A180B] hover:bg-[#EFE0BC] dark:border-[#5A4223] dark:bg-[#261B13] dark:text-[#F2E4C6]"
            >
              Contact the Sabha
            </Link>
          </div>
        </div>
      </div>
    </div>
  );
}
