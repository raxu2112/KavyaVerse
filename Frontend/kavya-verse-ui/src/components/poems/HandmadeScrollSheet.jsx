import { useId } from 'react';

/**
 * Delicate antique-gold filigree floral crest adorning the top of handmade scrolls.
 */
function GoldenScrollCrest({ compact = false }) {
  const uid = useId().replace(/[^a-zA-Z0-9_-]/g, '');
  const goldStrokeId = `crest_gold_${uid}`;
  const goldFillId = `crest_fill_${uid}`;

  return (
    <svg
      viewBox="0 0 180 42"
      aria-hidden="true"
      className={`mx-auto drop-shadow-[0_1px_1.5px_rgba(68,40,8,0.28)] ${
        compact ? 'h-7 w-28' : 'h-8 w-36 sm:h-9 sm:w-44'
      }`}
    >
      <defs>
        <linearGradient id={goldStrokeId} x1="8" y1="21" x2="172" y2="21" gradientUnits="userSpaceOnUse">
          <stop offset="0%" stopColor="#9A6B19" stopOpacity="0.25" />
          <stop offset="22%" stopColor="#8C5D12" />
          <stop offset="50%" stopColor="#DFB14B" />
          <stop offset="78%" stopColor="#8C5D12" />
          <stop offset="100%" stopColor="#9A6B19" stopOpacity="0.25" />
        </linearGradient>
        <radialGradient id={goldFillId} cx="50%" cy="42%" r="60%">
          <stop offset="0%" stopColor="#F7DC88" />
          <stop offset="55%" stopColor="#CA932B" />
          <stop offset="100%" stopColor="#754D0D" />
        </radialGradient>
      </defs>

      {/* Tapered antique gold side hairlines */}
      <path d="M12 21 H54" stroke={`url(#${goldStrokeId})`} strokeWidth="1.2" strokeLinecap="round" />
      <path d="M126 21 H168" stroke={`url(#${goldStrokeId})`} strokeWidth="1.2" strokeLinecap="round" />

      {/* Left curling vine scroll */}
      <g fill="none" stroke={`url(#${goldStrokeId})`} strokeLinecap="round" strokeLinejoin="round">
        <path d="M77 21 C69 12, 57 12, 54 19 C52 24, 58 27, 62 24 C65 21.5, 63 18, 60 19" strokeWidth="1.45" />
        <path d="M75 23 C68 30, 58 31, 52 26" strokeWidth="1.15" />
        <path d="M47 21 L42 18 L37 21 L42 24 Z" fill={`url(#${goldFillId})`} strokeWidth="0.7" />
      </g>

      {/* Right mirrored curling vine scroll */}
      <g fill="none" stroke={`url(#${goldStrokeId})`} strokeLinecap="round" strokeLinejoin="round">
        <path d="M103 21 C111 12, 123 12, 126 19 C128 24, 122 27, 118 24 C115 21.5, 117 18, 120 19" strokeWidth="1.45" />
        <path d="M105 23 C112 30, 122 31, 128 26" strokeWidth="1.15" />
        <path d="M133 21 L138 18 L143 21 L138 24 Z" fill={`url(#${goldFillId})`} strokeWidth="0.7" />
      </g>

      {/* Central royal lotus & star finial medallion */}
      <g>
        {/* Top & bottom petite crown petals */}
        <path
          d="M90 6 C92.4 11.2, 92.6 14.4, 90 17.5 C87.4 14.4, 87.6 11.2, 90 6 Z"
          fill={`url(#${goldFillId})`}
          stroke="#6E470B"
          strokeWidth="0.8"
        />
        <path
          d="M90 36 C92.4 30.8, 92.6 27.6, 90 24.5 C87.4 27.6, 87.6 30.8, 90 36 Z"
          fill={`url(#${goldFillId})`}
          stroke="#6E470B"
          strokeWidth="0.8"
        />
        {/* Diagonal delicate petals */}
        <path d="M84 15 C81 11.5, 79 11, 78 13 C79 15.5, 81.5 17, 85 18 Z" fill={`url(#${goldFillId})`} stroke="#6E470B" strokeWidth="0.7" />
        <path d="M96 15 C99 11.5, 101 11, 102 13 C101 15.5, 98.5 17, 95 18 Z" fill={`url(#${goldFillId})`} stroke="#6E470B" strokeWidth="0.7" />
        <path d="M84 27 C81 30.5, 79 31, 78 29 C79 26.5, 81.5 25, 85 24 Z" fill={`url(#${goldFillId})`} stroke="#6E470B" strokeWidth="0.7" />
        <path d="M96 27 C99 30.5, 101 31, 102 29 C101 26.5, 98.5 25, 95 24 Z" fill={`url(#${goldFillId})`} stroke="#6E470B" strokeWidth="0.7" />

        {/* Central golden rosette jewel */}
        <circle cx="90" cy="21" r="5.2" fill={`url(#${goldFillId})`} stroke="#6E470B" strokeWidth="0.95" />
        <circle cx="90" cy="21" r="2.1" fill="#FBE5A2" stroke="#7B5210" strokeWidth="0.65" />
      </g>

      {/* Tiny terminal gold beads */}
      <circle cx="20" cy="21" r="1.4" fill="#8C5D12" />
      <circle cx="160" cy="21" r="1.4" fill="#8C5D12" />
    </svg>
  );
}

