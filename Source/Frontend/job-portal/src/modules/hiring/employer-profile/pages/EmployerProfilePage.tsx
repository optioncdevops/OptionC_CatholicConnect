import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRichTextEditor, FormSection, FormSpan, FormTextField } from '@app/components/formControls'
import { Fact, PageHeader, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useEmployerProfile, useSaveEmployerProfile, useUploadEmployerLogo } from '../hooks/useEmployerProfile'
import type { EmployerProfileFormValues } from '../types/EmployerProfile.types'
import { emptyEmployerProfile, toEmployerProfileFormValues, toEmployerProfileInput } from '../utils/employerProfileUtils'
import { EMPLOYER_FIELD_LIMITS, EMPLOYER_LOGO_HINT, employerProfileSchema } from '../validators/EmployerProfile.validator'
import { EmployerLogoCard } from './partials/EmployerLogoCard'

const PAGE_TITLE = 'Employer Profile'

/**
 * Employer Profile (`/employer-profile`, posters only): what job seekers read about the poster's diocese, parish or organization. The unit name is read only
 * (it comes from Catholic Connect); About (rich text), Website (https) and the logo are the poster's; Save sends the profile, then the picked logo. The router's
 * poster guard sends a Job Seeker to the dashboard (the API refuses them with a 403 anyway).
 */
export default function EmployerProfilePage() {
  //#region Hooks
  const navigate = useNavigate()
  const profile = useEmployerProfile()
  const save = useSaveEmployerProfile()
  const uploadLogo = useUploadEmployerLogo()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [logoQueue, setLogoQueue] = useState<File[]>([])
  //#endregion

  //#region Form
  const values = useMemo(() => (profile.data ? toEmployerProfileFormValues(profile.data) : undefined), [profile.data])
  const { control, handleSubmit, reset, formState: { isSubmitting, isDirty } } = useForm<EmployerProfileFormValues>({ resolver: zodResolver(employerProfileSchema), defaultValues: emptyEmployerProfile(), values, resetOptions: { keepDirtyValues: true } })
  //#endregion

  //#region Handlers
  const handleValid = async (v: EmployerProfileFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync(toEmployerProfileInput(v)))
      reset(v)
    } catch (e) {
      setFormError(errorMessage(e))
      return
    }
    const [logo] = logoQueue
    if (!logo) return
    try {
      notify.result(PAGE_TITLE, await uploadLogo.mutateAsync(logo))
      setLogoQueue([])
    } catch (e) {
      notify.failure(PAGE_TITLE, e)
    }
  }

  const handleInvalid = (errors: FieldErrors<EmployerProfileFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (profile.isLoading) return <PageSpinner />
  if (profile.error || !profile.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(profile.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formEmployerProfile" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty || logoQueue.length > 0} submitting={isSubmitting}>
        <FormSection id="sectionEmployerDetails" title="Employer Details">
          <FormGrid cols={2}>
            <Fact id="txtEmployerUnitName" label="Employer" value={profile.data.unitName} />
            <FormTextField control={control} id="txtEmployerWebsite" name="website" label="Website" type="url" autoFocus placeholder="Enter website (https://...)" maxLength={EMPLOYER_FIELD_LIMITS.website} />
            <FormSpan>
              <FormRichTextEditor control={control} id="txtaEmployerAbout" name="about" label="About" placeholder="Enter about" minHeight={240} />
            </FormSpan>
          </FormGrid>
        </FormSection>
        <FormSection id="sectionEmployerLogo" title="Logo" description={EMPLOYER_LOGO_HINT}>
          <EmployerLogoCard hasLogo={profile.data.hasLogo} unitName={profile.data.unitName} pageTitle={PAGE_TITLE} queued={logoQueue} onQueue={setLogoQueue} busy={isSubmitting} />
        </FormSection>
        <FormActions>
          <Button startIcon={<Icon as={Save} />} id="btnSaveEmployerProfile" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelEmployerProfile" variant="outline" onClick={() => { void navigate('/') }} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
