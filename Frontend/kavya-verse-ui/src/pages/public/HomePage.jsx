import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ArrowRight, BookOpen, Compass, Feather, Flame, Quote, ScrollText, Users } from 'lucide-react';
import { poemsApi } from '../../api/poemsApi';
import antiqueScrollImg from '../../assets/antique-quill-scroll.jpg';
import heroRoyalDarbarImg from '../../assets/hero-royal-darbar.jpg';
import EmptyState from '../../components/common/EmptyState';
import { CardGridSkeleton } from '../../components/common/LoadingSkeleton';
import UserAvatar from '../../components/common/UserAvatar';
import HandmadeScrollSheet from '../../components/poems/HandmadeScrollSheet';
import PoemCard from '../../components/poems/PoemCard';
import { useAuth } from '../../context/AuthContext';
import { CONTENT_TYPES } from '../../utils/poemConstants';

const FOLIO_SPECIMENS = [
  //{
  //script: 'English',
  //label: 'Royal Court • Free Verse',
  //title: 'By Lamp & Courtyard Arch',
  //lines: [
  //'A sandstone archway holds the evening light,',
  //'While velvet ink awaits the peacock plume—',
  //'Some scrolls belong to all the kingdom’s sight,',
  //'And some remain inside one private room.',
  //],
  //note: 'Scribe note: Read aloud softly by evening diya light.',
  //},
  {
    script: 'हिन्दी',
    label: 'राजदरबार • कविता',
    title: 'मोरपंख और स्याही',
    lines: [
      'झरोखे से झरती सुनहरी सी शाम,',
      'ताम्रपत्र पर ठहरे हर एक कलाम,',
      'जो राज़ रखे हों बंद संदूक़ों में,',
      'इजाज़त से खुलें वे सुंदर पैग़ाम।',
    ],
    note: 'टिप्पणी: धीरे पढ़ें — दरबारी लय बनाए रखें।',
  },
  {
    script: 'ગુજરાતી',
    label: 'રાજસભા • કાવ્ય',
    title: 'મોરપંખની કલમ',
    lines: [
      'મહેલના ઝરૂખે દીવડાનો ઉજાસ,',
      'ભોજપત્ર પર ઉતરે મનની મિઠાસ,',
      'સભામાં ગુંજે કવિતની સુવાસ,',
      'કલમની અણીએ જીવંત ઈતિહાસ.',
    ],
    note: 'નોંધ: દરેક દોહામાં હળવો વિરામ.',
  },
];

const HOME_FEATURED_SHAYARI = [
  'स्वपन सलोना अति अलौकिक चंद्र सा बदन तुम्हारा प्रिय',
  'मृगनैनी तुम अनंत अनूपा चित्त चाहे आत्म आलिंगन प्रिय',
  'केश जनो सरसों की बाली मोहे भ्रमित कर जाती है',
  'अधर तिहारे अत्यंत निराले ये नेत्र कुछ कहना चाहती है',
  'द्वारपट खोलो इन आँखो का ये मन चाह है आरक्षण प्रिय',
  'स्वपन सलोना अति अलौकिक चंद्र सा बदन तुम्हारा प्रिय',
];

