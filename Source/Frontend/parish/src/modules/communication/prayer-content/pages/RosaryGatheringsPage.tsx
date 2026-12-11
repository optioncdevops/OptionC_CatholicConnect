import { PageHeader, Stack } from '@app/components/layout'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { RosaryGatheringsSection } from './partials/RosaryGatheringsSection'

const PAGE_TITLE = 'Rosary Gatherings'

/** The Rosary Gatherings menu of Worship & Scheduling: the part of the Prayer Content administration that has a menu of its own. */
export default function RosaryGatheringsPage() {
  //#region Hooks
  const access = useFeatureAccess('/prayer-rosary-gatherings')
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <RosaryGatheringsSection pageTitle={PAGE_TITLE} canWrite={access.canWrite} />
    </Stack>
  )
  //#endregion
}
