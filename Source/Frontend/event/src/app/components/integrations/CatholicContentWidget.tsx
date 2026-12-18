import { useEffect, useRef, useState } from 'react'
import { env } from '@app/config/env'
import { useTheme } from '@app/stores/themeStore'

/** A part of the Catholic Content daily widget. */
export type CatholicContentSection = 'gospel' | 'saint' | 'reading' | 'massreadings' | 'prayer'

/** The options `window.CatholicContentWidget.mount` takes (the widget's own names). */
interface WidgetMountOptions {
  key: string
  sections: string
  theme: 'light' | 'dark'
  layout: 'card' | 'compact'
  headingLevel: 2 | 3 | 4
  showImages: boolean
  showDate: boolean
  /** The widget's `data-show-credit` option: the "Daily content from Catholic Content" line. */
  showCredit: boolean
  /** The widget's `data-show-attribution` option: the provider's source line under the readings (USCCB). */
  showAttribution: boolean
  /** The widget's documented accent option: a hex colour (`#5a33a3`) for its links and marks; the widget keeps its own default when absent. */
  accent?: string
  /** The widget's `data-card-style`: `elevated` (border and soft shadow, its default), `outlined` (border only) or `flat` (no box, transparent, blends into the page). */
  cardStyle?: CatholicContentCardStyle
  /** The widget's `data-accent-bar`: where the accent colour bar sits, `top` (default), `left` or `none`. */
  accentBar?: 'top' | 'left' | 'none'
  /** The widget's `data-header-style`: `kicker` (default, small uppercase label), `badge`, `title` or `hidden` (kept for screen readers only). */
  headerStyle?: 'kicker' | 'badge' | 'title' | 'hidden'
  /** The widget's `data-image-layout`: `wrap` (default, the text follows the picture), `side` or `top`. */
  imageLayout?: 'wrap' | 'side' | 'top'
  /** The widget's `data-image-size`: `sm`, `md` (default) or `lg`. */
  imageSize?: 'sm' | 'md' | 'lg'
  /** The widget's `data-image-shape`: `circle` (default), `rounded` or `square`. */
  imageShape?: 'circle' | 'rounded' | 'square'
}

/** The global the widget script defines. */
interface WidgetApi {
  mount: (element: HTMLElement, options: WidgetMountOptions) => Promise<void> | void
  unmount: (element: HTMLElement) => void
}

const SCRIPT_ID = 'catholic-content-widget-script'

/** True when this build has the widget script and key (`VITE_CATHOLIC_CONTENT_WIDGET_SCRIPT_URL`, `VITE_CATHOLIC_CONTENT_WIDGET_KEY`); a page shows the widget's place only then. */
export const catholicContentWidgetEnabled = env.catholicContentWidgetScriptUrl.length > 0 && env.catholicContentWidgetKey.length > 0

let scriptLoad: Promise<WidgetApi | undefined> | undefined

/** The pause before the one further attempt to load the script. */
const RETRY_DELAY_MS = 2_000

/** One attempt to load the widget script; a failed script tag is removed, so the next attempt asks the provider again. */
const requestScript = (): Promise<WidgetApi | undefined> =>
  new Promise((resolve) => {
    const read = () => (window as Window & { CatholicContentWidget?: WidgetApi }).CatholicContentWidget
    if (read()) {
      resolve(read())
      return
    }
    document.getElementById(SCRIPT_ID)?.remove()
    const script = document.createElement('script')
    script.id = SCRIPT_ID
    script.src = env.catholicContentWidgetScriptUrl
    script.async = true
    script.onload = () => { resolve(read()) }
    script.onerror = () => {
      script.remove()
      resolve(undefined)
    }
    document.body.appendChild(script)
  })

/**
 * Loads the widget script once per page (without `data-key`, so it finds no box by itself) and answers its global, or `undefined` when the script cannot be loaded in two attempts.
 * A failure is not kept: the next box that opens tries again.
 */
