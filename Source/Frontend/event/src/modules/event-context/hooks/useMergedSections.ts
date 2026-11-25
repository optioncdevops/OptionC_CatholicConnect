import { useMemo } from 'react'
import { useSession } from '@app/stores/sessionStore'
import { mergedAnchorOf, toMergedTabPages, type MergedTabKey } from '../utils/eventTabs'
import { useEventBand, useEventTabSwitches } from './useEventBand'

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
  return { isPending: eventId !== undefined && (band.isPending || switches.isPending), paths, items }
}
