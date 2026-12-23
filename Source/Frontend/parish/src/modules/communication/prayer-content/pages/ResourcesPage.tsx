import { Stack } from '@app/components/layout'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { ResourcesSection } from './partials/ResourcesSection'

const PAGE_TITLE = 'Resources'

/** The Resources menu of Worship & Scheduling: the part of the Prayer Content administration that has a menu of its own. */
export default function ResourcesPage() {
  //#region Hooks
  const access = useFeatureAccess('/prayer-resources')
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <ResourcesSection pageTitle={PAGE_TITLE} canWrite={access.canWrite} />
    </Stack>
  )
  //#endregion
}
