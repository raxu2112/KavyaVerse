import { useCallback, useEffect, useLayoutEffect, useRef, useState } from 'react';

/**
 * Compact 56deg-angled Peacock Feather Quill (Morpankh Kalam) sized so the
 * writing nib touches the exact text baseline inside the textbox while the stem,
 * silver floral clasp, and peacock ocellus eye stay neatly within the box.
 */
export function PeacockQuillSvg({ className = '' }) {
  return (
    <svg
      viewBox="0 0 112 72"
      fill="none"
      xmlns="http://www.w3.org/2000/svg"
      className={className}
      aria-hidden="true"
    >
      {/* Rotate 56deg clockwise around nib point (6, 68) */}
      <g transform="rotate(56 6 68)">
        {/* Crisp translucent writing nib tip touching (6, 68) */}
        <path d="M6 68 L3.2 58 L8.8 58 Z" fill="url(#quillTipGrad)" stroke="#5A3F1A" strokeWidth="0.65" />
        <circle cx="6" cy="67" r="0.85" fill="#2A180B" />

        {/* Slender black pen stem */}
        <rect x="4.3" y="27" width="3.4" height="31.5" rx="1.4" fill="url(#stemGrad)" />
        <line x1="5.3" y1="28" x2="5.3" y2="57" stroke="rgba(255,255,255,0.28)" strokeWidth="0.7" strokeLinecap="round" />

        {/* Ornate antique silver floral ferrule clasp */}
        <g>
          <rect x="2.6" y="23" width="6.8" height="4.4" rx="1.5" fill="url(#silverClasp)" stroke="#5B616A" strokeWidth="0.55" />
          <circle cx="6" cy="25.2" r="1.2" fill="#F8FAFC" stroke="#64748B" strokeWidth="0.45" />
          <circle cx="4" cy="25.2" r="0.75" fill="#CBD5E1" />
          <circle cx="8" cy="25.2" r="0.75" fill="#CBD5E1" />
        </g>

        {/* Feather spine (rachis) inside crown */}
        <path d="M6 23.5 Q6.4 0 6 -27" stroke="#D9C38E" strokeWidth="1.2" strokeLinecap="round" />

        {/* Radiating olive-gold-bronze feather barbs */}
        <g strokeLinecap="round" opacity="0.96">
          <path d="M6 21 Q-4 14 -8 4" stroke="#4D5D28" strokeWidth="1.05" />
          <path d="M6 21 Q16 14 20 4" stroke="#4D5D28" strokeWidth="1.05" />
          <path d="M6 16 Q-7 7 -11 -4" stroke="#3F5022" strokeWidth="1.05" />
          <path d="M6 16 Q19 7 23 -4" stroke="#3F5022" strokeWidth="1.05" />
          <path d="M6 11 Q-9 0 -13 -12" stroke="#687231" strokeWidth="1" />
          <path d="M6 11 Q21 0 25 -12" stroke="#687231" strokeWidth="1" />
          <path d="M6 5 Q-9 -7 -13 -20" stroke="#7A6B2E" strokeWidth="1" />
          <path d="M6 5 Q21 -7 25 -20" stroke="#7A6B2E" strokeWidth="1" />
          <path d="M6 -1 Q-8 -14 -10 -26" stroke="#4D5E29" strokeWidth="0.95" />
          <path d="M6 -1 Q20 -14 22 -26" stroke="#4D5E29" strokeWidth="0.95" />
          <path d="M6 -7 Q-5 -20 -6 -32" stroke="#857536" strokeWidth="0.95" />
          <path d="M6 -7 Q17 -20 18 -32" stroke="#857536" strokeWidth="0.95" />
          <path d="M6 -14 Q-1 -26 0 -36" stroke="#3B5326" strokeWidth="0.9" />
          <path d="M6 -14 Q13 -26 12 -36" stroke="#3B5326" strokeWidth="0.9" />
        </g>

        {/* Iridescent Peacock Eye (Morpankh Ocellus) */}
        <g transform="translate(6, -13)">
          <ellipse cx="0" cy="0" rx="8.8" ry="11.2" fill="url(#peacockCopper)" />
          <ellipse cx="0" cy="-0.4" rx="6.8" ry="8.6" fill="url(#peacockEmerald)" />
          <ellipse cx="0" cy="-0.5" rx="4.7" ry="6" fill="url(#peacockBlue)" />
          <path
            d="M0 3.8 C-3 3.1 -3.6 -1.3 -1.6 -3.1 C-0.6 -3.9 0 -2.6 0 -2 C0 -2.6 0.6 -3.9 1.6 -3.1 C3.6 -1.3 3 3.1 0 3.8 Z"
            fill="#0F1436"
          />
          <ellipse cx="-1.8" cy="-2.6" rx="1" ry="1.5" fill="rgba(255,255,255,0.28)" transform="rotate(-15 -1.8 -2.6)" />
        </g>
      </g>

      <defs>
        <linearGradient id="quillTipGrad" x1="3" y1="58" x2="9" y2="68" gradientUnits="userSpaceOnUse">
          <stop offset="0%" stopColor="#F4E6C3" />
          <stop offset="65%" stopColor="#C89B49" />
          <stop offset="100%" stopColor="#5E3A14" />
        </linearGradient>
        <linearGradient id="stemGrad" x1="4" y1="42" x2="8" y2="42" gradientUnits="userSpaceOnUse">
          <stop offset="0%" stopColor="#1B1615" />
          <stop offset="50%" stopColor="#38302E" />
          <stop offset="100%" stopColor="#14100F" />
        </linearGradient>
        <linearGradient id="silverClasp" x1="2.5" y1="25" x2="9.5" y2="25" gradientUnits="userSpaceOnUse">
          <stop offset="0%" stopColor="#94A3B8" />
          <stop offset="50%" stopColor="#F1F5F9" />
          <stop offset="100%" stopColor="#64748B" />
        </linearGradient>
        <radialGradient id="peacockCopper" cx="50%" cy="48%" r="55%">
          <stop offset="0%" stopColor="#D69E4E" />
          <stop offset="70%" stopColor="#8F5E24" />
          <stop offset="100%" stopColor="#5C441E" />
        </radialGradient>
        <radialGradient id="peacockEmerald" cx="50%" cy="45%" r="55%">
          <stop offset="0%" stopColor="#34D399" />
          <stop offset="60%" stopColor="#0D9488" />
          <stop offset="100%" stopColor="#1E5F3E" />
        </radialGradient>
        <radialGradient id="peacockBlue" cx="50%" cy="45%" r="55%">
          <stop offset="0%" stopColor="#3B82F6" />
          <stop offset="65%" stopColor="#1D4ED8" />
          <stop offset="100%" stopColor="#1E3A8A" />
        </radialGradient>
      </defs>
    </svg>
  );
}

