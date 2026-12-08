import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { FormGrid, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { Fact, Grid } from '@app/components/layout'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveProfileSummary } from '../../hooks/useProfile'
import type { ProfileSummaryFormValues, SeekerProfile } from '../../types/Profile.types'
import { toSummaryFormValues, toSummaryInput } from '../../utils/profileUtils'
import { PROFILE_FIELD_LIMITS, PROFILE_HINTS, profileSummarySchema } from '../../validators/Profile.validator'
import { ProfileSectionCard } from './ProfileSectionCard'
import { ProfileSectionForm } from './ProfileSectionForm'

export interface ProfileSectionProps {
  profile: SeekerProfile
  pageTitle: string
  /** This section's form is open. */
  editing: boolean
  /** Another section's form is open. */
  locked: boolean
  onEdit: () => void
  onClose: () => void
}

const TITLE = 'Summary'

/** The Summary form: headline and about (plain text). */
function SummaryForm({ profile, pageTitle, onClose }: Pick<ProfileSectionProps, 'profile' | 'pageTitle' | 'onClose'>) {
  //#region Hooks
  const save = useSaveProfileSummary()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<ProfileSummaryFormValues>({ resolver: zodResolver(profileSummarySchema), defaultValues: toSummaryFormValues(profile) })
  //#endregion

  //#region Handlers
  const onValid = async (v: ProfileSummaryFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toSummaryInput(v)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<ProfileSummaryFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <ProfileSectionForm name="Summary" title={TITLE} description={PROFILE_HINTS.plainText} pageTitle={pageTitle} onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError}
      dirty={isDirty} submitting={isSubmitting} onClose={onClose}>
      <FormGrid cols={1}>
        <FormTextField control={control} id="txtProfileHeadline" name="headline" label="Headline" autoFocus placeholder="Enter headline" maxLength={PROFILE_FIELD_LIMITS.headline} />
        <FormSpan>
          <FormTextarea control={control} id="txtaProfileAbout" name="about" label="About" placeholder="Enter about" rows={8} maxLength={PROFILE_FIELD_LIMITS.about} showCount />
        </FormSpan>
      </FormGrid>
    </ProfileSectionForm>
  )
  //#endregion
}

/** My Profile > Summary: the headline and about, read only until Edit. */
export function ProfileSummarySection({ profile, pageTitle, editing, locked, onEdit, onClose }: ProfileSectionProps) {
  //#region Render
  if (editing) return <SummaryForm profile={profile} pageTitle={pageTitle} onClose={onClose} />
  return (
    <ProfileSectionCard name="Summary" title={TITLE} locked={locked} onEdit={onEdit}>
      <Grid cols={1} gap={4}>
        <Fact id="txtProfileHeadlineView" label="Headline" value={profile.headline} />
        <Fact id="txtProfileAboutView" label="About" value={profile.about} multiline />
      </Grid>
    </ProfileSectionCard>
  )
  //#endregion
}
