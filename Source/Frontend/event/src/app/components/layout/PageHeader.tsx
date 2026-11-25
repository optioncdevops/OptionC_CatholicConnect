import { useMemo, useSyncExternalStore, type ReactNode } from 'react'
import { createPortal } from 'react-dom'
import { ChevronRight, Eye } from 'lucide-react'
import { Link, useLocation } from 'react-router-dom'
import { appConfig } from '@app/config/app.config'
import { usePageTitle } from '@app/hooks/usePageTitle'
import { toPascalCase } from '@app/utilities/valueConvert'
import { Button } from '../ui/Button'
import { useActivePath, useNavNodes } from './AppLayout'
import { navIcon } from './navIcons'
import { PAGE_HEADER_NOTE_SLOT_ID, eventHeaderSlot, pageTitleSlot } from './pageHeaderSlot'

export interface Crumb {
  label: string
  to?: string
}

/** Where a page's Preview button leads: a full address, opened in a new tab. */
export interface PagePreviewLink {
  label: string
  href: string
}

/** The app's rule for the Preview button: from the address and router state of the current page, the link to show, or null for a page with nothing to preview. */
export type PagePreviewResolver = (location: { pathname: string; search: string; state: unknown }) => PagePreviewLink | null

export interface PageHeaderProps {
  /** Id of the title (`txtPageTitle`). */
  id?: string
  title: string
  /** Accepted for compatibility and not shown: the title says what the page is. */
  description?: string
  breadcrumbs?: Crumb[]
  /** The primary action (Add ...), on the right of the title row. */
  actions?: ReactNode
}

/** The icon the menu gives the page's link, found from the menu the same way the sidebar highlights it (none when the entry has no icon). */
function usePageIcon() {
  const { nodes } = useNavNodes()
  const activePath = useActivePath(nodes)
  return useMemo(() => {
    for (const node of nodes) {
      if (node.type === 'header') continue
      const hit = node.type === 'link' ? node.to === activePath : node.children.some((child) => child.to === activePath)
      if (hit) return node.icon ? navIcon(node.icon) : undefined
    }
    return undefined
  }, [nodes, activePath])
}

/**
 * The heading of a page as a slim title card: the icon of the page's menu entry on a small gradient tile (a slim accent bar when the entry has no icon), the title and, on the right
 * of the same row, the page actions and (on a form page) the required-field note. Only the title is shown, no label or description, to save the height; breadcrumbs sit above the card.
 * On paper only the title prints.
 */
export function PageHeader({ id, title, breadcrumbs, actions }: PageHeaderProps) {
  usePageTitle(title)
  const location = useLocation()
  const preview = appConfig.pagePreview?.(location) ?? null
  const PageIcon = usePageIcon()
  const slot = useSyncExternalStore(pageTitleSlot.subscribe, pageTitleSlot.get)
  // An event page with no form panel shows the title band under the event tabs (the slot of `EventBand`).
  const eventSlot = useSyncExternalStore(eventHeaderSlot.subscribe, eventHeaderSlot.get)
  const moved = slot === null && eventSlot !== null
  const crumbs = breadcrumbs && breadcrumbs.length > 0 ? (
    <nav aria-label="Breadcrumb" className="print:hidden">
      <ol className="flex flex-wrap items-center gap-1 text-sm text-fg-muted">
        {breadcrumbs.map((crumb, index) => (
          <li key={crumb.label} className="flex items-center gap-1">
            {index > 0 && <ChevronRight className="size-3.5" aria-hidden />}
            {crumb.to ? <Link id={`lnkBreadcrumb${toPascalCase(crumb.label)}`} to={crumb.to} className="rounded-sm hover:text-primary-700 hover:underline dark:hover:text-primary-300">{crumb.label}</Link> : <span aria-current="page" className="text-fg">{crumb.label}</span>}
          </li>
        ))}
      </ol>
    </nav>
  ) : null
  const band = (
    <div className={slot ? 'relative flex flex-wrap items-center justify-between gap-x-4 gap-y-2 bg-gradient-to-r from-primary-50/90 via-surface to-surface px-5 py-3 sm:px-6 dark:bg-surface-raised dark:bg-none print:p-0' : 'relative flex flex-wrap items-center justify-between gap-x-4 gap-y-2 overflow-hidden rounded-2xl border border-line/70 bg-gradient-to-r from-primary-50/90 via-surface to-surface px-4 py-2.5 shadow-[0_1px_2px_rgb(16_24_40/0.04),0_16px_32px_-20px_rgb(16_24_40/0.14)] dark:bg-surface-raised dark:bg-none print:border-0 print:p-0 print:shadow-none'}>
      <div className="pointer-events-none absolute -top-16 -right-10 size-48 rounded-full bg-primary-500 opacity-[0.06] blur-3xl print:hidden dark:opacity-10" aria-hidden />
      <div className="relative flex min-w-0 items-center gap-3">
        {PageIcon ? (
          <span className="flex size-9 shrink-0 items-center justify-center rounded-xl bg-gradient-to-br from-primary-500 to-primary-700 text-white shadow-sm print:hidden" aria-hidden><PageIcon className="size-[18px]" /></span>
        ) : (
          <span className="h-7 w-1 shrink-0 rounded-full bg-gradient-to-b from-primary-500 to-primary-700 print:hidden" aria-hidden />
        )}
        <div className="min-w-0">
          <h1 id={id} className="font-sans text-xl leading-8 font-semibold tracking-tight text-fg [overflow-wrap:anywhere] sm:text-[1.4rem] print:text-black">{title}</h1>
        </div>
      </div>
      <div className="relative ml-auto flex shrink-0 flex-wrap items-center justify-end gap-x-4 gap-y-2 print:hidden">
        {(preview || actions) && (
          <div className="flex shrink-0 flex-wrap items-center gap-2">
            {preview && (
              <Button id="btnPagePreview" variant="outline" startIcon={<Eye aria-hidden />} onClick={() => { window.open(preview.href, '_blank', 'noopener,noreferrer') }}>{preview.label}</Button>
            )}
            {actions}
          </div>
        )}
        <div id={PAGE_HEADER_NOTE_SLOT_ID} className="empty:hidden" />
      </div>
    </div>
  )
  return (
    <>
      {(slot !== null || moved) && !crumbs ? null : (
        <header className="flex flex-col gap-2 print:border-b-2 print:border-black print:pb-2">
          {crumbs}
          {slot !== null || moved ? null : band}
        </header>
      )}
      {slot ? createPortal(band, slot) : eventSlot ? createPortal(band, eventSlot) : null}
    </>
  )
}