export default function HomePage() {
  const { isAuthenticated } = useAuth();
  const [feed, setFeed] = useState(null);
  const [loading, setLoading] = useState(true);
  const [specimenIdx, setSpecimenIdx] = useState(0);

  useEffect(() => {
    poemsApi
      .getHomeFeed()
      .then((res) => setFeed(res.data?.data ?? null))
      .catch(() => { })
      .finally(() => setLoading(false));
  }, []);

  const activeSpecimen = FOLIO_SPECIMENS[specimenIdx];

  return (
    <div className="space-y-14 pb-16 sm:space-y-16">
      {/* Grand Raja-Maharaja Darbar Hero Section */}
      <section className="relative overflow-hidden border-b-2 border-[#C8A569]/80 bg-[#25130A] py-12 text-[#FAF0D7] dark:border-[#4F3920] sm:py-20">
        <img
          src={heroRoyalDarbarImg}
          alt=""
          aria-hidden="true"
          className="pointer-events-none absolute inset-0 h-full w-full object-cover object-right opacity-85"
        />
        {/* Rich sepia-mahogany gradient scrim keeping left headline crisp while palace arches, diya & peacock quill glow vividly on the right */}
        <div
          aria-hidden="true"
          className="pointer-events-none absolute inset-0 bg-gradient-to-r from-[#1A0D07]/95 via-[#24130A]/82 to-[#1A0D07]/35"
        />

        <div className="relative mx-auto grid grid-cols-1 max-w-7xl items-center gap-10 px-4 sm:px-6 lg:grid-cols-12 lg:gap-12">
          {/* Left: Royal Scroll Proclamation */}
          <div className="min-w-0 lg:col-span-7">
            <div className="mb-4 inline-flex items-center gap-2 rounded-full border border-[#D99B38]/55 bg-black/40 px-4 py-1 text-[11px] font-semibold uppercase tracking-[0.22em] text-[#F1CF84] backdrop-blur-sm">
              <ScrollText className="h-3.5 w-3.5 text-[#D99B38]" />
              Shahi Sabha • Kavya • Shayari • Gazals • Chronicles
            </div>

            <h1 className="font-display text-4xl font-bold leading-[1.1] text-[#FCF3DE] drop-shadow-sm sm:text-5xl lg:text-6xl">
              Every Word Has a Story. Every Story Deserves to Be Heard.
            </h1>

            <p className="font-poetry mt-5 max-w-2xl text-base leading-relaxed text-[#EAD8B5] sm:text-lg">
              Step into a timeless royal sanctuary crafted for poets and writers in English, हिन्दी, and ગુજરાતી.
              Proclaim verses to the open Sabha, pass sealed links to trusted companions, or guard private manuscripts with explicit permission.
            </p>

            <div className="mt-8 flex flex-wrap gap-3">
              <Link
                to="/explore"
                className="inline-flex items-center gap-2 rounded-full border border-[#D99B38] bg-gradient-to-r from-[#8A1F1F] to-[#651313] px-6 py-3 text-sm font-semibold text-[#FCF3DE] shadow-[0_6px_22px_rgba(0,0,0,0.4)] transition-all hover:-translate-y-0.5 hover:brightness-110"
              >
                <BookOpen className="h-4 w-4 text-[#F1CF84]" />
                Enter the Anthology
              </Link>
              {isAuthenticated ? (
                <Link
                  to="/dashboard/write"
                  className="inline-flex items-center gap-2 rounded-full border border-[#D99B38]/65 bg-black/45 px-6 py-3 text-sm font-semibold text-[#F6E6C4] backdrop-blur-sm transition-colors hover:bg-black/65"
                >
                  <Feather className="h-4 w-4 text-[#F1CF84]" />
                  Open Writing Desk
                </Link>
              ) : (
                <Link
                  to="/register"
                  className="inline-flex items-center gap-2 rounded-full border border-[#D99B38]/65 bg-black/45 px-6 py-3 text-sm font-semibold text-[#F6E6C4] backdrop-blur-sm transition-colors hover:bg-black/65"
                >
                  <Feather className="h-4 w-4 text-[#F1CF84]" />
                  Claim Your Royal Quill
                </Link>
              )}
            </div>

            <div className="mt-8 flex flex-wrap items-center gap-2">
              <span className="text-xs font-semibold uppercase tracking-wider text-[#D9BE91]">Scroll forms:</span>
              {CONTENT_TYPES.map((ct) => (
                <Link
                  key={ct.value}
                  to={`/explore?contentType=${ct.value}`}
                  className="rounded-full border border-[#D99B38]/40 bg-black/40 px-3 py-1 text-xs font-medium text-[#F4E4C1] backdrop-blur-sm transition-colors hover:border-[#F1CF84] hover:text-[#F1CF84]"
                >
                  {ct.label}
                </Link>
              ))}
            </div>
          </div>

          {/* Right: Aged Manuscript Script Specimen Scroll */}
          <div className="min-w-0 lg:col-span-5">
            <div className="relative mx-auto max-w-md lg:max-w-none">
              <div
                aria-hidden="true"
                className="absolute inset-0 translate-x-2.5 translate-y-2.5 rotate-1 rounded-3xl border border-[#C8A569]/70 bg-[#E6D0A3]/85"
              />

              <div className="relative rounded-3xl border-2 border-[#C8A569] bg-[#F7ECCE]/96 p-6 text-[#2A180B] shadow-[0_20px_50px_rgba(0,0,0,0.45)] backdrop-blur-md dark:border-[#6A4E29] dark:bg-[#1E1510]/96 dark:text-[#F2E4C6] sm:p-7">
                <div className="flex flex-wrap items-center justify-between gap-2 border-b border-[#C8A569]/55 pb-3 dark:border-[#4B3621]">
                  <span className="font-royal text-[11px] font-bold uppercase tracking-widest text-[#7C1B1B] dark:text-[#E8C678]">
                    Bhojpatra Specimen
                  </span>
                  <div className="flex gap-1 rounded-full border border-[#C8A569]/60 bg-[#EAD7AF] p-0.5 dark:border-[#4B3621] dark:bg-[#140E0A]">
                    {FOLIO_SPECIMENS.map((item, idx) => (
                      <button
                        key={item.script}
                        type="button"
                        onClick={() => setSpecimenIdx(idx)}
                        className={`rounded-full px-2.5 py-0.5 text-[11px] font-semibold transition-colors ${specimenIdx === idx
                          ? 'bg-[#7C1B1B] text-[#FCF3DE] dark:bg-[#D99B38] dark:text-[#1A0E07]'
                          : 'text-[#5E4226] hover:text-[#2A180B] dark:text-[#C4AC86] dark:hover:text-white'
                          }`}
                      >
                        {item.script}
                      </button>
                    ))}
                  </div>
                </div>

                <div className="mt-4">
                  <div className="text-[11px] font-semibold text-[#7C1B1B] dark:text-[#D99B38]">
                    {activeSpecimen.label}
                  </div>
                  <h2 className="font-display mt-1 text-2xl font-bold sm:text-3xl">{activeSpecimen.title}</h2>

                  <div className="font-poetry mt-4 space-y-1.5 border-l-2 border-[#B3822B]/65 pl-4 text-sm leading-relaxed text-[#3D2612] dark:border-[#D99B38]/55 dark:text-[#EAE0CA] sm:text-[15px]">
                    {activeSpecimen.lines.map((line) => (
                      <p key={line}>{line}</p>
                    ))}
                  </div>

                  <div className="mt-5 flex items-center justify-between gap-2 border-t border-dashed border-[#C8A569]/70 pt-3 text-[11px] italic text-[#6D4F30] dark:border-[#4B3621] dark:text-[#B89D74]">
                    <span>{activeSpecimen.note}</span>
                    <span className="not-italic text-base text-[#7C1B1B] dark:text-[#D99B38]">❈</span>
                  </div>
                </div>
              </div>
            </div>
          </div>
        </div>
      </section>

      <div className="mx-auto max-w-7xl space-y-14 px-4 sm:space-y-16 sm:px-6">
        {/* Visitor Shayari Handmade Wooden-Dowel Scroll (Shayari Only) */}
        <section aria-label="Featured Shayari">
          <HandmadeScrollSheet showHeart seed={11} className="mx-auto max-w-xl">
            <div className="text-center">
              <div className="mb-4 flex items-center justify-center gap-2 text-xs tracking-[0.35em] text-[#8C5A16]" aria-hidden="true">
                <span className="h-px w-8 bg-[#A87528]/60" />
                <span>❈</span>
                <span className="h-px w-8 bg-[#A87528]/60" />
              </div>
              <div className="font-poetry space-y-3 text-base leading-[1.85] text-[#2A1608] sm:space-y-4 sm:text-lg sm:leading-[1.95]">
                {HOME_FEATURED_SHAYARI.map((verse, idx) => (
                  <p key={idx}>{verse}</p>
                ))}
              </div>
              <div className="mt-5 flex items-center justify-center gap-2 text-sm text-[#8C5A16]" aria-hidden="true">
                <span>❧</span>
                <span className="text-xs">❈</span>
              </div>
            </div>
          </HandmadeScrollSheet>
        </section>

        {/* Explore Categories */}
        {feed?.categories?.length > 0 && (
          <section>
            <div className="mb-6 flex flex-wrap items-baseline justify-between gap-2">
              <div className="flex items-center gap-2">
                <Compass className="h-5 w-5 text-[#7C1B1B] dark:text-[#D99B38]" />
                <h2 className="font-display text-2xl font-bold sm:text-3xl">Explore Royal Genres</h2>
              </div>
              <Link to="/categories" className="inline-flex items-center gap-1 text-sm font-semibold text-[#7C1B1B] hover:underline dark:text-[#E8C678]">
                View all <ArrowRight className="h-4 w-4" />
              </Link>
            </div>
            <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
              {feed.categories.slice(0, 8).map((cat, idx) => (
                <Link
                  key={cat.id}
                  to={`/explore?category=${encodeURIComponent(cat.slug)}`}
                  className="group rounded-2xl border border-[#C8A569] bg-[#F7ECCE]/92 p-5 shadow-xs transition-all hover:-translate-y-0.5 hover:border-[#7C1B1B] hover:shadow-md dark:border-[#4B3621] dark:bg-[#1E1510]/92 dark:hover:border-[#D99B38]"
                >
                  <div className="flex items-center justify-between">
                    <div className="font-display text-xl font-bold group-hover:text-[#7C1B1B] dark:group-hover:text-[#E8C678]">{cat.name}</div>
                    <span className="font-royal text-xs font-semibold text-[#B3822B] dark:text-[#D99B38]">
                      {String(idx + 1).padStart(2, '0')}
                    </span>
                  </div>
                  <p className="font-poetry mt-1 line-clamp-2 text-xs text-[#5E4226] dark:text-[#C4AC86]">{cat.description}</p>
                  <div className="mt-3 text-xs font-semibold text-[#7C1B1B] dark:text-[#E8C678]">
                    {cat.publicPoemCount} published {cat.publicPoemCount === 1 ? 'piece' : 'pieces'}
                  </div>
                </Link>
              ))}
            </div>
          </section>
        )}

        {/* Featured Poems */}
        <section>
          <div className="mb-6 flex flex-wrap items-baseline justify-between gap-2">
            <h2 className="font-display text-2xl font-bold sm:text-3xl">Featured Royal Verses</h2>
            <Link to="/explore?sortBy=popular" className="inline-flex items-center gap-1 text-sm font-semibold text-[#7C1B1B] hover:underline dark:text-[#E8C678]">
              Browse more <ArrowRight className="h-4 w-4" />
            </Link>
          </div>
          {loading ? (
            <CardGridSkeleton count={4} columnsClass="md:grid-cols-2" />
          ) : feed?.featuredPoems?.length > 0 ? (
            <div className="grid grid-cols-1 gap-6 md:grid-cols-2 lg:grid-cols-3">
              {feed.featuredPoems.map((poem) => (
                <PoemCard key={poem.id} poem={poem} />
              ))}
            </div>
          ) : (
            <EmptyState
              icon={Feather}
              title="Inscribe the First Scroll"
              description="No public poems have been proclaimed in the Sabha yet. Share your first kavita, shayari, or reflection."
              actionLabel={isAuthenticated ? 'Write the First Poem' : 'Join KavyaVerse'}
              actionTo={isAuthenticated ? '/dashboard/write' : '/register'}
            />
          )}
        </section>

        {/* Recently Published */}
        {feed?.recentPoems?.length > 0 && (
          <section>
            <div className="mb-6 flex flex-wrap items-baseline justify-between gap-2">
              <h2 className="font-display text-2xl font-bold sm:text-3xl">Recently Unfolded</h2>
              <Link to="/explore?sortBy=newest" className="inline-flex items-center gap-1 text-sm font-semibold text-[#7C1B1B] hover:underline dark:text-[#E8C678]">
                All latest <ArrowRight className="h-4 w-4" />
              </Link>
            </div>
            <div className="grid grid-cols-1 gap-6 md:grid-cols-2 lg:grid-cols-3">
              {feed.recentPoems.map((poem) => (
                <PoemCard key={poem.id} poem={poem} />
              ))}
            </div>
          </section>
        )}

        {/* Trending Poems */}
        {feed?.trendingPoems?.length > 0 && (
          <section>
            <div className="mb-6 flex flex-wrap items-baseline justify-between gap-2">
              <div className="flex items-center gap-2">
                <Flame className="h-5 w-5 text-[#B3822B] dark:text-[#D99B38]" />
                <h2 className="font-display text-2xl font-bold sm:text-3xl">Most Celebrated Verses</h2>
              </div>
              <Link to="/explore?sortBy=trending" className="inline-flex items-center gap-1 text-sm font-semibold text-[#7C1B1B] hover:underline dark:text-[#E8C678]">
                See trending <ArrowRight className="h-4 w-4" />
              </Link>
            </div>
            <div className="grid grid-cols-1 gap-6 md:grid-cols-2 lg:grid-cols-3">
              {feed.trendingPoems.map((poem) => (
                <PoemCard key={poem.id} poem={poem} />
              ))}
            </div>
          </section>
        )}

        {/* Latest Thoughts */}
        {feed?.latestThoughts?.length > 0 && (
          <section>
            <div className="mb-6 flex flex-wrap items-baseline justify-between gap-2">
              <div className="flex items-center gap-2">
                <Quote className="h-5 w-5 text-[#7C1B1B] dark:text-[#D99B38]" />
                <h2 className="font-display text-2xl font-bold sm:text-3xl">Latest Thoughts &amp; Epigrams</h2>
              </div>
              <Link to="/thoughts" className="inline-flex items-center gap-1 text-sm font-semibold text-[#7C1B1B] hover:underline dark:text-[#E8C678]">
                Explore thoughts <ArrowRight className="h-4 w-4" />
              </Link>
            </div>
            <div className="grid grid-cols-1 gap-6 md:grid-cols-2 lg:grid-cols-3">
              {feed.latestThoughts.map((poem) => (
                <PoemCard key={poem.id} poem={poem} />
              ))}
            </div>
          </section>
        )}

        {/* Popular Writers */}
        {feed?.popularWriters?.length > 0 && (
          <section>
            <div className="mb-6 flex flex-wrap items-baseline justify-between gap-2">
              <div className="flex items-center gap-2">
                <Users className="h-5 w-5 text-[#7C1B1B] dark:text-[#D99B38]" />
                <h2 className="font-display text-2xl font-bold sm:text-3xl">Sabha Poets &amp; Chroniclers</h2>
              </div>
              <Link to="/authors" className="inline-flex items-center gap-1 text-sm font-semibold text-[#7C1B1B] hover:underline dark:text-[#E8C678]">
                All authors <ArrowRight className="h-4 w-4" />
              </Link>
            </div>
            <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-3">
              {feed.popularWriters.map((writer) => (
                <Link
                  key={writer.id}
                  to={`/writers/${writer.username}`}
                  className="flex items-center gap-4 rounded-2xl border border-[#C8A569] bg-[#F7ECCE]/92 p-5 shadow-xs transition-all hover:border-[#7C1B1B] hover:shadow-md dark:border-[#4B3621] dark:bg-[#1E1510]/92 dark:hover:border-[#D99B38]"
                >
                  <UserAvatar src={writer.profilePictureUrl} name={writer.fullName} size="lg" />
                  <div className="min-w-0 flex-1">
                    <div className="truncate font-display text-xl font-bold">{writer.fullName}</div>
                    <div className="truncate text-xs font-medium text-[#7C1B1B] dark:text-[#E8C678]">@{writer.username}</div>
                    <div className="mt-1.5 text-xs text-[#6E4F30] dark:text-[#C4AC86]">
                      {writer.publicPoemCount} poems • {writer.followersCount} followers
                    </div>
                  </div>
                </Link>
              ))}
            </div>
          </section>
        )}

        {/* Join Writing Community with Antique Script Artwork Backdrop */}
        <section className="relative overflow-hidden rounded-3xl border-2 border-[#C8A569] bg-[#36150E] p-7 text-[#FAF0D7] shadow-[0_14px_38px_rgba(42,24,11,0.28)] sm:p-12">
          <img
            src={antiqueScrollImg}
            alt=""
            aria-hidden="true"
            className="pointer-events-none absolute inset-0 h-full w-full object-cover opacity-30"
          />
          <div
            aria-hidden="true"
            className="pointer-events-none absolute inset-0 bg-gradient-to-r from-[#2B100A]/92 via-[#421912]/80 to-[#2B100A]/75"
          />
          <div className="relative flex flex-col items-start justify-between gap-6 md:flex-row md:items-center">
            <div className="max-w-2xl">
              <div className="font-royal mb-2 text-[11px] font-semibold uppercase tracking-[0.26em] text-[#F1CF84]">
                ❈ Royal Fellowship of Ink ❈
              </div>
              <h2 className="font-display text-3xl font-bold text-[#FCF3DE] sm:text-4xl">Join Our Writing Community</h2>
              <p className="font-poetry mt-2 text-sm leading-relaxed text-[#EAD8B5] sm:text-base">
                Draft freely in private, pass sealed scrolls to trusted readers, or proclaim your best kavita and shayari to the Sabha.
              </p>
            </div>
            <Link
              to={isAuthenticated ? '/dashboard/write' : '/register'}
              className="shrink-0 rounded-full border border-[#F1CF84] bg-[#F7ECCE] px-6 py-3 text-sm font-semibold text-[#5E1212] shadow-sm transition-colors hover:bg-white"
            >
              {isAuthenticated ? 'Open Writing Chamber' : 'Create Free Account'}
            </Link>
          </div>
        </section>
      </div>
    </div>
  );
}
