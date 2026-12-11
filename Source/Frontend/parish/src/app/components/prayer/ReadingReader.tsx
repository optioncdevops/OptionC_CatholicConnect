import { useEffect, useState, type ReactNode } from 'react'
import { cn } from '@app/utilities/cn'

/** One line of a reading: the verse number when the stored line starts with one, then the text. */
export interface ReadingLine {
  verse?: string
  text: string
}

/** Longest paragraph (in characters) when verses are grouped to read as prose; a verse is never split. */
const PARAGRAPH_CHARS = 520
/** Lines per stanza when a psalm carries no verse numbers. */
const PSALM_STANZA_LINES = 4

/** Splits a stored reading text into one entry per line, keeping a leading verse number apart. */
export const splitReadingLines = (text: string): ReadingLine[] =>
  text.split('\n').map((line) => line.trim()).filter((line) => line !== '').map((line) => {
    const match = /^(\d{1,3})\s+(.*)$/.exec(line)
    return match?.[1] !== undefined && match[2] !== undefined ? { verse: match[1], text: match[2] } : { text: line }
  })

/** Groups lines into paragraphs of at most `PARAGRAPH_CHARS` characters, so a reading reads as prose. */
const groupParagraphs = (lines: readonly ReadingLine[]): ReadingLine[][] => {
  const paragraphs: ReadingLine[][] = []
  let length = 0
  for (const line of lines) {
    const current = paragraphs[paragraphs.length - 1]
    if (!current || length + line.text.length > PARAGRAPH_CHARS) {
      paragraphs.push([line])
      length = line.text.length
    } else {
      current.push(line)
      length += line.text.length
    }
  }
  return paragraphs
}

/** Groups the lines of a psalm into stanzas: a numbered line starts a new stanza, a psalm without numbers is cut every few lines. */
const groupStanzas = (lines: readonly ReadingLine[]): ReadingLine[][] => {
  const stanzas: ReadingLine[][] = []
  const hasNumbers = lines.some((line) => line.verse !== undefined)
  for (const line of lines) {
    const current = stanzas[stanzas.length - 1]
    if (!current || (hasNumbers ? line.verse !== undefined : current.length >= PSALM_STANZA_LINES)) stanzas.push([line])
    else current.push(line)
  }
  return stanzas
}

const TEXT_SIZE = { sm: 'text-base leading-7', md: 'text-xl leading-9', lg: 'text-2xl leading-10', xl: 'text-[1.75rem] leading-[2.75rem]' }

/** One verse number: a small muted mark before its text. */
function VerseMark({ verse }: { verse: string }) {
  return <sup aria-label={`Verse ${verse}`} className="mr-1 select-none font-sans text-[0.6em] font-medium tabular-nums text-fg-subtle">{verse}</sup>
}

interface ReadingBodyProps {
  kind: 'prose' | 'psalm' | 'acclamation' | 'gospel'
  lines: readonly ReadingLine[]
  response: string
  size: 'sm' | 'md' | 'lg' | 'xl'
}

/** The verses of a reading in serif type: a psalm as stanzas with its refrain, an acclamation centred, any other reading as paragraphs with small verse numbers. */
function ReadingBody({ kind, lines, response, size }: ReadingBodyProps) {
  const isAcclamation = kind === 'acclamation'
  return (
    <div className={cn('space-y-1.5 font-heading text-fg', TEXT_SIZE[size], isAcclamation && 'text-center italic')}>
      {kind === 'psalm'
        ? groupStanzas(lines).map((stanza, stanzaIndex) => (
            <div key={`stanza-${String(stanzaIndex)}`} className="mb-5 last:mb-0">
              <p className="border-l-2 border-primary-500/30 pl-4">
                {stanza.map((line, index) => (
                  <span key={`${line.verse ?? 'line'}-${String(index)}`} className="block">{line.verse !== undefined ? <VerseMark verse={line.verse} /> : null}{line.text}</span>
                ))}
              </p>
              {response !== '' ? <p className="mt-1.5 pl-4 text-[0.9em] italic text-primary-800 dark:text-primary-300"><span className="mr-1.5 font-sans text-[0.7em] font-bold not-italic tracking-wider text-gold-600">R.</span>{response}</p> : null}
            </div>
          ))
        : isAcclamation
          ? lines.map((line, index) => <p key={`line-${String(index)}`}>{line.text}</p>)
          : groupParagraphs(lines).map((paragraph, index) => (
              <p key={`paragraph-${String(index)}`} className="mb-[0.8em] last:mb-0">
                {paragraph.map((line, lineIndex) => <span key={`${line.verse ?? 'line'}-${String(lineIndex)}`}>{line.verse !== undefined ? <VerseMark verse={line.verse} /> : null}{line.text}{' '}</span>)}
              </p>
            ))}
    </div>
  )
}

