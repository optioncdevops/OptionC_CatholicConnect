import { PageHeader, Stack } from '@app/components/layout'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { AbsencesList } from '../components/AbsencesList'

const PAGE_TITLE = 'Away & Abroad'

/**
 * Away & Abroad: every absence of the members of the scope (a Local Superior: the own house's residents), with the Diocese and Status (Away Now, Overdue, Planned,
 * Returned) filters, Add Absence, Edit, Record Return and Delete.
 */
export default function AbsenceListPage() {
  //#region Hooks
  const access = useFeatureAccess(PORTAL_PATHS.absences)
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <AbsencesList pageTitle={PAGE_TITLE} canWrite={access.canWrite} />
    </Stack>
  )
  //#endregion
}
