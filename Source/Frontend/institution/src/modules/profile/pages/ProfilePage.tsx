import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormTextField } from '@app/components/formControls'
import { Fact, Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useSession } from '@app/stores/sessionStore'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useProfileDetails, useUpdateProfile } from '../hooks/useProfile'
import type { ProfileFormValues } from '../types/Profile.types'
import { emptyProfile, lastSignInText, profileFullName, toProfileFormValues, toProfileInput } from '../utils/profileUtils'
import { PROFILE_FIELD_LIMITS, profileSchema } from '../validators/Profile.validator'

const PAGE_TITLE = 'My Profile'

/**
 * My Profile of the signed-in institution user (IN20, `Profile/GetProfile` and `Profile/UpdateProfile`): the first and last name can be changed; the e-mail,
 * the portal role, the job role and the institution are shown read only (the Institution Admin manages them on Staff). After a save the header shows the new name.
 */
export default function ProfilePage() {
  //#region Hooks
  const access = useFeatureAccess(PORTAL_PATHS.profile)
  const details = useProfileDetails()
  const update = useUpdateProfile()
  const token = useSession((state) => state.token)
  const user = useSession((state) => state.user)
  const roles = useSession((state) => state.roles)
  const menu = useSession((state) => state.menu)
  const login = useSession((state) => state.login)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting, isDirty } } = useForm<ProfileFormValues>({
    resolver: zodResolver(profileSchema),
    defaultValues: emptyProfile(),
    values: details.data ? toProfileFormValues(details.data) : undefined,
  })
  //#endregion

  //#region Handlers
  const handleValid = async (values: ProfileFormValues) => {
    setFormError(undefined)
    try {
      const input = toProfileInput(values)
      const result = await update.mutateAsync(input)
      if (token && user) login(token, { ...user, name: profileFullName(input) }, roles, menu)
      notify.result(PAGE_TITLE, result)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ProfileFormValues>) => { notify.error(PAGE_TITLE, collectFieldErrorMessages(errors)) }

  const handleCancel = () => {
    setFormError(undefined)
    reset(details.data ? toProfileFormValues(details.data) : emptyProfile())
  }
  //#endregion

  //#region Render
  if (details.isLoading) return <PageSpinner />
  if (details.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(details.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} description={details.data?.institutionName} />
      <Form id="formProfile" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionAccountInformation" title="Account Information">
          <FormGrid cols={3}>
            <FormTextField id="txtFirstName" control={control} name="firstName" label="First Name" required autoFocus placeholder="Enter first name" maxLength={PROFILE_FIELD_LIMITS.firstName} autoComplete="given-name" />
            <FormTextField id="txtLastName" control={control} name="lastName" label="Last Name" required placeholder="Enter last name" maxLength={PROFILE_FIELD_LIMITS.lastName} autoComplete="family-name" />
            <FormTextField id="txtEmail" control={control} name="email" label="Email" type="email" disabled placeholder="Enter email" maxLength={PROFILE_FIELD_LIMITS.email} hint="The e-mail is the sign-in name of the account and cannot be changed here." />
          </FormGrid>
        </FormSection>
        <FormSection id="cardInstitutionDetails" title="Institution Details">
          <Grid cols={4}>
            <Fact id="txtProfileInstitution" label="Institution" value={details.data?.institutionName} />
            <Fact id="txtProfileRole" label="Portal Role" value={details.data?.roleName} />
            <Fact id="txtProfileJobRole" label="Job Role" value={details.data?.jobRoleName} />
            <Fact id="txtProfileLastSignIn" label="Last Sign In" value={lastSignInText(details.data)} />
          </Grid>
        </FormSection>
        <Show when={access.canWrite}>
          <FormActions variant="inline">
            <Button startIcon={<Icon as={Save} />} id="btnSaveProfile" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
            <Button startIcon={<Icon as={X} />} id="btnCancelProfile" variant="outline" onClick={handleCancel} disabled={isSubmitting}>Cancel</Button>
          </FormActions>
        </Show>
      </Form>
    </Stack>
  )
  //#endregion
}
