import { Link } from 'react-router-dom';
import { Clock, Eye, Feather, Heart, MessageCircle, Quote } from 'lucide-react';
import { getContentTypeLabel } from '../../utils/poemConstants';
import UserAvatar from '../common/UserAvatar';
import HandmadeScrollSheet from './HandmadeScrollSheet';

/**
 * Displays any literary work (Kavita, Shayari, Thought, Quote, Story, Article)
 * typeset onto an unrolled handmade wooden-dowel cotton parchment letter scroll.
 */
export default function PoemCard({ poem }) {
  const isQuoteLike = poem.contentType === 3 || poem.contentType === 4;
  const contentTypeLabel = getContentTypeLabel(poem.contentType);

  return (
    <article className="group min-w-0 h-full transition-transform duration-300 hover:-translate-y-1">
      <HandmadeScrollSheet compact showCrest seed={((poem?.id || 1) % 19) + 1} className="h-full min-h-[400px] sm:min-h-[430px]">
        <div className="min-w-0">
          {poem.coverImageUrl && (
            <Link
              to={`/poems/${poem.slug}`}
              className="mb-3 block aspect-[16/9] overflow-hidden rounded-xl border border-[#A87528]/55 bg-[#DFCA9F] shadow-sm"
            >
              <img
                src={poem.coverImageUrl}
                alt={poem.title}
                loading="lazy"
                className="h-full w-full object-cover transition-transform duration-500 group-hover:scale-105"
              />
            </Link>
          )}

          <div className="mb-2.5 flex flex-wrap items-center justify-center gap-1.5 text-[11px]">
            <span className="inline-flex items-center gap-1 rounded-full border border-[#8C5A16]/40 bg-[#B98426]/15 px-2.5 py-0.5 font-semibold text-[#6D470C]">
              {isQuoteLike ? <Quote className="h-2.5 w-2.5" /> : <Feather className="h-2.5 w-2.5" />}
              {contentTypeLabel}
            </span>
            <span className="rounded-full border border-[#A87528]/45 bg-[#F8E7B9]/75 px-2.5 py-0.5 font-medium text-[#4D3219]">
              {poem.language}
            </span>
            {poem.categoryName && (
              <Link
                to={`/explore?category=${encodeURIComponent(poem.categorySlug)}`}
                className="max-w-full truncate rounded-full border border-[#A87528]/35 bg-[#F8E7B9]/45 px-2.5 py-0.5 text-[10px] font-medium text-[#5E3D18] hover:text-[#7C1B1B]"
              >
                {poem.categoryName}
              </Link>
            )}
          </div>

          <Link to={`/poems/${poem.slug}`} className="block text-center">
            <h3 className="font-display line-clamp-2 break-words text-lg font-bold leading-snug text-[#2A1608] transition-colors group-hover:text-[#7C1B1B] sm:text-xl">
              {poem.title}
            </h3>

            <div className="my-2 flex items-center justify-center gap-2 text-[10px] tracking-[0.28em] text-[#8C5A16]" aria-hidden="true">
              <span className="h-px w-6 bg-[#A87528]/60" />
              <span>❈</span>
              <span className="h-px w-6 bg-[#A87528]/60" />
            </div>

            <p className="font-poetry line-clamp-5 break-words whitespace-pre-line text-[13px] leading-[1.75] text-[#351D0C] sm:text-sm">
              {poem.excerpt}
            </p>
          </Link>

          {poem.tags?.length > 0 && (
            <div className="mt-3 flex flex-wrap justify-center gap-1">
              {poem.tags.slice(0, 3).map((tag) => (
                <Link
                  key={tag}
                  to={`/explore?tag=${encodeURIComponent(tag)}`}
                  className="rounded border border-[#A87528]/45 bg-[#F8E7B9]/65 px-1.5 py-0.5 text-[10px] font-medium text-[#4D3219] hover:text-[#7C1B1B]"
                >
                  #{tag}
                </Link>
              ))}
            </div>
          )}
        </div>

        <div className="mt-4 border-t border-dashed border-[#A87528]/55 pt-2.5">
          <div className="flex flex-wrap items-center justify-between gap-2 text-[11px] text-[#4D3219]">
            <Link
              to={`/writers/${poem.author?.username}`}
              className="flex min-w-0 items-center gap-1.5 font-medium hover:text-[#7C1B1B]"
            >
              <UserAvatar src={poem.author?.profilePictureUrl} name={poem.author?.fullName} size="sm" />
              <span className="max-w-[115px] truncate font-poetry italic">— {poem.author?.fullName}</span>
            </Link>

            <div className="flex shrink-0 items-center gap-2 text-[10px]">
              <span className="inline-flex items-center gap-0.5" title="Reading time">
                <Clock className="h-3 w-3" /> {poem.readingTimeMinutes}m
              </span>
              <span className="inline-flex items-center gap-0.5" title="Views">
                <Eye className="h-3 w-3" /> {poem.viewCount}
              </span>
              <span className="inline-flex items-center gap-0.5" title="Likes">
                <Heart className="h-3 w-3" /> {poem.likeCount}
              </span>
              <span className="inline-flex items-center gap-0.5" title="Comments">
                <MessageCircle className="h-3 w-3" /> {poem.commentCount}
              </span>
            </div>
          </div>
        </div>
      </HandmadeScrollSheet>
    </article>
  );
}