function usePenStroke(controlledActive, onFocusField, onBlurField) {
  const [internalActive, setInternalActive] = useState(false);
  const [isWriting, setIsWriting] = useState(false);
  const [strokeTick, setStrokeTick] = useState(0);
  const typingTimerRef = useRef(null);

  const active = controlledActive !== undefined ? Boolean(controlledActive) : internalActive;

  useEffect(() => {
    return () => {
      if (typingTimerRef.current) clearTimeout(typingTimerRef.current);
    };
  }, []);

  const triggerStroke = useCallback(() => {
    setIsWriting(true);
    setStrokeTick((t) => t + 1);
    if (typingTimerRef.current) clearTimeout(typingTimerRef.current);
    typingTimerRef.current = setTimeout(() => {
      setIsWriting(false);
    }, 220);
  }, []);

  const handleFocus = useCallback(
    (e) => {
      if (controlledActive === undefined) setInternalActive(true);
      onFocusField?.(e);
    },
    [controlledActive, onFocusField]
  );

  const handleBlur = useCallback(
    (e) => {
      if (controlledActive === undefined) setInternalActive(false);
      onBlurField?.(e);
    },
    [controlledActive, onBlurField]
  );

  return { active, isWriting, strokeTick, triggerStroke, handleFocus, handleBlur };
}

