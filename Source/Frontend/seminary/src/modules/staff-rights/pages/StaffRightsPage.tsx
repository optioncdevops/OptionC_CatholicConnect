import { PageHeader, Stack } from '@app/components/layout'
import { STAFF_RIGHTS_TITLE } from '../utils/staffRightsUtils'
import { UserRightsMatrix } from './partials/UserRightsMatrix'

/**
 * Administration > Staff Rights: User Rights, a tick per menu per staff member. The staff list itself (add, edit, end access) is the Staff tab of User Details.
 * Seminary API: `Staff/GetUserRights`, `Staff/SaveUserRights` (feature 12).
 */
export default function StaffRightsPage() {
  //#region Render
  return (
    <Stack gap={5}>
      <PageHeader id="txtPageTitle" title={STAFF_RIGHTS_TITLE} breadcrumbs={[{ label: 'Administration' }, { label: STAFF_RIGHTS_TITLE }]} />
      <UserRightsMatrix />
    </Stack>
  )
  //#endregion
}
