import { Plus } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import type { UserFormState } from '../types/User.types'
import { UsersTable } from './partials/UsersTable'

const PAGE_TITLE = 'Users'

/**
 * Users: the staff who work on the events of the signed-in user's organisation (Event Manager accounts), paged, searched and sorted on the server. Add User, Edit, Set
 * Password and Delete show only with Write; a Read Only role opens a user as View.
 */
export default function UserListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/users')
  //#endregion

  //#region Handlers
  const addUser = () => {
    const formState: UserFormState = {}
    void navigate('/add-user', { state: formState })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={access.canWrite}>
            <Button id="btnAddUser" startIcon={<Icon as={Plus} />} onClick={addUser}>Add User</Button>
          </Show>
        }
      />
      <UsersTable canChange={access.canWrite} pageTitle={PAGE_TITLE} />
    </Stack>
  )
  //#endregion
}
