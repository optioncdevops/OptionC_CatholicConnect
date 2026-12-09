import type { ReactNode } from 'react'

/**
 * A frame for a third-party widget that follows the app's theme through the widget's own supported CSS custom properties (`--ccw-bg`, `--ccw-text`, `--ccw-font`, `--ccw-radius`): custom properties
 * inherit into the widget's sealed area, so its surface, text, font and corner radius match the cards around it in light and dark without touching the widget's markup. The widget's own header, border and
 * top accent line stay as the provider draws them.
 */
export function WidgetFrame({ children }: { children?: ReactNode }) {
  return <div className="min-w-0 [--ccw-bg:var(--color-surface)] [--ccw-text:var(--color-fg)] [--ccw-font:var(--font-sans)] [--ccw-radius:0.5rem]">{children}</div>
}
