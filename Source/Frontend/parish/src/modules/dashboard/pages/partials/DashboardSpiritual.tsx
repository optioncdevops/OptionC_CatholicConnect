import { Row, Stack, Text } from '@app/components/layout'
import { CatholicContentWidget, catholicContentWidgetEnabled } from '@app/components/integrations'
import { Icon, TextLink } from '@app/components/ui'
import { ExpandableBox, PortalCard, QuadGrid, SectionHeading } from '@app/components/portal'
import { BookMarked, BookOpen, Church, HandHeart } from '@app/components/icons/fontAwesome'
import { WidgetFrame } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useTheme } from '@app/stores/themeStore'
import { useDashboardLiturgy } from '../../hooks/useDashboardContent'
import { DASHBOARD_CONTENT_PATHS } from '../../validators/Dashboard.validator'
import { DashboardGospel } from './DashboardGospel'
import { DashboardReadings } from './DashboardReadings'

/** The widget's accent, the application's primary colour in each theme (primary-700 and primary-300 of the theme): the widget's documented `accent` option takes a hex colour, not a CSS variable. */
const WIDGET_ACCENT = Object.freeze({ light: '#5a33a3', dark: '#b79bec' } as const)

/** The public pages of the United States Conference of Catholic Bishops with the same kind of content, for a day the widget's provider cannot be reached. */
const USCCB_LINKS = Object.freeze({ readings: 'https://bible.usccb.org/daily-bible-reading', prayers: 'https://www.usccb.org/prayers' } as const)

/**
 * Spiritual Life: a heading and the four daily cards as a 2 x 2 grid whose rows line up (`QuadGrid`: the two cards of a row are the same height): Today's Gospel beside the Saint of the Day, Today's Mass Readings beside the Prayer of the Day.
 * Each is one dashboard card (`PortalCard`: the same tinted header with an icon and the title as every other card) holding the Catholic Content widget, so all of them look alike. The widget is used through its own documented settings:
 * all four use the widget's documented embed settings `cardStyle` flat, `accentBar` none, `headerStyle` hidden, no credit and no attribution (the widget's defaults for the picture). The sections, layouts, key and accent are the same as before; nothing of the widget itself is altered. A long saint story is folded with Read More (`ExpandableBox`), and a line under the cards links to the readings and prayers on the USCCB website. The dashboard has no Daily
 * Reading link here (the page keeps its sidebar entry and its Quick Access shortcut). A build without the widget falls back to the parish liturgy calendar for a role that may read it; with neither the section is left out.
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
  const look = { cardStyle: 'flat', accentBar: 'none', headerStyle: 'hidden', showDate: false, accent } as const

  return (
    <Stack as="section" id="sectionDashboardSpiritual" aria-labelledby="hdgDashboardSpiritual" gap={3}>
      <SectionHeading id="hdgDashboardSpiritual" title="Spiritual Life" />
      {catholicContentWidgetEnabled ? (
        <>
          <QuadGrid
            id="gridDashboardSpiritual"
            clipBottomRight
            topLeft={<PortalCard id="cardDashboardGospel" title="Today's Gospel" icon={<Icon as={BookOpen} size="md" />}><WidgetFrame><CatholicContentWidget id="widgetGospelOfTheDay" sections={['gospel']} layout="compact" headingLevel={4} showCredit={false} {...look} /></WidgetFrame></PortalCard>}
            bottomLeft={<PortalCard id="cardDashboardReadings" title="Today's Mass Readings" icon={<Icon as={BookMarked} size="md" />}><WidgetFrame><CatholicContentWidget id="widgetReadingsOfTheDay" sections={['massreadings']} layout="compact" headingLevel={4} {...look} /></WidgetFrame></PortalCard>}
            topRight={<PortalCard id="cardDashboardSaint" title="Saint of the Day" icon={<Icon as={Church} size="md" />}><ExpandableBox id="areaDashboardSaint" label="Saint of the Day"><WidgetFrame><CatholicContentWidget id="widgetSaintOfTheDay" sections={['saint']} layout="card" headingLevel={4} {...look} /></WidgetFrame></ExpandableBox></PortalCard>}
            bottomRight={<PortalCard id="cardDashboardPrayer" scroll title="Prayer of the Day" icon={<Icon as={HandHeart} size="md" />}><WidgetFrame><CatholicContentWidget id="widgetPrayerOfTheDay" sections={['prayer']} layout="compact" headingLevel={4} {...look} /></WidgetFrame></PortalCard>}
          />
          {/* Always shown: the widget gives no sign when its provider is down, so the way to read the content elsewhere cannot wait for one. */}
          <Row gap={3} wrap>
            <Text size="sm" tone="muted">Also on the website of the U.S. bishops:</Text>
            <TextLink id="lnkDashboardUsccbReadings" href={USCCB_LINKS.readings}>Daily Readings</TextLink>
            <TextLink id="lnkDashboardUsccbPrayers" href={USCCB_LINKS.prayers}>Prayers</TextLink>
          </Row>
        </>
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