function QuillInkOverlay({
  leftPx,
  topPx = null,
  bottomPx = 13,
  isWriting,
  strokeTick,
  roundedClass = 'rounded-xl',
  compact = false,
}) {
  const positionStyle =
    topPx !== null
      ? { left: `${leftPx}px`, top: `${topPx}px`, transition: 'left 35ms linear, top 45ms linear' }
      : { left: `${leftPx}px`, bottom: `${bottomPx}px`, transition: 'left 35ms linear' };

  return (
    <div aria-hidden="true" className={`pointer-events-none absolute inset-0 z-20 overflow-hidden ${roundedClass}`}>
      <div style={positionStyle} className="absolute h-0 w-0">
        {isWriting && (
          <span
            key={strokeTick}
            className="animate-ink-splash absolute left-0 top-0 h-2.5 w-2.5 rounded-full bg-[#7C1B1B]/65 dark:bg-[#E2B55A]/80"
          />
        )}
        <div
          key={`pen-${strokeTick}`}
          className={`absolute -bottom-[2px] -left-[2px] origin-bottom-left ${
            compact ? 'h-[30px] w-[46px]' : 'h-[36px] w-[56px]'
          } ${isWriting ? 'animate-pen-write' : 'animate-pen-idle'}`}
        >
          <PeacockQuillSvg className="h-full w-full drop-shadow-[0_2px_4px_rgba(42,24,11,0.28)]" />
        </div>
      </div>
    </div>
  );
}

const INPUT_VARIANT_CLASSES = {
  default: {
    active:
      'border-[#7C1B1B] bg-[#FCF4DF] shadow-[0_0_0_3px_rgba(124,27,27,0.12)] dark:border-[#D99B38] dark:bg-[#231912] dark:shadow-[0_0_0_3px_rgba(217,155,56,0.16)]',
    idle: 'border-[#C8A569] bg-[#F8EED4] hover:border-[#A88240] dark:border-[#4B3621] dark:bg-[#19120D]',
    text: 'text-[#2A180B] placeholder:text-[#7E5E3B]/70 dark:text-[#F2E4C6] dark:placeholder:text-[#A48A64]/65',
    label: 'text-[#4D3219] dark:text-[#D9C096]',
  },
  scroll: {
    active:
      'border-[#8C5A16] bg-[#FFF8E2]/65 shadow-[0_0_0_3px_rgba(140,90,22,0.18)]',
    idle: 'border-[#B68238]/65 bg-[#FFF6DA]/35 hover:border-[#8C5A16]/85',
    text: 'text-[#2A1608] placeholder:text-[#7A5529]/75',
    label: 'text-[#4D3219]',
  },
};

