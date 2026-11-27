import { useState } from 'react'
import { Plus } from '@app/components/icons/fontAwesome'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import type { RoleDialogTarget } from '../types/Role.types'
import { ROLE_LIST_PATH } from '../utils/roleUtils'
import { RoleModal } from './partials/RoleModal'
import { RolesTable } from './partials/RolesTable'

const PAGE_TITLE = 'Roles'

/**
 * Roles: the roles of the signed-in user's organisation, paged, searched and sorted on the server. Add Role, Edit and Delete show only with Write; a Read Only role opens a
 * role as View. The add and the rename are a dialog on the list; what each role may open is set on User Rights.
 */
export default function RoleListPage() {
  //#region Hooks
  const access = useFeatureAccess(ROLE_LIST_PATH)
  //#endregion

  //#region States
  const [dialog, setDialog] = useState<{ role: RoleDialogTarget } | null>(null)
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={access.canWrite}>
            <Button id="btnAddRole" startIcon={<Icon as={Plus} />} onClick={() => { setDialog({ role: null }) }}>Add Role</Button>
          </Show>
        }
      />
      <RolesTable canChange={access.canWrite} pageTitle={PAGE_TITLE} onOpen={(role) => { setDialog({ role }) }} />
      {dialog ? <RoleModal key={dialog.role?.roleId ?? 0} role={dialog.role} canChange={access.canWrite} pageTitle={PAGE_TITLE} onClose={() => { setDialog(null) }} /> : null}
    </Stack>
  )
  //#endregion
}
