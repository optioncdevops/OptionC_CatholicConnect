export interface FixedPortalPlacement {
  top: number
  left: number
  width: number
  maxHeight: number
  placement: 'top' | 'bottom'
}

export interface FixedPortalPlacementOptions {
  /** The menu width to plan for, in pixels (a picker is wider than its trigger). */
  menuWidth?: number
  /** The menu height to plan for before it is measured. */
  estimatedMenuHeight?: number
  /** Gap between the trigger and the menu, in pixels. */
  gap?: number
  /** Space kept free at the window's edge, in pixels. */
  margin?: number
}

/** Where a menu sits under (or, when there is no room, above) its trigger, in window coordinates, so no clipping parent can cut it off. */
export function computeFixedPortalPlacement(trigger: HTMLElement, menu: HTMLElement | null, options: FixedPortalPlacementOptions = {}): FixedPortalPlacement {
  const { estimatedMenuHeight = 260, gap = 4, margin = 8, menuWidth } = options
  const rect = trigger.getBoundingClientRect()
  const height = menu?.scrollHeight || estimatedMenuHeight
  const below = window.innerHeight - rect.bottom - gap - margin
  const above = rect.top - gap - margin
  // Under the trigger when the whole menu fits there, else above when it fits there, else on the roomier side (and it scrolls).
  const placement = below >= height ? 'bottom' : above >= height ? 'top' : below >= above ? 'bottom' : 'top'
  const maxHeight = Math.max(160, Math.min(height + 4, placement === 'bottom' ? below : above))
  const width = menuWidth ?? rect.width
  const planned = Math.max(width, 256)
  // Donor: the visible width without the page's vertical scrollbar, so a menu of the right-most field does not run under it; a menu that does not fit to
  // the right of its trigger lines up with the trigger's right edge instead (a date picker of the last filter of a bar).
  const viewport = document.documentElement.clientWidth || window.innerWidth
  const preferred = rect.left + planned + margin <= viewport ? rect.left : rect.right - planned
  const left = Math.max(margin, Math.min(preferred, viewport - planned - margin))
  const top = placement === 'bottom' ? rect.bottom + gap : Math.max(margin, rect.top - gap - Math.min(height, maxHeight))
  return { top, left, width, maxHeight, placement }
}
