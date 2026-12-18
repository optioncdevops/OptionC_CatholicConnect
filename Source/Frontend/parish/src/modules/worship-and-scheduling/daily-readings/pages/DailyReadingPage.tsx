import { CatholicContentWidget, catholicContentWidgetEnabled } from '@app/components/integrations'
import { BookMarked } from '@app/components/icons/fontAwesome'
import { PageHeader, PagePanel, Row, Stack, Text } from '@app/components/layout'
import { EmptyState, Icon, SecondaryCard, TextLink } from '@app/components/ui'
import { WidgetFrame } from '@app/components/workspace'
import { USCCB_DAILY_READINGS_URL } from '../utils/dailyReadingUtils'

const PAGE_TITLE = 'Daily Reading'

/**
 * Daily Reading (menu feature 63): today's Mass readings from the Catholic Content widget and nothing else; the parish no longer enters readings of its own (owner decision 2026-12-16).
 * The link to the website of the U.S. bishops is always shown: the widget gives no sign when its provider is down.
 */
export default function DailyReadingPage() {
  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
      {catholicContentWidgetEnabled ? (
        <WidgetFrame><CatholicContentWidget id="widgetMassReadings" sections={['reading']} layout="card" headingLevel={2} cardStyle="flat" accentBar="none" headerStyle="hidden" /></WidgetFrame>
      ) : (
        <SecondaryCard id="cardMassReadingsEmpty">
          <EmptyState icon={<Icon as={BookMarked} size="lg" />} title="No Mass Readings Here" description="Read them on the website of the U.S. bishops." />
        </SecondaryCard>
      )}
      <Row gap={3} wrap>
        <Text size="sm" tone="muted">Also on the website of the U.S. bishops:</Text>
        <TextLink id="lnkUsccbDailyReadings" href={USCCB_DAILY_READINGS_URL}>Daily Readings</TextLink>
      </Row>
      </PagePanel>
    </Stack>
  )
  //#endregion
}
