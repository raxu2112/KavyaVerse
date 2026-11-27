import { Link } from 'react-router-dom';
import { Feather } from 'lucide-react';

export default function EmptyState({
  icon: Icon = Feather,
  title,
  description,
  actionLabel,
  actionTo,
  onAction,
}) {
  return (
    <div className="rounded-3xl border-2 border-dashed border-[#C8A569] bg-[#F7ECCE]/80 px-6 py-12 text-center dark:border-[#5A4223] dark:bg-[#1E1510]/80">
      <div className="mx-auto flex h-12 w-12 items-center justify-center rounded-2xl border border-[#C8A569]/70 bg-[#7C1B1B]/10 text-[#7C1B1B] dark:border-[#5A4223] dark:bg-[#D99B38]/15 dark:text-[#E8C678]">
        <Icon className="h-6 w-6" />
      </div>
      {title && <h3 className="font-display mt-4 text-2xl font-bold">{title}</h3>}
      {description && (
        <p className="font-poetry mx-auto mt-2 max-w-md text-sm text-[#5E4226] dark:text-[#C4AC86]">{description}</p>
      )}
      {actionLabel && actionTo && (
        <Link
          to={actionTo}
          className="mt-5 inline-flex items-center justify-center rounded-full border border-[#B3822B] bg-[#7C1B1B] px-5 py-2 text-xs font-semibold text-[#FCF3DE] hover:brightness-110"
        >
          {actionLabel}
        </Link>
      )}
      {actionLabel && onAction && !actionTo && (
        <button
          type="button"
          onClick={onAction}
          className="mt-5 inline-flex items-center justify-center rounded-full border border-[#B3822B] bg-[#7C1B1B] px-5 py-2 text-xs font-semibold text-[#FCF3DE] hover:brightness-110"
        >
          {actionLabel}
        </button>
      )}
    </div>
  );
}
