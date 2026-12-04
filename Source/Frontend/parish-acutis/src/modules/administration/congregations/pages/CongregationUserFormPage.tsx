import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSwitch, FormTextField } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useProvinceList } from '../hooks/useCongregations'
import { useSaveCongregationUser } from '../hooks/useCongregationUsers'
import type { CongregationUserFormValues } from '../types/CongregationUser.types'
import { CONGREGATION_PATHS, congregationUserStateFrom, emptyCongregationUser, toCongregationUserFormValues, toCongregationUserInput } from '../utils/congregationUtils'
import { CONGREGATION_USER_LIMITS, congregationUserSchema } from '../validators/CongregationUser.validator'

const PAGE_TITLE = 'Congregation User Details'

/** The provinces of the select: one page of 100 is enough for any congregation. */
const PROVINCE_PAGE_SIZE = 100

/**
 * Add a Provincial (`/add-congregation-user`) or edit a portal account (`/edit-congregation-user`) of a congregation; the congregation, the account id and its
 * Users tab row travel in `location.state`. An add creates a Provincial with a starting password the administrator tells the user (mail is off); an edit changes
 * the names, e-mail, status and, for a Provincial, the province. The province is required when the congregation has provinces (the API answers 422 otherwise).
 * Save and Cancel return to the Users tab of the congregation.
 */
export default function CongregationUserFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const route = congregationUserStateFrom(location.state)
  const isEdit = location.pathname === CONGREGATION_PATHS.editUser
  const user = isEdit ? route?.user : undefined
  const congregationId = route?.congregationId ?? 0
  const access = useFeatureAccess(CONGREGATION_PATHS.list)
  const save = useSaveCongregationUser(congregationId, user?.id)
  const provinces = useProvinceList({ congregationId, pageNumber: 1, pageSize: PROVINCE_PAGE_SIZE, sortBy: 'name' })
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<CongregationUserFormValues>({
    resolver: zodResolver(congregationUserSchema(!isEdit)),
    defaultValues: user ? toCongregationUserFormValues(user) : emptyCongregationUser(),
  })
  //#endregion

  //#region Functions
  const provinceOptions = useMemo(() => (provinces.data?.items ?? []).filter((province) => province.isActive || province.id === user?.provinceId).map((province) => ({ value: idToText(province.id), label: province.name })), [provinces.data, user])
  const isProvincial = user === undefined || user.role === 1
  const backToCongregation = () => { void navigate(CONGREGATION_PATHS.edit, { state: { id: congregationId, tab: 'users' } }) }
  //#endregion

  //#region Handlers
  const handleValid = async (values: CongregationUserFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync(toCongregationUserInput(values)))
      backToCongregation()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<CongregationUserFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (route === undefined || (isEdit && user === undefined)) return <Navigate to={CONGREGATION_PATHS.list} replace />
  if (!access.canWrite) return <Navigate to={CONGREGATION_PATHS.list} replace />

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formCongregationUser" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionAccount" title={isEdit ? 'Edit User' : 'Add Provincial'}>
          <FormGrid>
            <FormTextField id="txtUserFirstName" control={control} name="firstName" label="First Name" required autoFocus placeholder="Enter first name" maxLength={CONGREGATION_USER_LIMITS.name} />
            <FormTextField id="txtUserLastName" control={control} name="lastName" label="Last Name" required placeholder="Enter last name" maxLength={CONGREGATION_USER_LIMITS.name} />
            <FormTextField id="txtUserEmail" control={control} name="email" label="Email" type="email" required placeholder="Enter email (the login)" maxLength={CONGREGATION_USER_LIMITS.email} autoComplete="off" />
            <Show when={isProvincial}>
              <FormSelect id="ddlUserProvince" control={control} name="provinceId" label="Province" placeholder="Whole Congregation" loading={provinces.isLoading} options={provinceOptions} hint="Required when the congregation has provinces." />
            </Show>
            <Show when={isEdit}>
              <FormSwitch fieldAligned id="chkUserActive" control={control} name="isActive" label="Active" />
            </Show>
          </FormGrid>
        </FormSection>

        <Show when={!isEdit}>
          <FormSection id="sectionPassword" title="Password">
            <FormGrid>
              <FormTextField id="txtUserPassword" control={control} name="password" label="Password" type="password" required placeholder="Enter password" maxLength={CONGREGATION_USER_LIMITS.passwordMax} autoComplete="new-password" hint="8 to 40 characters with an upper-case letter, a lower-case letter, a digit and a special character." />
              <FormTextField id="txtUserConfirmPassword" control={control} name="confirmPassword" label="Confirm Password" type="password" required placeholder="Re-enter password" maxLength={CONGREGATION_USER_LIMITS.passwordMax} autoComplete="new-password" />
            </FormGrid>
          </FormSection>
        </Show>

        <FormActions>
          <Button startIcon={<Icon as={Save} />} id="btnSaveUser" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelUser" variant="outline" onClick={backToCongregation}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
