import { useEffect, useState } from 'react'
import { ChevronLeft, ChevronRight } from '@app/components/icons/fontAwesome'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { cn } from '@app/utilities/cn'
import { Icon } from './Icon'
import { IconButton } from './IconButton'
import { Skeleton } from './Skeleton'

/** One slide of an image carousel: a stable key, the image (a file the API sent, a URL, or `undefined` while it loads) and its accessible name. */
export interface ImageCarouselSlide {
  key: string
  image: Blob | string | undefined
  alt: string
}

export interface ImageCarouselProps {
  /** The base of the ids, PascalCase (`DioceseBanners`): the carousel is `carousel{id}`, its buttons `ibtn{id}Previous`, `ibtn{id}Next` and `btn{id}Slide{n}`. */
  id: string
  /** Accessible name of the carousel (Title Case, `Diocese Banners`). */
  label: string
  /** The slides in order; nothing is drawn when there are none. */
  slides: readonly ImageCarouselSlide[]
  /** How long each slide shows before the next one, in milliseconds; 0 turns automatic play off. */
  intervalMs?: number
}

/** One slide: the image once it has loaded (a file becomes an object URL, revoked when it changes), a shimmer before. Only the current slide is visible and announced. */
function CarouselSlide({ slide, active, position }: { slide: ImageCarouselSlide; active: boolean; position: string }) {
  const objectUrl = useObjectUrl(slide.image instanceof Blob ? slide.image : undefined)
  const src = typeof slide.image === 'string' ? slide.image : objectUrl
  return (
    <div role="group" aria-roledescription="slide" aria-label={position} aria-hidden={!active} className={cn('absolute inset-0 transition-opacity duration-700 motion-reduce:transition-none', active ? 'opacity-100' : 'pointer-events-none opacity-0')}>
      {src ? <img src={src} alt={slide.alt} className="size-full object-cover" /> : <Skeleton className="size-full rounded-none" />}
    </div>
  )
}

/**
 * A wide image carousel (banner images, 3:1, such as the 1800 x 600 the General Settings pages advise): the slides fade one into the next every `intervalMs`, pause while the pointer or the keyboard focus is on the
 * carousel, and do not move on their own when the person asks for reduced motion. With two or more slides it has Previous and Next buttons and one dot per slide.
 * It is not printed.
 */
export function ImageCarousel({ id, label, slides, intervalMs = 6000 }: ImageCarouselProps) {
  const [current, setCurrent] = useState(0)
  const [paused, setPaused] = useState(false)
  const count = slides.length
  const active = count > 0 ? current % count : 0

  useEffect(() => {
    if (paused || count < 2 || intervalMs <= 0 || window.matchMedia('(prefers-reduced-motion: reduce)').matches) return undefined
    const timer = window.setInterval(() => { setCurrent((value) => (value + 1) % count) }, intervalMs)
    return () => { window.clearInterval(timer) }
  }, [paused, count, intervalMs])

  if (count === 0) return null
  const show = (index: number) => { setCurrent((index + count) % count) }
  return (
    <section
      id={`carousel${id}`}
      aria-roledescription="carousel"
      aria-label={label}
      className="relative overflow-hidden rounded-2xl border border-line bg-surface-muted shadow-card print:hidden"
      onMouseEnter={() => { setPaused(true) }}
      onMouseLeave={() => { setPaused(false) }}
      onFocus={() => { setPaused(true) }}
      onBlur={() => { setPaused(false) }}
    >
      <div className="relative aspect-[3/1] w-full">
        {slides.map((slide, index) => (
          <CarouselSlide key={slide.key} slide={slide} active={index === active} position={`Slide ${String(index + 1)} Of ${String(count)}`} />
        ))}
      </div>
      {count > 1 && (
        <>
          <IconButton id={`ibtn${id}Previous`} label="Previous Slide" icon={<Icon as={ChevronLeft} />} size="sm" onClick={() => { show(active - 1) }} className="absolute top-1/2 left-3 -translate-y-1/2 bg-white/80 text-fg shadow-card hover:bg-white dark:bg-surface/80" />
          <IconButton id={`ibtn${id}Next`} label="Next Slide" icon={<Icon as={ChevronRight} />} size="sm" onClick={() => { show(active + 1) }} className="absolute top-1/2 right-3 -translate-y-1/2 bg-white/80 text-fg shadow-card hover:bg-white dark:bg-surface/80" />
          <div className="absolute inset-x-0 bottom-3 flex justify-center gap-2">
            {slides.map((slide, index) => (
              <button
                key={slide.key}
                id={`btn${id}Slide${String(index + 1)}`}
                type="button"
                aria-label={`Show Slide ${String(index + 1)}`}
                aria-current={index === active}
                onClick={() => { show(index) }}
                className={cn('size-2.5 rounded-full ring-1 ring-black/10 transition-colors focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-white', index === active ? 'bg-white' : 'bg-white/50 hover:bg-white/80')}
              />
            ))}
          </div>
        </>
      )}
    </section>
  )
}