export default function WriterPenInput({
  id,
  label = null,
  labelRight = null,
  type = 'text',
  value = '',
  onChange,
  placeholder,
  required = false,
  autoComplete,
  maxLength,
  min,
  max,
  ariaLabel,
  isActive,
  onFocusField,
  onBlurField,
  onFocus,
  onBlur,
  leftAdornment = null,
  rightAdornment = null,
  isMaskedPassword = false,
  variant = 'default',
  size = 'md',
  roundedClass = 'rounded-xl',
  className = '',
  inputClassName = '',
  showRule = true,
}) {
  const strValue = value === null || value === undefined ? '' : String(value);
  const inputRef = useRef(null);
  const mirrorRef = useRef(null);
  const [caretIndex, setCaretIndex] = useState(strValue.length);
  const [nibLeftPx, setNibLeftPx] = useState(14);

  const { active, isWriting, strokeTick, triggerStroke, handleFocus, handleBlur } = usePenStroke(
    isActive,
    (e) => {
      onFocusField?.(e);
      onFocus?.(e);
    },
    (e) => {
      onBlurField?.(e);
      onBlur?.(e);
    }
  );

  const syncCaret = useCallback(() => {
    const el = inputRef.current;
    if (!el) return;
    const pos = typeof el.selectionStart === 'number' ? el.selectionStart : strValue.length;
    setCaretIndex(pos);
  }, [strValue.length]);

  const updateNibPosition = useCallback(() => {
    const el = inputRef.current;
    const mirror = mirrorRef.current;
    if (!el || !mirror) return;

    const computed = window.getComputedStyle(el);
    mirror.style.font = computed.font;
    mirror.style.letterSpacing = computed.letterSpacing;
    mirror.style.textAlign = 'left';

    const padLeft = parseFloat(computed.paddingLeft) || 14;
    const padRight = parseFloat(computed.paddingRight) || 36;
    const textWidth = mirror.getBoundingClientRect().width;
    const scrollOffset = el.scrollLeft || 0;

    let originX = padLeft;
    if (computed.textAlign === 'center') {
      const innerWidth = Math.max(0, el.clientWidth - padLeft - padRight);
      const savedText = mirror.textContent;
      mirror.textContent = strValue;
      const totalWidth = mirror.getBoundingClientRect().width;
      mirror.textContent = savedText;
      originX = padLeft + Math.max(0, (innerWidth - totalWidth) / 2);
    }

    const rawX = originX + textWidth - scrollOffset;
    const maxX = Math.max(padLeft, el.clientWidth - Math.max(24, padRight - 4));
    setNibLeftPx(Math.max(padLeft, Math.min(rawX, maxX)));
  }, [strValue]);

  useLayoutEffect(() => {
    syncCaret();
  }, [strValue, syncCaret]);

  useLayoutEffect(() => {
    updateNibPosition();
  }, [strValue, caretIndex, isMaskedPassword, type, active, updateNibPosition]);

  useEffect(() => {
    window.addEventListener('resize', updateNibPosition);
    document.fonts?.ready?.then(updateNibPosition).catch(() => {});
    return () => window.removeEventListener('resize', updateNibPosition);
  }, [updateNibPosition]);

  const handleChange = (e) => {
    setCaretIndex(typeof e.target.selectionStart === 'number' ? e.target.selectionStart : e.target.value.length);
    onChange?.(e);
    triggerStroke();
    requestAnimationFrame(updateNibPosition);
  };

  const safeCaret = Math.min(caretIndex, strValue.length);
  const rawSlice = strValue.slice(0, safeCaret);
  const mirrorText = isMaskedPassword && type === 'password' ? '•'.repeat(rawSlice.length) : rawSlice;
  const textFontClass = isMaskedPassword && type === 'password' ? 'font-sans' : 'font-poetry';
  const styles = INPUT_VARIANT_CLASSES[variant] || INPUT_VARIANT_CLASSES.default;
  const paddingClass =
    size === 'sm'
      ? `${leftAdornment ? 'pl-9' : 'pl-3'} ${rightAdornment ? 'pr-10' : 'pr-8'} py-2 text-sm`
      : `${leftAdornment ? 'pl-10' : 'pl-3.5'} ${rightAdornment ? 'pr-12' : 'pr-9'} py-3 text-base`;

  return (
    <div className={`min-w-0 ${label || labelRight ? 'space-y-1.5' : ''} ${className}`}>
      {(label || labelRight) && (
        <div className="flex flex-wrap items-center justify-between gap-x-2 gap-y-1">
          {label && (
            <label className={`font-display text-sm font-bold tracking-wide ${styles.label}`} htmlFor={id}>
              {label}
            </label>
          )}
          {labelRight}
        </div>
      )}

      <div className="relative min-w-0">
        {leftAdornment}

        {/* Clipped DOM text mirror so long typed values never expand mobile layout width */}
        <div aria-hidden="true" className="pointer-events-none absolute inset-0 overflow-hidden">
          <span ref={mirrorRef} className={`${textFontClass} invisible inline-block whitespace-pre`}>
            {mirrorText}
          </span>
        </div>

        <input
          ref={inputRef}
          id={id}
          type={type}
          required={required}
          autoComplete={autoComplete}
          maxLength={maxLength}
          min={min}
          max={max}
          aria-label={ariaLabel}
          value={value}
          onChange={handleChange}
          onFocus={(e) => {
            handleFocus(e);
            syncCaret();
            requestAnimationFrame(updateNibPosition);
          }}
          onBlur={handleBlur}
          onClick={() => {
            syncCaret();
            requestAnimationFrame(updateNibPosition);
          }}
          onKeyUp={() => {
            syncCaret();
            requestAnimationFrame(updateNibPosition);
          }}
          onSelect={() => {
            syncCaret();
            requestAnimationFrame(updateNibPosition);
          }}
          onScroll={updateNibPosition}
          placeholder={placeholder}
          className={`${showRule ? 'paper-ruled-line' : ''} ${textFontClass} w-full min-w-0 border transition-all focus:outline-none ${roundedClass} ${paddingClass} ${styles.text} ${
            active ? styles.active : styles.idle
          } ${inputClassName}`}
        />

        {rightAdornment}

        {active && (
          <QuillInkOverlay
            leftPx={nibLeftPx}
            bottomPx={size === 'sm' ? 9 : 13}
            isWriting={isWriting}
            strokeTick={strokeTick}
            roundedClass={roundedClass}
            compact={size === 'sm'}
          />
        )}
      </div>
    </div>
  );
}

