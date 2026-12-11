import { PageHeader, Stack } from '@app/components/layout'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { AdorationHoursSection } from './partials/AdorationHoursSection'

const PAGE_TITLE = 'Adoration Hours'

/** The Adoration Hours menu of Worship & Scheduling: the part of the Prayer Content administration that has a menu of its own. */
export default function AdorationHoursPage() {
  //#region Hooks
  const access = useFeatureAccess('/prayer-adoration-hours')
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <AdorationHoursSection pageTitle={PAGE_TITLE} canWrite={access.canWrite} />
    </Stack>
  )
  //#endregion
}