export interface ReadingSectionProps {
  /** The anchor id the rail links to. */
  id: string
  /** The label chip, for example `First Reading`. */
  label: string
  /** The scripture reference, shown large beside the chip. */
  reference?: string
  /** The refrain of a responsorial psalm, shown as a slim strip and after each stanza. */
  response?: string
  /** The stored reading text, one verse per line. */
  text: string
  /** `prose` (readings), `psalm` (stanzas with the refrain), `acclamation` (centred band) or `gospel` (emphasised). */
  kind?: 'prose' | 'psalm' | 'acclamation' | 'gospel'
  /** The text size, smallest first; the reader steps through them with A- and A+. */
  size?: 'sm' | 'md' | 'lg' | 'xl'
}

/**
 * One reading of the Mass laid out as in the Catholic Content reader: a label chip and the reference on one row, the psalm refrain as a slim strip, then the verses in one
 * serif column with small verse numbers. The Gospel is emphasised and the acclamation is a centred band.
 */
export function ReadingSection({ id, label, reference = '', response = '', text, kind = 'prose', size = 'md' }: ReadingSectionProps) {
  const lines = splitReadingLines(text)
  const isGospel = kind === 'gospel'
  const isAcclamation = kind === 'acclamation'
  return (
    <section
      id={id}
      aria-label={label}
      className={cn(
        'scroll-mt-24 rounded-2xl border p-4 sm:px-6 sm:py-5',
        isGospel ? 'border-gold-400/50 bg-gradient-to-br from-gold-400/10 via-surface to-surface shadow-md' : 'border-line bg-surface shadow-xs',
        isAcclamation && 'border-dashed bg-surface-muted py-3 sm:py-4',
      )}
    >
      <header className="mb-3 flex flex-wrap items-center gap-x-3 gap-y-1.5">
        <p className={cn('inline-flex items-center rounded-full px-2.5 py-0.5 text-[11px] font-semibold uppercase tracking-[0.12em]', isGospel ? 'bg-gold-400 text-white' : 'bg-primary-500/10 text-primary-700 dark:text-primary-300')}>{label}</p>
        {reference !== '' ? <h2 className="font-heading text-2xl font-medium tracking-tight text-fg sm:text-3xl">{reference}</h2> : null}
      </header>
      {response !== '' ? (
        <aside aria-label="Psalm response" className="mb-4 flex flex-wrap items-baseline gap-x-3 gap-y-0.5 rounded-xl border-l-4 border-gold-400 bg-gradient-to-r from-gold-400/15 to-transparent px-4 py-2.5">
          <p className="text-[11px] font-semibold uppercase tracking-[0.14em] text-primary-700 dark:text-primary-300">Response</p>
          <p className="font-heading text-lg italic leading-snug text-fg sm:text-xl">{`“${response}”`}</p>
        </aside>
      ) : null}
      <ReadingBody kind={kind} lines={lines} response={response} size={size} />
    </section>
  )
}

export interface ReadingNavItem {
  /** The anchor id of the section. */
  id: string
  label: string
  reference: string
}

export interface ReadingNavProps {
  items: readonly ReadingNavItem[]
  /** The id of the chosen item; with `onSelect` the rail picks the reading shown beside it instead of scrolling to a section. */
  selectedId?: string
  onSelect?: (id: string) => void
  /** More content under the list: the translation credit and the source link. */
  children?: ReactNode
}

