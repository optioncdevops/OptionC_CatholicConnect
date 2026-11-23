import { useEffect, useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormSelect, FormSwitch, FormTextField } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText, toPositiveInt } from '@app/utilities/valueConvert'
import { useProvinceList } from '../../hooks/useCongregations'
import { useSaveCongregationUser } from '../../hooks/useCongregationUsers'
import type { CongregationUserFormValues, CongregationUserSummary } from '../../types/CongregationUser.types'
import { CONGREGATION_USER_LIMITS, congregationUserSchema } from '../../validators/CongregationUser.validator'

const EMPTY_VALUES: CongregationUserFormValues = { firstName: '', lastName: '', email: '', provinceId: '', password: '', confirmPassword: '', isActive: true }

/** The provinces of the select: one page of 100 is enough for any congregation. */
const PROVINCE_PAGE_SIZE = 100

/**
 * The Add Provincial / Edit User dialog of the Users tab. An add creates a Provincial with a starting password the administrator tells the user (mail is off);
 * an edit changes the names, e-mail, status and, for a Provincial, the province. The province is required when the congregation has provinces (the API answers
 * 422 otherwise). Closes only after a successful save or Cancel.
 */
export default function CongregationUserFormModal({ congregationId, user, open, pageTitle, onClose }: { congregationId: number; user: CongregationUserSummary | undefined; open: boolean; pageTitle: string; onClose: () => void }) {
  //#region Hooks
  const isAdd = user === undefined
  const save = useSaveCongregationUser(congregationId, user?.id)
  const provinces = useProvinceList({ congregationId, pageNumber: 1, pageSize: PROVINCE_PAGE_SIZE, sortBy: 'name' })
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting } } = useForm<CongregationUserFormValues>({ resolver: zodResolver(congregationUserSchema(isAdd)), defaultValues: EMPTY_VALUES })
  //#endregion

  //#region Effects
  useEffect(() => {
    if (!open) return
    reset(user ? { firstName: user.firstName, lastName: user.lastName, email: user.email, provinceId: idToText(user.provinceId), password: '', confirmPassword: '', isActive: user.isActive } : EMPTY_VALUES)
  }, [open, user, reset])
  //#endregion

  //#region Functions
  const provinceOptions = useMemo(() => (provinces.data?.items ?? []).filter((province) => province.isActive || province.id === user?.provinceId).map((province) => ({ value: String(province.id), label: province.name })), [provinces.data, user])
  const isProvincial = user === undefined || user.role === 1
  //#endregion

  //#region Handlers
  const handleClose = () => {
    setFormError(undefined)
    onClose()
  }

  const handleValid = async (values: CongregationUserFormValues) => {
    setFormError(undefined)
    try {
      const provinceId = toPositiveInt(values.provinceId) ?? null
      notify.result(pageTitle, await save.mutateAsync({ firstName: values.firstName.trim(), lastName: values.lastName.trim(), email: values.email.trim(), provinceId, password: values.password, confirmPassword: values.confirmPassword, isActive: values.isActive }))
      handleClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<CongregationUserFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  return (
    <Modal id="dlgCongregationUser" open={open} onClose={handleClose} title={isAdd ? 'Add Provincial' : 'Edit User'} size="lg">
      <Form id="formCongregationUser" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={pageTitle}>
        <FormGrid>
          <FormTextField id="txtUserFirstName" control={control} name="firstName" label="First Name" required autoFocus placeholder="Enter first name" maxLength={CONGREGATION_USER_LIMITS.name} />
          <FormTextField id="txtUserLastName" control={control} name="lastName" label="Last Name" required placeholder="Enter last name" maxLength={CONGREGATION_USER_LIMITS.name} />
          <FormTextField id="txtUserEmail" control={control} name="email" label="Email" type="email" required placeholder="Enter email (the login)" maxLength={CONGREGATION_USER_LIMITS.email} autoComplete="off" />
          <Show when={isProvincial}>
            <FormSelect id="ddlUserProvince" control={control} name="provinceId" label="Province" placeholder="Whole Congregation" loading={provinces.isLoading} options={provinceOptions} hint="Required when the congregation has provinces." />
          </Show>
          <Show when={isAdd}>
            <FormTextField id="txtUserPassword" control={control} name="password" label="Password" type="password" required placeholder="Enter password" maxLength={CONGREGATION_USER_LIMITS.passwordMax} autoComplete="new-password" hint="8 to 40 characters with an upper-case letter, a lower-case letter, a digit and a special character." />
            <FormTextField id="txtUserConfirmPassword" control={control} name="confirmPassword" label="Confirm Password" type="password" required placeholder="Re-enter password" maxLength={CONGREGATION_USER_LIMITS.passwordMax} autoComplete="new-password" />
          </Show>
        </FormGrid>
        <Show when={!isAdd}>
          <FormSwitch id="chkUserActive" control={control} name="isActive" label="Active" />
        </Show>
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Save} />} id="btnSaveUser" type="submit" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelUser" variant="outline" onClick={handleClose}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
