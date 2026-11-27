import { Link } from 'react-router-dom';
import { Feather } from 'lucide-react';
import { useAuth } from '../../context/AuthContext';

export default function Footer() {
  const { isAuthenticated } = useAuth();

  return (
    <footer className="border-t-2 border-[#C8A569]/75 bg-[#F2E2BF]/92 py-10 backdrop-blur-sm dark:border-[#4F3920] dark:bg-[#17100B]/95 sm:py-12">
      <div className="mx-auto w-full max-w-7xl px-4 sm:px-6">
        <div className="mb-8 flex items-center justify-center gap-3 text-center text-[10px] font-semibold uppercase tracking-[0.14em] text-[#7C1B1B] dark:text-[#D99B38] sm:text-[11px] sm:tracking-[0.26em]">
          <span className="h-px flex-1 bg-[#C8A569]/65 dark:bg-[#4F3920]" />
          <span className="min-w-0">❈ Royal House of Verse &amp; Chronicles ❈</span>
          <span className="h-px flex-1 bg-[#C8A569]/65 dark:bg-[#4F3920]" />
        </div>

        <div className="grid grid-cols-1 gap-8 sm:grid-cols-2 lg:grid-cols-4">
          <div>
            <Link to="/" className="inline-flex items-center gap-2.5">
              <div className="flex h-8 w-8 items-center justify-center rounded-xl border border-[#D4AF6A] bg-gradient-to-br from-[#7C1B1B] to-[#4E1010] text-[#FCF3DE]">
                <Feather className="h-4 w-4" />
              </div>
              <span className="font-royal text-xl font-bold tracking-wider">KavyaVerse</span>
            </Link>
            <p className="font-poetry mt-3 text-sm leading-relaxed text-[#5E4226] dark:text-[#C4AC86]">
              Every Word Has a Story. Every Story Deserves to Be Heard. A royal sanctuary for poets, shayars, and chroniclers.
            </p>
          </div>

          <div>
            <h3 className="text-xs font-semibold uppercase tracking-wider text-[#7C1B1B] dark:text-[#D99B38]">Discover Scrolls</h3>
            <ul className="mt-3 space-y-2 text-sm">
              {/*<li><Link to="/explore" className="transition-colors hover:text-[#7C1B1B] dark:hover:text-[#E8C678]">Explore Poems</Link></li>*/}
              <li><Link to="/shayari" className="transition-colors hover:text-[#7C1B1B] dark:hover:text-[#E8C678]">Explore Shayari</Link></li>
              {/*<li><Link to="/thoughts" className="transition-colors hover:text-[#7C1B1B] dark:hover:text-[#E8C678]">Thoughts &amp; Quotes</Link></li>*/}
              {/*<li><Link to="/categories" className="transition-colors hover:text-[#7C1B1B] dark:hover:text-[#E8C678]">Categories</Link></li>*/}
              <li><Link to="/authors" className="transition-colors hover:text-[#7C1B1B] dark:hover:text-[#E8C678]">Authors</Link></li>
            </ul>
          </div>

          <div>
            <h3 className="text-xs font-semibold uppercase tracking-wider text-[#7C1B1B] dark:text-[#D99B38]">Royal Court</h3>
            <ul className="mt-3 space-y-2 text-sm">
              <li>
                <Link
                  to={isAuthenticated ? '/dashboard' : '/register'}
                  className="transition-colors hover:text-[#7C1B1B] dark:hover:text-[#E8C678]"
                >
                  {isAuthenticated ? 'Writer Studio' : 'Claim Your Quill'}
                </Link>
              </li>
              <li><Link to="/about" className="transition-colors hover:text-[#7C1B1B] dark:hover:text-[#E8C678]">About Us</Link></li>
              <li><Link to="/contact" className="transition-colors hover:text-[#7C1B1B] dark:hover:text-[#E8C678]">Contact Us</Link></li>
              <li><Link to="/privacy-policy" className="transition-colors hover:text-[#7C1B1B] dark:hover:text-[#E8C678]">Privacy Policy</Link></li>
              <li><Link to="/terms" className="transition-colors hover:text-[#7C1B1B] dark:hover:text-[#E8C678]">Terms &amp; Conditions</Link></li>
            </ul>
          </div>

          <div>
            <h3 className="text-xs font-semibold uppercase tracking-wider text-[#7C1B1B] dark:text-[#D99B38]">Sacred Scripts</h3>
            <p className="font-poetry mt-3 text-sm leading-relaxed text-[#5E4226] dark:text-[#C4AC86]">
              English • हिन्दी (देवनागरी) • ગુજરાતી (ગુજરાતી લિપિ)
            </p>
            <p className="mt-2 text-xs italic text-[#7A5B3A] dark:text-[#A48A64]">
              Sealed in walnut ink &amp; antique parchment.
            </p>
          </div>
        </div>

        <div className="mt-10 border-t border-[#C8A569]/55 pt-6 text-center text-xs text-[#6E4F30] dark:border-[#4F3920] dark:text-[#A48A64]">
          © {new Date().getFullYear()} KavyaVerse Royal Literary Sabha.
        </div>
      </div>
    </footer>
  );
}
