import { useMemo, useState } from 'react'
import { KeyRound, Save, X, UserCog } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection } from '@app/components/form'
import { FormFileDropzone, FormRadioGroup, FormTextField } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Avatar, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { PASSWORD_HINT } from '@app/utilities/passwordRule'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { joinFilled } from '@app/utilities/valueConvert'
import { DonorProfileFields } from '../components/DonorProfileFields'
import { useCreateDonor, useDonor, useDonorCountries, useDonorPhoto, useDonorStates, useUpdateDonor, useUploadDonorPhoto } from '../hooks/useDonors'
import type { DonorFormValues } from '../types/Donor.types'
import { DONOR_PATHS, ROLE_OPTIONS, donorIdFromState, emptyDonor, lookupOptions, toCreateInput, toFormValues, toUpdateInput } from '../utils/donorUtils'
import { DONOR_FIELD_LIMITS, DONOR_FILE_LIMITS, donorSchema } from '../validators/Donor.validator'
import { SetPasswordModal } from './partials/SetPasswordModal'

/**
 * Add Donor (`/donors/add`) and Edit Donor (`/donors/edit`, the id in `location.state`) for the Admin (legacy `donor-add` and the admin edit of
 * `donor-profile`). An add sends the e-mail, the first password the Admin types (owner decision 2026-11-16) and the role, Donor or Admin
 * (review 2026-12-01); an e-mail that already has an account joins the organisation and keeps its password (the API's message says so). The e-mail cannot change on an edit; Set Password is
 * offered there for a donor. The photo is uploaded after the save, with the id of the saved donor.
 */
export default function DonorFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { pathname, state: routeState } = useLocation()
  const isEdit = pathname === DONOR_PATHS.edit
  const id = isEdit ? donorIdFromState(routeState) : undefined
  const access = useFeatureAccess(DONOR_PATHS.list)
  const existing = useDonor(id)
  const states = useDonorStates()
  const countries = useDonorCountries()
  const savedPhoto = useDonorPhoto(id, existing.data?.hasPhoto)
  const savedPhotoUrl = useObjectUrl(savedPhoto.data)
  const create = useCreateDonor()
  const update = useUpdateDonor()
  const uploadPhoto = useUploadDonorPhoto()
  //#endregion

  //#region States
  const pageTitle = isEdit ? 'Edit Donor' : 'Add Donor'
  const [formError, setFormError] = useState<string>()
  const [passwordOpen, setPasswordOpen] = useState(false)
  const today = todayIsoDate()
  //#endregion

  //#region Form
  const schema = useMemo(() => donorSchema(isEdit ? 'edit' : 'create', today), [isEdit, today])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<DonorFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyDonor(),
    values: existing.data ? toFormValues(existing.data) : undefined,
  })
  const [firstName, lastName, photo] = useWatch({ control, name: ['firstName', 'lastName', 'photo'] })
  //#endregion

  //#region Functions
  const newPhotoUrl = useObjectUrl(photo[0])
  const shownPhotoUrl = newPhotoUrl ?? savedPhotoUrl
  const stateOptions = useMemo(() => lookupOptions(states.data ?? []), [states.data])
  const countryOptions = useMemo(() => lookupOptions(countries.data ?? []), [countries.data])
  //#endregion

  //#region Handlers
  const handleValid = async (values: DonorFormValues) => {
    setFormError(undefined)
    let donorId = id ?? 0
    try {
      if (isEdit) {
        notify.result(pageTitle, await update.mutateAsync(toUpdateInput(donorId, values)))
      } else {
        const created = await create.mutateAsync(toCreateInput(values))
        donorId = created.data.userId
        notify.result(pageTitle, created)
      }
    } catch (e) {
      setFormError(errorMessage(e))
      return
    }
    const file = values.photo[0]
    if (file && donorId > 0) {
      try {
        await uploadPhoto.mutateAsync({ donorId, file })
      } catch (e) {
        notify.failure(pageTitle, e)
      }
    }
    void navigate(DONOR_PATHS.list)
  }

  const handleInvalid = (errors: FieldErrors<DonorFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }

  const handleCancel = () => { void navigate(DONOR_PATHS.list) }
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={DONOR_PATHS.list} replace />
  if ((isEdit && existing.isLoading) || states.isLoading || countries.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>
  if (states.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(states.error)}</Alert>
  if (countries.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(countries.error)}</Alert>

  return (
    <Stack gap={4}>
      <PageHeader
        id="txtPageTitle"
        title={pageTitle}
        actions={
          <Show when={isEdit && access.canWrite && existing.data?.userId !== undefined}>
            <Button id="btnSetPassword" variant="outline" startIcon={<Icon as={KeyRound} />} onClick={() => { setPasswordOpen(true) }}>Set Password</Button>
          </Show>
        }
      />
      <Form id="formDonor" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
        <FormRequiredNote id="txtRequiredNote" />

        <DonorProfileFields
          control={control}
          stateOptions={stateOptions}
          countryOptions={countryOptions}
          today={today}
          account={(
            <FormSection id="sectionAccount" icon={<Icon as={UserCog} />} title="Account">
              <Stack gap={2}>
                <FormFileDropzone id="fileDonorPhoto" control={control} name="photo" label="Photo" extensions={DONOR_FILE_LIMITS.extensions} maxSizeMb={DONOR_FILE_LIMITS.maxSizeMb} preview={<Avatar name={joinFilled([firstName, lastName], ' ') || 'Donor'} src={shownPhotoUrl} size="lg" />} />
              </Stack>
              <FormGrid cols={1}>
                <FormTextField id="txtEmail" control={control} name="email" label="Email" type="email" required={!isEdit} disabled={isEdit} placeholder="Enter email" maxLength={DONOR_FIELD_LIMITS.email} autoComplete="off" />
                <Show when={!isEdit}>
                  <FormRadioGroup id="rdoRole" control={control} name="roleId" legend="Role" required inline options={[...ROLE_OPTIONS]} />
                  <FormTextField id="txtPassword" control={control} name="password" label="Password" type="password" required placeholder="Enter password" maxLength={DONOR_FIELD_LIMITS.passwordMax} autoComplete="new-password" hint={PASSWORD_HINT} />
                  <FormTextField id="txtConfirmPassword" control={control} name="confirmPassword" label="Confirm Password" type="password" required placeholder="Enter confirm password" maxLength={DONOR_FIELD_LIMITS.passwordMax} autoComplete="new-password" />
                </Show>
              </FormGrid>
            </FormSection>
          )}
          footer={(
            <FormActions variant="footer">
              <Show when={access.canWrite}>
                <Button startIcon={<Icon as={Save} />} id="btnSaveDonor" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
              </Show>
              <Button startIcon={<Icon as={X} />} id="btnCancelDonor" variant="outline" onClick={handleCancel}>Cancel</Button>
            </FormActions>
          )}
        />
      </Form>
      <Show when={id !== undefined}>
        <SetPasswordModal donorId={id ?? 0} open={passwordOpen} pageTitle={pageTitle} onClose={() => { setPasswordOpen(false) }} />
      </Show>
    </Stack>
  )
  //#endregion
}