/** The reader rail: "In Today's Readings", each section with its reference (a click scrolls to it, the one being read is marked), a progress bar and a slot for the credit. */
export function ReadingNav({ items, selectedId, onSelect, children }: ReadingNavProps) {
  const [scrolledId, setScrolledId] = useState('')
  const activeId = onSelect ? (selectedId ?? '') : scrolledId
  const setActiveId = (id: string) => { if (onSelect) onSelect(id); else setScrolledId(id) }
  useEffect(() => {
    const targets = items.map((item) => document.getElementById(item.id)).filter((element): element is HTMLElement => element !== null)
    if (onSelect || targets.length === 0 || typeof IntersectionObserver === 'undefined') return undefined
    const observer = new IntersectionObserver((entries) => {
      const visible = entries.find((entry) => entry.isIntersecting)
      if (visible) setScrolledId(visible.target.id)
    }, { rootMargin: '-30% 0px -60% 0px' })
    targets.forEach((target) => { observer.observe(target) })
    return () => { observer.disconnect() }
  }, [items, onSelect])
  const activeIndex = Math.max(0, items.findIndex((item) => item.id === activeId))
  return (
    <aside className="sticky top-4 z-10 space-y-3 rounded-xl border border-line bg-surface p-3 shadow-xs">
      <nav aria-label="Sections of today's readings">
        <div className="mb-2 flex items-center justify-between">
          <p className="text-[11px] font-semibold uppercase tracking-[0.14em] text-fg-subtle">{'In Today’s Readings'}</p>
          <span aria-hidden className="text-[11px] font-medium tabular-nums text-fg-subtle">{`${String(activeIndex + 1)}/${String(items.length)}`}</span>
        </div>
        <ol className="flex flex-col gap-0.5">
          {items.map((item, index) => {
            const isActive = index === activeIndex
            return (
              <li key={item.id}>
                <a
                  href={`#${item.id}`}
                  aria-current={isActive ? 'location' : undefined}
                  onClick={(event) => { event.preventDefault(); if (!onSelect) document.getElementById(item.id)?.scrollIntoView({ behavior: 'smooth', block: 'start' }); setActiveId(item.id) }}
                  className={cn('flex items-center gap-2.5 rounded-xl px-2 py-1.5 text-sm font-medium transition-colors focus-visible:outline-2 focus-visible:outline-ring', isActive ? 'bg-primary-600 text-white' : 'text-fg-muted hover:bg-primary-500/10 hover:text-primary-700')}
                >
                  <span aria-hidden className={cn('flex size-6 shrink-0 items-center justify-center rounded-full text-xs font-semibold tabular-nums', isActive ? 'bg-white/20 text-white' : 'bg-primary-500/10 text-primary-700 dark:text-primary-300')}>{index + 1}</span>
                  <span className="min-w-0">
                    <span className="block leading-tight">{item.label}</span>
                    {item.reference !== '' ? <span className={cn('block truncate text-xs font-normal', isActive ? 'text-white/80' : 'text-fg-subtle')}>{item.reference}</span> : null}
                  </span>
                </a>
              </li>
            )
          })}
        </ol>
        <div aria-hidden className="mt-3 h-1 overflow-hidden rounded-full bg-primary-500/10">
          <div className="h-full rounded-full bg-gradient-to-r from-primary-500 to-gold-400 transition-[width] duration-300" style={{ width: `${String(((activeIndex + 1) / Math.max(1, items.length)) * 100)}%` }} />
        </div>
      </nav>
      {children ? <div className="space-y-2 border-t border-line pt-3">{children}</div> : null}
    </aside>
  )
}

/** The reader layout: the rail in a narrow left column (16 rem), the readings in the wide column; they stack on a narrow screen. */
export function ReadingLayout({ rail, children }: { rail: ReactNode; children?: ReactNode }) {
  return (
    <div className="grid grid-cols-[minmax(0,1fr)] gap-4 lg:grid-cols-[16rem_minmax(0,1fr)] lg:items-start lg:gap-5">
      {rail}
      <div className="min-w-0 space-y-3">{children}</div>
    </div>
  )
}

export interface ReadingPanelProps {
  id?: string
  /** The label chip, for example `First Reading`. */
  label: string
  /** The scripture reference, shown very large. */
  reference?: string
  /** The refrain of a responsorial psalm. */
  response?: string
  /** The text shown (a preview: the first lines of the reading). */
  text: string
  kind?: 'prose' | 'psalm' | 'acclamation' | 'gospel'
  size?: 'sm' | 'md' | 'lg' | 'xl'
  /** The tools at the top right: text size, copy, print. */
  actions?: ReactNode
  /** The Read More button under the text. */
  more?: ReactNode
  /** The line under the divider: the translation on the left, the next reading on the right. */
  footer?: ReactNode
}

/** The panel beside the rail: the label chip with the tools, the reference very large, the text, a Read More button and a footer line. */
export function ReadingPanel({ id, label, reference = '', response = '', text, kind = 'prose', size = 'md', actions, more, footer }: ReadingPanelProps) {
  return (
    <section id={id} aria-label={label} className="rounded-2xl border border-line bg-surface p-4 shadow-xs sm:p-5">
      <header className="mb-3 flex flex-wrap items-center justify-between gap-2">
        <p className="inline-flex items-center rounded-full bg-primary-500/10 px-3 py-1 text-[11px] font-semibold uppercase tracking-[0.14em] text-primary-700 dark:text-primary-300">{label}</p>
        {actions ? <div className="flex flex-wrap items-center gap-2">{actions}</div> : null}
      </header>
      {reference !== '' ? <h2 className="mb-3 font-heading text-3xl font-semibold tracking-tight text-fg sm:text-4xl">{reference}</h2> : null}
      {response !== '' ? <p className="mb-3 border-l-4 border-gold-400 bg-gold-400/10 px-3 py-2 font-heading text-lg italic text-fg">{`\u201c${response}\u201d`}</p> : null}
      <ReadingBody kind={kind} lines={splitReadingLines(text)} response="" size={size} />
      {more ? <div className="mt-4">{more}</div> : null}
      {footer ? <div className="mt-4 flex flex-wrap items-center justify-between gap-2 border-t border-line pt-3 text-sm text-fg-muted">{footer}</div> : null}
    </section>
  )
}
