import { useEffect, useState } from 'react';

export default function UserAvatar({ src, name = 'User', size = 'md' }) {
  const [imgFailed, setImgFailed] = useState(false);

  useEffect(() => {
    setImgFailed(false);
  }, [src]);

  const sizes = {
    sm: 'h-8 w-8 text-xs',
    md: 'h-10 w-10 text-sm',
    lg: 'h-16 w-16 text-xl',
    xl: 'h-24 w-24 text-2xl',
  };

  const initials = name
    .split(' ')
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]?.toUpperCase())
    .join('') || 'K';

  if (src && !imgFailed) {
    return (
      <img
        src={src}
        alt={name}
        onError={() => setImgFailed(true)}
        className={`${sizes[size] || sizes.md} rounded-full border-2 border-[#C8A569] object-cover dark:border-[#5A4223]`}
      />
    );
  }

  return (
    <div
      className={`${sizes[size] || sizes.md} flex shrink-0 items-center justify-center rounded-full border border-[#B3822B]/45 bg-[#7C1B1B]/12 font-semibold text-[#7C1B1B] dark:border-[#5A4223] dark:bg-[#D99B38]/20 dark:text-[#E8C678]`}
    >
      {initials}
    </div>
  );
}
