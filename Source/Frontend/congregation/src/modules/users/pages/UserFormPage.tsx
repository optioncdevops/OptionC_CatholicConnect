import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormTextField } from '@app/components/formControls'
import { PageHeader, Show, Stack, Text } from '@app/components/layout'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveUser, useUser, useUserHouses } from '../hooks/useUsers'
import type { PortalUser, PortalUserFormValues } from '../types/User.types'
import { EMPTY_USER, USER_PATHS, toHouseOptions, toUserFormValues, toUserInput, userIdFromState } from '../utils/userUtils'
import { USER_FIELD_LIMITS, portalUserSchema } from '../validators/User.validator'

interface UserFormProps {
  existing?: PortalUser
}

/** The form, once the edited user (if any) is read. */
function UserForm({ existing }: UserFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(PORTAL_PATHS.users)
  const houses = useUserHouses()
  const save = useSaveUser(existing?.id)
  //#endregion

  //#region States
  const isNew = existing === undefined
  const pageTitle = isNew ? 'Invite Local Superior' : 'Edit Local Superior'
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<PortalUserFormValues>({
    resolver: zodResolver(portalUserSchema),
    defaultValues: existing ? toUserFormValues(existing) : EMPTY_USER,
  })
  //#endregion

  //#region Functions
  const goToList = () => { void navigate(USER_PATHS.list) }
  //#endregion

  //#region Handlers
  const handleValid = async (values: PortalUserFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toUserInput(values)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<PortalUserFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Form id="formUser" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionLocalSuperior" title="Local Superior">
          <Show when={isNew}>
            <Text id="txtInviteUserNote" tone="muted" size="sm">The local superior receives an email with a link to choose a password and sign in.</Text>
          </Show>
          <FormGrid cols={2}>
            <FormTextField id="txtUserFirstName" control={control} name="firstName" label="First Name" required autoFocus placeholder="Enter first name" maxLength={USER_FIELD_LIMITS.name} />
            <FormTextField id="txtUserLastName" control={control} name="lastName" label="Last Name" required placeholder="Enter last name" maxLength={USER_FIELD_LIMITS.name} />
            <FormTextField id="txtUserEmail" control={control} name="email" label="Email" type="email" required placeholder="Enter email" maxLength={USER_FIELD_LIMITS.email} autoComplete="off" />
            <FormSelect id="ddlUserHouse" control={control} name="houseId" label="House" required placeholder="Select house" options={toHouseOptions(houses.data ?? [])} loading={houses.isFetching} />
          </FormGrid>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveUser" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelUser" variant="outline" onClick={goToList}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

/**
 * Invite Local Superior (`/add-user`) and Edit Local Superior (`/edit-user`, the user id in `location.state`), Provincial only like the list: first and last name,
 * e-mail and the house; the API mails the sign-in link to a new Local Superior. An edit reads the user first. Cancel and a saved form return to the list.
 */
export default function UserFormPage() {
  const { pathname, state } = useLocation()
  const isEdit = pathname === USER_PATHS.edit
  const id = userIdFromState(state)
  const existing = useUser(isEdit ? id : undefined)
  if (isEdit && id === undefined) return <Navigate to={USER_PATHS.list} replace />
  if (!isEdit) return <UserForm />
  if (existing.isLoading) return <PageSpinner />
  if (existing.error || !existing.data) return <Alert tone="danger" title="Edit Local Superior">{errorMessage(existing.error)}</Alert>
  return <UserForm key={existing.data.id} existing={existing.data} />
}
