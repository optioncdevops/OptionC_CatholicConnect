import { errorMessage } from '@app/api/unwrapEnvelope'
import { CatholicContentWidget, catholicContentWidgetEnabled } from '@app/components/integrations'
import { Show } from '@app/components/layout'
import { SplitGrid } from '@app/components/prayer'
import { Alert } from '@app/components/ui'
import { WidgetFrame } from '@app/components/workspace'
import { useTodayReadings } from '../../hooks/useReadings'
import { findGospel } from '../../utils/readingUtils'
import { GospelCard } from './GospelCard'
import { ReadingPlanCard } from './ReadingPlanCard'

interface BibleReadingsSectionProps {
  pageTitle: string
  canWrite: boolean
}

/** The Gospel card of the parish database (the readings staff enter in Prayer Content); used when this build has no Catholic Content widget. */
function ParishDatabaseGospel({ pageTitle }: { pageTitle: string }) {
  //#region Hooks
  const today = useTodayReadings()
  //#endregion

  //#region Render
  const gospel = findGospel(today.data)
  const sourceUrl = today.data?.sourceUrl ?? ''
  return (
    <>
      <Show when={today.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(today.error)}</Alert>
      </Show>
      <Show when={gospel}>
        {gospel ? <GospelCard gospel={gospel} sourceUrl={sourceUrl} /> : null}
      </Show>
    </>
  )
  //#endregion
}

/**
 * The Bible Readings tab, as in the parish prototype: today's Gospel and the Bible readings for Mass (First Reading, Responsorial Psalm, Gospel Acclamation, Gospel) beside the reading plan. They come from the Catholic Content widget (its `gospel`
 * and `massreadings` sections, the same source as the dashboard); a build without the widget script and key (`catholicContentWidgetEnabled` false) shows the Gospel card from the parish database instead.
 */
export function BibleReadingsSection({ pageTitle, canWrite }: BibleReadingsSectionProps) {
  //#region Render
  const main = catholicContentWidgetEnabled
    ? <WidgetFrame><CatholicContentWidget id="widgetTodaysGospel" sections={['gospel', 'massreadings']} layout="card" headingLevel={3} showDate={false} /></WidgetFrame>
    : <ParishDatabaseGospel pageTitle={pageTitle} />
  return <SplitGrid main={main} side={<ReadingPlanCard pageTitle={pageTitle} canWrite={canWrite} />} />
  //#endregion
}
