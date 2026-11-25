import { Navigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useRouteIdentity } from '@modules/event-context'
import { useUserForm } from '../hooks/useUsers'
import { USER_LIST_PATH, toUserFormState } from '../utils/userUtils'
import { UserForm } from './partials/UserForm'

const PAGE_TITLE = 'User Details'

/**
 * Add (`/add-user`) and edit (`/edit-user`) a user of the organisation; the user id travels in the router state (rule F-22), an add has none. A Read Only role cannot add
 * (the page returns to the list) and sees an existing user without Save (the list opens it as View).
 */
export default function UserFormPage() {
  //#region Hooks
  const access = useFeatureAccess('/users')
  const formState = toUserFormState(useRouteIdentity())
  const form = useUserForm(formState.id ?? 0)
  //#endregion

  //#region Render
  if (formState.id === undefined && !access.canWrite) return <Navigate to={USER_LIST_PATH} replace />
  if (formState.id !== undefined && form.isLoading) return <PageSpinner />
  if (form.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(form.error)}</Alert>
  if (formState.id !== undefined && !form.data) return <PageSpinner />
  return (
    <Stack gap={4}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <UserForm key={form.data?.userId ?? 0} user={form.data ?? null} canChange={access.canWrite} pageTitle={PAGE_TITLE} />
    </Stack>
  )
  //#endregion
}
