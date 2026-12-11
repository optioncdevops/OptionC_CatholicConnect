import { PageHeader, Stack } from '@app/components/layout'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { NovenasSection } from './partials/NovenasSection'

const PAGE_TITLE = 'Novenas'

/** The Novenas menu of Worship & Scheduling: the part of the Prayer Content administration that has a menu of its own. */
export default function NovenasPage() {
  //#region Hooks
  const access = useFeatureAccess('/prayer-novenas')
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <NovenasSection pageTitle={PAGE_TITLE} canWrite={access.canWrite} />
    </Stack>
  )
  //#endregion
}
