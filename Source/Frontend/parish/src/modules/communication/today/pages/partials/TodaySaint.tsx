import { CatholicContentWidget, catholicContentWidgetEnabled } from '@app/components/integrations/CatholicContentWidget'
import { Church } from '@app/components/icons/fontAwesome'
import { ExpandableBox, PortalCard } from '@app/components/portal'
import { SaintPanel } from '@app/components/prayer'
import { Icon } from '@app/components/ui'
import { WidgetFrame } from '@app/components/workspace'
import { useTheme } from '@app/stores/themeStore'
import type { TodayData } from '../../types/Today.types'
import { TODAY_TEXT } from '../../utils/todayUtils'

/** The widget's accent, the application's primary colour in each theme (the same two values as the dashboard's Saint of the Day): the widget's `accent` option takes a hex colour, not a CSS variable. */
const WIDGET_ACCENT = Object.freeze({ light: '#5a33a3', dark: '#b79bec' } as const)

interface TodaySaintProps {
  today: TodayData | undefined
}

/**
 * The saint of the day, drawn like the Saint of the Day card of the dashboard: a `PortalCard` holding the Catholic Content widget with its picture (flat, no accent bar, no heading of its own), a long story folded with Read More; or the saint the Parish API sends
 * when this build has no widget key.
 */
export function TodaySaint({ today }: TodaySaintProps) {
  //#region Hooks
  const theme = useTheme((state) => state.mode)
  //#endregion

  //#region Render
  if (!catholicContentWidgetEnabled && !today?.saint) return null
  const accent = theme === 'dark' ? WIDGET_ACCENT.dark : WIDGET_ACCENT.light
  return (
    <PortalCard id="cardSaintOfDay" icon={<Icon as={Church} size="md" />} title={TODAY_TEXT.saintTitle}>
      <ExpandableBox id="areaSaintOfTheDay" label={TODAY_TEXT.saintTitle}>
        {catholicContentWidgetEnabled ? (
          <WidgetFrame>
            <CatholicContentWidget id="widgetSaintOfTheDay" sections={['saint']} layout="card" headingLevel={4} cardStyle="flat" accentBar="none" headerStyle="hidden" showDate={false} accent={accent} />
          </WidgetFrame>
        ) : today?.saint ? (
          <SaintPanel
            heading={TODAY_TEXT.saintTitle}
            name={today.saint.name}
            rank={today.saint.rank || today.saint.title}
            summary={today.saint.summary}
            patronLabel={TODAY_TEXT.saintPatronOf}
            patronage={today.saint.patronage}
          />
        ) : null}
      </ExpandableBox>
    </PortalCard>
  )
  //#endregion
}
