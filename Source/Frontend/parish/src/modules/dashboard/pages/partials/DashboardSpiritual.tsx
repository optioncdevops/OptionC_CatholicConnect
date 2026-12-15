import { Stack } from '@app/components/layout'
import { CatholicContentWidget, catholicContentWidgetEnabled } from '@app/components/integrations'
import { PortalCard, SectionHeading, SplitColumns } from '@app/components/portal'
import { WidgetFrame } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useTheme } from '@app/stores/themeStore'
import { useDashboardLiturgy } from '../../hooks/useDashboardContent'
import { DASHBOARD_CONTENT_PATHS } from '../../validators/Dashboard.validator'
import { DashboardGospel } from './DashboardGospel'
import { DashboardReadings } from './DashboardReadings'

/** The widget's accent, the application's primary colour in each theme (primary-700 and primary-300 of the theme): the widget's documented `accent` option takes a hex colour, not a CSS variable. */
const WIDGET_ACCENT = Object.freeze({ light: '#5a33a3', dark: '#b79bec' } as const)

/**
 * Spiritual Life: a heading and two independently flowing columns of about 60 : 40 from a laptop up (one column below, each part as tall as its own content). The content is the unchanged Catholic Content widget, configured exactly as
 * before (the same sections, layouts, key and accent, inside the existing `WidgetFrame`; nothing of the widget or its component is altered, and each box keeps the provider's attribution): Today's Gospel and Today's Mass Readings on the left, the
 * Saint of the Day and the Prayer of the Day on the right. The widget draws its own cards and Read controls. The dashboard has no Daily Reading link here (the Daily Reading page keeps its sidebar entry and its Quick Access shortcut). A
 * build without the widget falls back to the parish liturgy calendar for a role that may read it (the Gospel and the readings in one card); with neither the section is left out.
 */
export function DashboardSpiritual() {
  //#region Hooks
  const theme = useTheme((state) => state.mode)
  const liturgyAccess = useFeatureAccess(DASHBOARD_CONTENT_PATHS.liturgy)
  const liturgy = useDashboardLiturgy(liturgyAccess.canRead && !catholicContentWidgetEnabled)
  //#endregion

  //#region Render
  if (!catholicContentWidgetEnabled && !liturgyAccess.canRead) return null
  const accent = theme === 'dark' ? WIDGET_ACCENT.dark : WIDGET_ACCENT.light
  const lit = { day: liturgy.data?.today, isLoading: liturgy.isLoading, error: liturgy.error }

  return (
    <Stack as="section" id="sectionDashboardSpiritual" aria-labelledby="hdgDashboardSpiritual" gap={3}>
      <SectionHeading id="hdgDashboardSpiritual" title="Spiritual Life" />
      {catholicContentWidgetEnabled ? (
        <SplitColumns
          id="gridDashboardSpiritual"
          left={
            <>
              <WidgetFrame><CatholicContentWidget id="widgetGospelOfTheDay" sections={['gospel']} layout="card" headingLevel={3} showDate={false} showCredit={false} accent={accent} /></WidgetFrame>
              <WidgetFrame><CatholicContentWidget id="widgetReadingsOfTheDay" sections={['massreadings']} layout="compact" headingLevel={3} showDate={false} accent={accent} /></WidgetFrame>
            </>
          }
          right={
            <>
              <WidgetFrame><CatholicContentWidget id="widgetSaintOfTheDay" sections={['saint']} layout="card" headingLevel={3} showDate={false} accent={accent} /></WidgetFrame>
              <WidgetFrame><CatholicContentWidget id="widgetPrayerOfTheDay" sections={['prayer']} layout="card" headingLevel={3} showDate={false} accent={accent} /></WidgetFrame>
            </>
          }
        />
      ) : (
        <PortalCard id="cardDashboardToday">
          <DashboardGospel day={lit.day} isLoading={lit.isLoading} error={lit.error} />
          <DashboardReadings day={lit.day} isLoading={lit.isLoading} error={lit.error} />
        </PortalCard>
      )}
    </Stack>
  )
  //#endregion
}