const loadWidget = (): Promise<WidgetApi | undefined> => {
  scriptLoad ??= (async () => {
    const first = await requestScript()
    if (first) return first
    await new Promise((resolve) => { globalThis.setTimeout(resolve, RETRY_DELAY_MS) })
    const second = await requestScript()
    if (!second) scriptLoad = undefined
    return second
  })()
  return scriptLoad
}

export type CatholicContentCardStyle = 'elevated' | 'outlined' | 'flat'

export interface CatholicContentWidgetProps {
  /** Id of the box (`widgetSaintOfTheDay`). */
  id: string
  /** The parts to show, in this order. */
  sections: readonly CatholicContentSection[]
  /** `card` (default) or the slimmer `compact`. */
  layout?: 'card' | 'compact'
  /** The heading level of the widget's titles, to fit the page outline (default 2: the widget sits directly under the page title). */
  headingLevel?: 2 | 3 | 4
  showImages?: boolean
  showDate?: boolean
  /** Whether the widget draws its "Daily content from Catholic Content" credit line (default false). */
  showCredit?: boolean
  /** Whether the widget draws the provider's source line under the readings (default false). */
  showAttribution?: boolean
  /** A hex colour for the widget's accent (the widget's documented `data-accent` option); the widget's own default when absent. */
  accent?: string
  /** The widget's `data-card-style` (see `cardStyle` of the mount options). */
  cardStyle?: CatholicContentCardStyle
  /** The widget's `data-accent-bar`. */
  accentBar?: 'top' | 'left' | 'none'
  /** The widget's `data-header-style`. */
  headerStyle?: 'kicker' | 'badge' | 'title' | 'hidden'
  /** The widget's `data-image-layout`. */
  imageLayout?: 'wrap' | 'side' | 'top'
  /** The widget's `data-image-size`. */
  imageSize?: 'sm' | 'md' | 'lg'
  /** The widget's `data-image-shape`. */
  imageShape?: 'circle' | 'rounded' | 'square'
}

/**
 * The Catholic Content daily widget (Today's Gospel, Saint of the Day, daily readings, prayer of the day) for the parts given in `sections`. The widget draws in its own sealed area and calls the
 * Catholic Content API itself with the public widget key of this build; it follows the app's light or dark theme. The card look (`cardStyle`, `accentBar`, `headerStyle`) and the picture (`imageLayout`, `imageSize`, `imageShape`) are the widget's own settings; each falls back to the widget's default when absent. Renders nothing when the build has no script or key
 * (`catholicContentWidgetEnabled`). The widget shows its own "not available" text when the key is refused or there is no content for today; when its script itself cannot be loaded, this component shows the text.
 */
export function CatholicContentWidget({ id, sections, layout = 'card', headingLevel = 2, showImages = true, showDate = true, showCredit = false, showAttribution = false, accent, cardStyle, accentBar, headerStyle, imageLayout, imageSize, imageShape }: CatholicContentWidgetProps) {
  const boxRef = useRef<HTMLDivElement>(null)
  const [failed, setFailed] = useState(false)
  const theme = useTheme((state) => state.mode)
  const sectionList = sections.join(',')

  useEffect(() => {
    const box = boxRef.current
    if (!box || !catholicContentWidgetEnabled) return
    let api: WidgetApi | undefined
    let active = true
    void loadWidget().then((widget) => {
      if (!active) return
      setFailed(!widget)
      if (!widget) return
      api = widget
      void widget.mount(box, { key: env.catholicContentWidgetKey, sections: sectionList, theme, layout, headingLevel, showImages, showDate, showCredit, showAttribution, accent, cardStyle, accentBar, headerStyle, imageLayout, imageSize, imageShape })
    })
    return () => {
      active = false
      api?.unmount(box)
    }
  }, [sectionList, theme, layout, headingLevel, showImages, showDate, showCredit, showAttribution, accent, cardStyle, accentBar, headerStyle, imageLayout, imageSize, imageShape])

  if (!catholicContentWidgetEnabled) return null
  return (
    <>
      <div id={id} ref={boxRef} className="min-w-0" />
      {failed && <p role="status" className="text-sm text-fg-muted">Today&apos;s content could not be loaded. Please try again later.</p>}
    </>
  )
}
