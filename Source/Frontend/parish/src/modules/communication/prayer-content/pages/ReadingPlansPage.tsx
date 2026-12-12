import { PageHeader, Stack } from '@app/components/layout'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { ReadingPlansSection } from './partials/ReadingPlansSection'

const PAGE_TITLE = 'Reading Plans'

/** The Reading Plans menu of Worship & Scheduling: the reading plans of the Bible Readings tab. */
export default function ReadingPlansPage() {
  //#region Hooks
  const access = useFeatureAccess('/prayer-reading-plans')
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <ReadingPlansSection pageTitle={PAGE_TITLE} canWrite={access.canWrite} />
    </Stack>
  )
  //#endregion
}