export function WriterPenTextarea({
  id,
  label = null,
  labelRight = null,
  rows = 4,
  value = '',
  onChange,
  placeholder,
  required = false,
  minLength,
  maxLength,
  ariaLabel,
  isActive,
  onFocusField,
  onBlurField,
  onFocus,
  onBlur,
  variant = 'default',
  roundedClass = 'rounded-xl',
  className = '',
  textareaClassName = '',
}) {
  const strValue = value === null || value === undefined ? '' : String(value);
  const textareaRef = useRef(null);
  const mirrorRef = useRef(null);
  const markerRef = useRef(null);
  const [caretIndex, setCaretIndex] = useState(strValue.length);
  const [nibPos, setNibPos] = useState({ left: 18, top: 34 });

  const { active, isWriting, strokeTick, triggerStroke, handleFocus, handleBlur } = usePenStroke(
    isActive,
    (e) => {
      onFocusField?.(e);
      onFocus?.(e);
    },
    (e) => {
      onBlurField?.(e);
      onBlur?.(e);
    }
  );

  const syncCaret = useCallback(() => {
    const el = textareaRef.current;
    if (!el) return;
    const pos = typeof el.selectionStart === 'number' ? el.selectionStart : strValue.length;
    setCaretIndex(pos);
  }, [strValue.length]);

  const updateNibPosition = useCallback(() => {
    const el = textareaRef.current;
    const mirror = mirrorRef.current;
    const marker = markerRef.current;
    if (!el || !mirror || !marker) return;

    const computed = window.getComputedStyle(el);
    mirror.style.width = `${el.clientWidth}px`;
    mirror.style.font = computed.font;
    mirror.style.lineHeight = computed.lineHeight;
    mirror.style.letterSpacing = computed.letterSpacing;
    mirror.style.paddingTop = computed.paddingTop;
    mirror.style.paddingRight = computed.paddingRight;
    mirror.style.paddingBottom = computed.paddingBottom;
    mirror.style.paddingLeft = computed.paddingLeft;
    mirror.style.textAlign = computed.textAlign;

    const padLeft = parseFloat(computed.paddingLeft) || 14;
    const padRight = parseFloat(computed.paddingRight) || 16;
    const padTop = parseFloat(computed.paddingTop) || 12;
    const lineHeight = parseFloat(computed.lineHeight) || parseFloat(computed.fontSize) * 1.4 || 22;

    const rawX = marker.offsetLeft - el.scrollLeft;
    const rawY = marker.offsetTop - el.scrollTop + Math.min(lineHeight * 0.85, 22);

    const maxX = Math.max(padLeft, el.clientWidth - Math.max(24, padRight));
    const maxY = Math.max(padTop + 14, el.clientHeight - 6);

    setNibPos({
      left: Math.max(padLeft, Math.min(rawX, maxX)),
      top: Math.max(padTop + 10, Math.min(rawY, maxY)),
    });
  }, []);

  useLayoutEffect(() => {
    syncCaret();
  }, [strValue, syncCaret]);

  useLayoutEffect(() => {
    updateNibPosition();
  }, [strValue, caretIndex, active, updateNibPosition]);

  useEffect(() => {
    window.addEventListener('resize', updateNibPosition);
    document.fonts?.ready?.then(updateNibPosition).catch(() => {});
    return () => window.removeEventListener('resize', updateNibPosition);
  }, [updateNibPosition]);

  const handleChange = (e) => {
    setCaretIndex(typeof e.target.selectionStart === 'number' ? e.target.selectionStart : e.target.value.length);
    onChange?.(e);
    triggerStroke();
    requestAnimationFrame(updateNibPosition);
  };

  const safeCaret = Math.min(caretIndex, strValue.length);
  const rawSlice = strValue.slice(0, safeCaret);

  const variantClasses =
    variant === 'scroll'
      ? {
          base: 'manuscript-scroll-ruled font-poetry px-4 py-4 text-base leading-[30px] text-[#2A1608] placeholder:text-[#7A5529]/75 sm:px-6',
          active:
            'border-[#8C5A16] bg-[#FFF8E2]/50 shadow-[0_0_0_3px_rgba(140,90,22,0.18)]',
          idle: 'border-[#B68238]/65 bg-[#FFF6DA]/28 hover:border-[#8C5A16]/85',
          label: 'text-[#4D3219]',
        }
      : variant === 'manuscript'
        ? {
            base: 'manuscript-ruled-editor font-poetry py-4 pl-5 pr-4 text-base leading-[28px] text-[#2A180B] placeholder:text-[#7E5E3B]/70 dark:text-[#F2E4C6] dark:placeholder:text-[#A48A64]/65 sm:pl-12',
            active:
              'border-[#7C1B1B] bg-[#FCF5E2] shadow-[0_0_0_3px_rgba(124,27,27,0.12)] dark:border-[#D99B38] dark:bg-[#231912] dark:shadow-[0_0_0_3px_rgba(217,155,56,0.16)]',
            idle: 'border-[#C8A569] bg-[#FCF5E2] hover:border-[#A88240] dark:border-[#4B3621] dark:bg-[#19120D]',
            label: 'text-[#4D3219] dark:text-[#D9C096]',
          }
        : {
            base: 'font-poetry px-3.5 py-2.5 text-sm leading-relaxed text-[#2A180B] placeholder:text-[#7E5E3B]/70 dark:text-[#F2E4C6] dark:placeholder:text-[#A48A64]/65',
            active:
              'border-[#7C1B1B] bg-[#FCF4DF] shadow-[0_0_0_3px_rgba(124,27,27,0.12)] dark:border-[#D99B38] dark:bg-[#231912] dark:shadow-[0_0_0_3px_rgba(217,155,56,0.16)]',
            idle: 'border-[#C8A569] bg-[#F8EED4] hover:border-[#A88240] dark:border-[#4B3621] dark:bg-[#19120D]',
            label: 'text-[#4D3219] dark:text-[#D9C096]',
          };

  return (
    <div className={`min-w-0 ${label || labelRight ? 'space-y-1.5' : ''} ${className}`}>
      {(label || labelRight) && (
        <div className="flex flex-wrap items-center justify-between gap-x-2 gap-y-1">
          {label && (
            <label className={`font-display text-sm font-bold tracking-wide ${variantClasses.label}`} htmlFor={id}>
              {label}
            </label>
          )}
          {labelRight}
        </div>
      )}

      <div className="relative min-w-0">
        {/* Synchronized multi-line caret mirror inside overflow-hidden box */}
        <div aria-hidden="true" className="pointer-events-none absolute inset-0 overflow-hidden">
          <div
            ref={mirrorRef}
            className="invisible box-border whitespace-pre-wrap break-words"
          >
            {rawSlice}
            <span ref={markerRef}>{'\u200b'}</span>
          </div>
        </div>

        <textarea
          ref={textareaRef}
          id={id}
          rows={rows}
          required={required}
          minLength={minLength}
          maxLength={maxLength}
          aria-label={ariaLabel}
          value={value}
          onChange={handleChange}
          onFocus={(e) => {
            handleFocus(e);
            syncCaret();
            requestAnimationFrame(updateNibPosition);
          }}
          onBlur={handleBlur}
          onClick={() => {
            syncCaret();
            requestAnimationFrame(updateNibPosition);
          }}
          onKeyUp={() => {
            syncCaret();
            requestAnimationFrame(updateNibPosition);
          }}
          onSelect={() => {
            syncCaret();
            requestAnimationFrame(updateNibPosition);
          }}
          onScroll={updateNibPosition}
          placeholder={placeholder}
          className={`w-full min-w-0 border transition-all focus:outline-none ${roundedClass} ${variantClasses.base} ${
            active ? variantClasses.active : variantClasses.idle
          } ${textareaClassName}`}
        />

        {active && (
          <QuillInkOverlay
            leftPx={nibPos.left}
            topPx={nibPos.top}
            isWriting={isWriting}
            strokeTick={strokeTick}
            roundedClass={roundedClass}
            compact={variant === 'default'}
          />
        )}
      </div>
    </div>
  );
}
