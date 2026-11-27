import { PageHeader, Stack } from '@app/components/layout'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { usePortalRole } from '@app/hooks/usePortalRole'
import { AssignmentsList } from '../components/AssignmentsList'

const PAGE_TITLE = 'Assignments'

/**
 * Assignments: every assignment of the members of the scope, with the Diocese, Kind, Status (Current, Ending In 30 Days, Overdue, Ended) and Approval filters. Only
 * the Provincial adds, edits, ends and deletes (README 10.1); a Local Superior reads the own house's (a preview: the API decides).
 */
export default function AssignmentListPage() {
  //#region Hooks
  const access = useFeatureAccess(PORTAL_PATHS.assignments)
  const role = usePortalRole()
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <AssignmentsList pageTitle={PAGE_TITLE} canManage={access.canWrite && role.isProvincial} />
    </Stack>
  )
  //#endregion
}
