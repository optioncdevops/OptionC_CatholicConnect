import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { FormSelect, FormTextField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveUser, useUser, useUserHouses } from '../../hooks/useUsers'
import type { PortalUser, PortalUserFormValues } from '../../types/User.types'
import { EMPTY_USER, toHouseOptions, toUserFormValues, toUserInput } from '../../utils/userUtils'
import { USER_FIELD_LIMITS, portalUserSchema } from '../../validators/User.validator'

export interface UserFormModalProps {
  /** The page title: the title of every toast (rule F-11). */
  pageTitle: string
  /** The user to edit, or `undefined` to invite a Local Superior. */
  userId?: number
  onClose: () => void
}

interface UserFormProps extends UserFormModalProps {
  existing?: PortalUser
}

/** The fields of the dialog, once the edited user (if any) is read. */
function UserForm({ pageTitle, userId, existing, onClose }: UserFormProps) {
  //#region Hooks
  const houses = useUserHouses()
  const save = useSaveUser(userId)
  //#endregion

  //#region Form
  const isNew = userId === undefined
  const { control, handleSubmit } = useForm<PortalUserFormValues>({ resolver: zodResolver(portalUserSchema), defaultValues: existing ? toUserFormValues(existing) : EMPTY_USER })
  //#endregion

  //#region Handlers
  const onValid = (values: PortalUserFormValues) => {
    save.mutate(toUserInput(values), {
      onSuccess: (result) => { notify.result(pageTitle, result); onClose() },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const onInvalid = (errors: FieldErrors<PortalUserFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id={isNew ? 'dlgInviteUser' : 'dlgEditUser'}
      open
      onClose={onClose}
      title={isNew ? 'Invite Local Superior' : 'Edit Local Superior'}
      footer={(
        <>
          <Button id="btnSaveUser" variant="primary" startIcon={<Icon as={Save} />} loading={save.isPending} onClick={() => { void submit() }}>Save</Button>
          <Button id="btnCancelUser" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <Show when={isNew}>
          <Text id="txtInviteUserNote" tone="muted" size="sm">The local superior receives an email with a link to choose a password and sign in.</Text>
        </Show>
        <FormTextField id="txtUserFirstName" control={control} name="firstName" label="First Name" required autoFocus placeholder="Enter first name" maxLength={USER_FIELD_LIMITS.name} />
        <FormTextField id="txtUserLastName" control={control} name="lastName" label="Last Name" required placeholder="Enter last name" maxLength={USER_FIELD_LIMITS.name} />
        <FormTextField id="txtUserEmail" control={control} name="email" label="Email" type="email" required placeholder="Enter email" maxLength={USER_FIELD_LIMITS.email} autoComplete="off" />
        <FormSelect id="ddlUserHouse" control={control} name="houseId" label="House" required placeholder="Select house" options={toHouseOptions(houses.data ?? [])} loading={houses.isFetching} />
      </Stack>
    </Modal>
  )
  //#endregion
}

/** The Invite Local Superior and Edit Local Superior dialog: first and last name, e-mail and the house. An edit reads the user first. */
export function UserFormModal(props: UserFormModalProps) {
  const existing = useUser(props.userId)
  if (props.userId === undefined) return <UserForm {...props} />
  if (existing.isLoading) return <PageSpinner />
  if (existing.error || !existing.data) return <Alert tone="danger" title={props.pageTitle}>{errorMessage(existing.error)}</Alert>
  return <UserForm {...props} existing={existing.data} />
}