/**
 * 3D rolled scroll cylinder mounted onto turned natural wooden dowel ends.
 */
function ScrollRoller({ position = 'top', compact = false }) {
  const isTop = position === 'top';

  return (
    <div
      aria-hidden="true"
      className={`relative z-30 flex select-none items-center ${
        isTop ? 'mb-[-10px] sm:mb-[-12px]' : 'mt-[-10px] sm:mt-[-12px]'
      }`}
    >
      {/* Left protruding turned wooden dowel rod */}
      <div
        className={`shrink-0 rounded-l-full border border-[#7C572C]/70 bg-gradient-to-b from-[#E5C99C] via-[#BA8E56] to-[#6E4922] shadow-sm ${
          compact ? 'h-3.5 w-3.5 sm:w-4' : 'h-4 w-4 sm:h-[18px] sm:w-6'
        }`}
      />

      {/* Rolled ivory-parchment scroll cylinder */}
      <div
        className={`relative flex-1 rounded-full border border-[#B9986B]/85 ${
          compact ? 'h-5 sm:h-6' : 'h-6 sm:h-7'
        }`}
        style={{
          background:
            'linear-gradient(180deg, #FFFDF7 0%, #F5EBDA 28%, #E6D3B3 65%, #BA9664 100%)',
          boxShadow: isTop
            ? '0 7px 14px -2px rgba(45, 22, 6, 0.45), inset 0 2px 3px rgba(255,255,255,0.85)'
            : '0 -4px 10px -2px rgba(45, 22, 6, 0.25), 0 8px 14px -2px rgba(45, 22, 6, 0.45), inset 0 2px 3px rgba(255,255,255,0.75)',
        }}
      >
        {/* Subtle parchment wrap spiral seams near dowel ends */}
        <span className="absolute inset-y-0.5 left-2 w-px bg-[#9E7B4F]/45" />
        <span className="absolute inset-y-0.5 right-2 w-px bg-[#9E7B4F]/45" />
        <span className="absolute inset-x-4 top-[3px] h-px bg-white/75" />
      </div>

      {/* Right protruding turned wooden dowel rod */}
      <div
        className={`shrink-0 rounded-r-full border border-[#7C572C]/70 bg-gradient-to-b from-[#E5C99C] via-[#BA8E56] to-[#6E4922] shadow-sm ${
          compact ? 'h-3.5 w-3.5 sm:w-4' : 'h-4 w-4 sm:h-[18px] sm:w-6'
        }`}
      />
    </div>
  );
}

/**
 * Handcrafted unrolled wooden-dowel scroll with deckled toasted cotton-rag
 * parchment texture over natural wood slats.
 */
