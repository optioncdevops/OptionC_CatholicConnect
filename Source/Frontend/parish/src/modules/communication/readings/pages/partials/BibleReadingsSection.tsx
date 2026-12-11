import { errorMessage } from '@app/api/unwrapEnvelope'
import { Show } from '@app/components/layout'
import { SplitGrid } from '@app/components/prayer'
import { Alert } from '@app/components/ui'
import { useTodayReadings } from '../../hooks/useReadings'
import { findGospel } from '../../utils/readingUtils'
import { DailyReadingsCard } from './DailyReadingsCard'
import { GospelCard } from './GospelCard'
import { ReadingPlanCard } from './ReadingPlanCard'

interface BibleReadingsSectionProps {
  pageTitle: string
  canWrite: boolean
}

/** The Bible Readings tab: today's Gospel card and the Mass readings card, both from the parish database (the readings staff enter in Prayer Content), plus the reading plan. */
export function BibleReadingsSection({ pageTitle, canWrite }: BibleReadingsSectionProps) {
  //#region Hooks
  const today = useTodayReadings()
  //#endregion

  //#region Render
  const gospel = findGospel(today.data)
  const sourceUrl = today.data?.sourceUrl ?? ''
  const main = (
    <>
      <Show when={today.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(today.error)}</Alert>
      </Show>
      <DailyReadingsCard />
      <Show when={gospel}>
        {gospel ? <GospelCard gospel={gospel} sourceUrl={sourceUrl} /> : null}
      </Show>
    </>
  )
  return <SplitGrid main={main} side={<ReadingPlanCard pageTitle={pageTitle} canWrite={canWrite} />} />
  //#endregion
}
