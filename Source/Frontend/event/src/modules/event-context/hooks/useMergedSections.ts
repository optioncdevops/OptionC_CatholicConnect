import { useEffect, useMemo } from 'react'
import { useLocation } from 'react-router-dom'
import { useSession } from '@app/stores/sessionStore'
import { mergedAnchorOf, toMergedTabPages, type MergedTabKey } from '../utils/eventTabs'
import { useEventBand, useEventTabSwitches } from './useEventBand'

/** The moments (ms) after a page opens with an anchor at which it scrolls to that section again, while the sections above it finish loading. */
const SCROLL_RETRY_MS = [0, 150, 400, 800, 1500, 2500] as const

/** One section of a merged page: the page it came from, its title and the id of the section on the page. */
export interface MergedSectionItem {
  /** The route of the page the section came from (`/speakers`). */
  path: string
  label: string
  /** The id of the section on the page (`sectionSpeakers`). */
  anchor: string
}

/** Which sections of a merged page an event shows. */
export interface MergedSections {
  /** True while the event or its module switches are loading. */
  isPending: boolean
  /** The routes of the pages (`/speakers`, `/sponsors`) whose section shows: its Event Settings switch is on for the event and the role may open it. */
  paths: readonly string[]
  /** The same sections with their titles and anchors, for the "On This Page" buttons. */
  items: readonly MergedSectionItem[]
}

/**
 * The sections of a merged page (Speakers And Sponsors, Photos And Live Streaming, Registration Setup, Registrations, Promotions, Money) for an event: a section shows when its page qualifies
 * for the event tab (`toMergedTabPages`: switch on, role allowed), so a section that is switched off or not allowed is left out, and with none the page shows none.
 */
export const useMergedSections = (key: MergedTabKey, eventId: number | undefined): MergedSections => {
  const band = useEventBand(eventId ?? 0)
  const switches = useEventTabSwitches(eventId ?? 0)
  const menu = useSession((state) => state.menu)
  const items = useMemo(
    () => toMergedTabPages(key, band.data, switches.data, menu).map((tab): MergedSectionItem => ({ path: tab.key, label: String(tab.label), anchor: mergedAnchorOf(tab.key) })),
    [key, band.data, switches.data, menu],
  )
  const paths = useMemo(() => items.map((item) => item.path), [items])
  const { hash } = useLocation()
  const pending = eventId !== undefined && (band.isPending || switches.isPending)
  // A page opened with an anchor (`#sectionDiscounts`, as a form returns to its list) scrolls to that section once the sections are on the page. The sections above it load their own data and
  // grow after the first scroll, so the scroll is repeated for a moment; it stops at once when the person scrolls or presses a key.
  useEffect(() => {
    if (pending || hash.length < 2 || !paths.length) return
    const scroll = () => { document.getElementById(hash.slice(1))?.scrollIntoView({ block: 'start' }) }
    const timers = SCROLL_RETRY_MS.map((delay) => window.setTimeout(scroll, delay))
    const stop = () => { timers.forEach((timer) => { window.clearTimeout(timer) }) }
    window.addEventListener('wheel', stop, { passive: true, once: true })
    window.addEventListener('touchstart', stop, { passive: true, once: true })
    window.addEventListener('keydown', stop, { once: true })
    return () => {
      stop()
      window.removeEventListener('wheel', stop)
      window.removeEventListener('touchstart', stop)
      window.removeEventListener('keydown', stop)
    }
  }, [pending, hash, paths])
  return { isPending: pending, paths, items }
}
