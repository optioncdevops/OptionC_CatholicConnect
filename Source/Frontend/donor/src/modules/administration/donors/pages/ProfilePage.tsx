import { useMemo, useState } from 'react'
import { Save, X, History } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote } from '@app/components/form'
import { FormPanelSection } from '@app/components/form/FormPanel'
import { FormFileDropzone, FormTextField } from '@app/components/formControls'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, Avatar, Button, Icon, PageSpinner } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { joinFilled } from '@app/utilities/valueConvert'
import { DonorHistory } from '../components/DonorHistory'
import { DonorProfileFields } from '../components/DonorProfileFields'
import { useDonorCountries, useDonorStates, useMyPhoto, useMyProfile, useUpdateMyProfile, useUploadMyPhoto } from '../hooks/useDonors'
import type { DonorFormValues } from '../types/Donor.types'
import { emptyDonor, lookupOptions, toFormValues, toProfileInput } from '../utils/donorUtils'
import { DONOR_FIELD_LIMITS, DONOR_FILE_LIMITS, donorSchema } from '../validators/Donor.validator'

const PAGE_TITLE = 'My Profile'

/**
 * My Profile (`/profile`; legacy `donor-profile`): the signed-in user's own profile (Donor, and an Admin who opens the path), photo and My
 * History. The API takes the account from the token and ignores any e-mail or id in the body; the e-mail is shown read-only. It lives in the
 * donor module because it is the same record and form as Add / Edit Donor (rule F-1: a module never imports another).
 */
export default function ProfilePage() {
  //#region Hooks
  const navigate = useNavigate()
  const profile = useMyProfile()
  const states = useDonorStates()
  const countries = useDonorCountries()
  const savedPhoto = useMyPhoto(profile.data?.hasPhoto)
  const savedPhotoUrl = useObjectUrl(savedPhoto.data)
  const update = useUpdateMyProfile()
  const uploadPhoto = useUploadMyPhoto()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const today = todayIsoDate()
  //#endregion

  //#region Form
  const schema = useMemo(() => donorSchema('profile', today), [today])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<DonorFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyDonor(),
    values: profile.data ? toFormValues(profile.data) : undefined,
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
    try {
      notify.result(PAGE_TITLE, await update.mutateAsync(toProfileInput(values)))
    } catch (e) {
      setFormError(errorMessage(e))
      return
    }
    const file = values.photo[0]
    if (file) {
      try {
        await uploadPhoto.mutateAsync(file)
      } catch (e) {
        notify.failure(PAGE_TITLE, e)
      }
    }
  }

  const handleInvalid = (errors: FieldErrors<DonorFormValues>) => { notify.error(PAGE_TITLE, collectFieldErrorMessages(errors)) }

  const handleCancel = () => { void navigate('/dashboard') }
  //#endregion

  //#region Render
  if (profile.isLoading || states.isLoading || countries.isLoading) return <PageSpinner />
  if (profile.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(profile.error)}</Alert>
  if (states.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(states.error)}</Alert>
  if (countries.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(countries.error)}</Alert>

  return (
    <Stack gap={4}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formProfile" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE}>
        <FormRequiredNote id="txtRequiredNote" />

        <DonorProfileFields
          control={control}
          stateOptions={stateOptions}
          countryOptions={countryOptions}
          today={today}
          // Every section in one page panel with sub sections and the Save bar as its footer, as Add / Edit Donor (owner request 2026-12-07).
          singlePanel
          accountContent={(
            <>
              <Stack gap={2}>
                <FormFileDropzone id="fileProfilePhoto" control={control} name="photo" label="Photo" extensions={DONOR_FILE_LIMITS.extensions} maxSizeMb={DONOR_FILE_LIMITS.maxSizeMb} preview={<Avatar name={joinFilled([firstName, lastName], ' ') || 'Profile'} src={shownPhotoUrl} size="lg" />} />
              </Stack>
              <FormGrid>
                <FormTextField id="txtEmail" control={control} name="email" label="Email" type="email" disabled maxLength={DONOR_FIELD_LIMITS.email} />
              </FormGrid>
            </>
          )}
          extraSections={profile.data && (
            <FormPanelSection id="sectionMyHistory" icon={<Icon as={History} />} title="My History">
              <DonorHistory donor={profile.data} />
            </FormPanelSection>
          )}
          footer={(
            <FormActions variant="footer">
              <Button startIcon={<Icon as={Save} />} id="btnSaveProfile" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
              <Button startIcon={<Icon as={X} />} id="btnCancelProfile" variant="outline" onClick={handleCancel}>Cancel</Button>
            </FormActions>
          )}
        />
      </Form>
    </Stack>
  )
  //#endregion
}
