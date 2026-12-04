import { Plus } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { PageHeader, Stack } from '@app/components/layout'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { usePortalRole } from '@app/hooks/usePortalRole'
import { Button, Icon } from '@app/components/ui'
import { AssignmentsList } from '../components/AssignmentsList'
import { MEMBER_PATHS } from '../utils/memberUtils'

const PAGE_TITLE = 'Assignments'

/**
 * Assignments: every assignment of the members of the scope, with the Diocese, Kind, Status (Current, Ending In 30 Days, Overdue, Ended) and Approval filters. Only
 * the Provincial adds, edits, ends and deletes (README 10.1); a Local Superior reads the own house's (a preview: the API decides).
 */
export default function AssignmentListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(PORTAL_PATHS.assignments)
  const role = usePortalRole()
  const canManage = access.canWrite && role.isProvincial
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={canManage ? <Button id="btnAddAssignment" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(MEMBER_PATHS.addAssignment, { state: {} }) }}>Add Assignment</Button> : undefined}
      />
      <AssignmentsList pageTitle={PAGE_TITLE} canManage={canManage} />
    </Stack>
  )
  //#endregion
}