export default function HandmadeScrollSheet({
  children,
  showHeart = true,
  showCrest,
  compact = false,
  className = '',
}) {
  const renderCrest = showCrest ?? showHeart;
  const cottonFiberDataUri =
    "data:image/svg+xml,%3Csvg viewBox='0 0 180 180' xmlns='http://www.w3.org/2000/svg'%3E%3Cfilter id='n'%3E%3CfeTurbulence type='fractalNoise' baseFrequency='0.82' numOctaves='3' stitchTiles='stitch'/%3E%3C/filter%3E%3Crect width='100%25' height='100%25' filter='url(%23n)' opacity='0.09'/%3E%3C/svg%3E";

  return (
    <div
      className={`relative flex min-w-0 w-full flex-col overflow-hidden rounded-3xl border border-[#B99668] shadow-[0_18px_45px_rgba(38,18,5,0.28)] dark:border-[#5C4128] ${
        compact ? 'p-3 sm:p-4' : 'p-4 sm:p-6 md:p-8'
      } ${className}`}
    >
      {/* Pale natural wooden slats / box table backdrop */}
      <div
        aria-hidden="true"
        className="pointer-events-none absolute inset-0 z-0 opacity-100 dark:hidden"
        style={{
          backgroundImage: [
            'repeating-linear-gradient(176deg, transparent 0px, transparent 54px, rgba(96, 62, 26, 0.28) 55px, rgba(255, 240, 212, 0.25) 57px)',
            'linear-gradient(135deg, #DFC298 0%, #CFAF82 48%, #BFA074 100%)',
          ].join(', '),
        }}
      />
      {/* Warm aged teak wood backdrop in dark mode */}
      <div
        aria-hidden="true"
        className="pointer-events-none absolute inset-0 z-0 hidden dark:block"
        style={{
          backgroundImage: [
            'repeating-linear-gradient(176deg, transparent 0px, transparent 54px, rgba(12, 6, 2, 0.55) 55px, rgba(118, 84, 46, 0.16) 57px)',
            'linear-gradient(135deg, #3B2818 0%, #2C1C10 52%, #20140B 100%)',
          ].join(', '),
        }}
      />
      {/* Subtle table ambient depth shadow */}
      <div
        aria-hidden="true"
        className="pointer-events-none absolute inset-0 z-0 shadow-[inset_0_0_50px_rgba(34,16,4,0.28)]"
      />

      {/* Top Turned Wood Dowel & Rolled Scroll Head */}
      <ScrollRoller position="top" compact={compact} />

      {/* Central Unrolled Cotton-Rag Toasted Sheet (pure CSS/data-URI layers so GPU never drops parchment) */}
      <div className="relative z-10 mx-2 flex min-w-0 flex-1 flex-col sm:mx-3.5">
        {/* Guaranteed solid toasted cotton parchment sheet */}
        <div
          aria-hidden="true"
          className="pointer-events-none absolute inset-0 z-0 rounded-[4px] border-x border-[#9E6A26]/65"
          style={{
            background:
              'radial-gradient(ellipse at 50% 42%, #F8E3A8 0%, #ECCB82 55%, #D39E50 85%, #B17932 100%)',
            boxShadow:
              '0 12px 22px rgba(42, 19, 5, 0.42), inset 0 0 28px rgba(120, 68, 16, 0.52), inset 0 0 7px rgba(92, 48, 8, 0.45)',
          }}
        />

        {/* Delicate deckled inner paper highlight & antique hairline border */}
        <div
          aria-hidden="true"
          className="pointer-events-none absolute inset-1.5 z-0 rounded-[2px] border border-[#9C6B19]/30 opacity-90"
          style={{
            backgroundImage: `url("${cottonFiberDataUri}")`,
            backgroundRepeat: 'repeat',
          }}
        />

        {/* Top & bottom cylindrical roll shadows over the paper */}
        <div
          aria-hidden="true"
          className="pointer-events-none absolute inset-x-0 top-0 z-10 h-8 bg-gradient-to-b from-[#4F2D0F]/35 via-[#4F2D0F]/10 to-transparent"
        />
        <div
          aria-hidden="true"
          className="pointer-events-none absolute inset-x-0 bottom-0 z-10 h-8 bg-gradient-to-t from-[#4F2D0F]/32 via-[#4F2D0F]/10 to-transparent"
        />

        {/* Crisp Fountain-Pen Typography Content */}
        <div
          className={`relative z-20 flex min-w-0 flex-1 flex-col text-[#2A1608] ${
            compact
              ? 'px-4 pb-6 pt-7 sm:px-6 sm:pb-7 sm:pt-8'
              : 'px-5 pb-8 pt-9 sm:px-10 sm:pb-10 sm:pt-11 md:px-12'
          }`}
        >
          {renderCrest && (
            <div className={compact ? 'mb-2.5' : 'mb-3.5 sm:mb-4'}>
              <GoldenScrollCrest compact={compact} />
            </div>
          )}
          <div className="flex min-w-0 flex-1 flex-col justify-between">{children}</div>
        </div>
      </div>

      {/* Bottom Turned Wood Dowel & Rolled Scroll Foot */}
      <ScrollRoller position="bottom" compact={compact} />
    </div>
  );
}
