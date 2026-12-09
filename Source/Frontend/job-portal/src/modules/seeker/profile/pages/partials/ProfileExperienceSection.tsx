import { useMemo, useState } from 'react'
import { Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useFieldArray, useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { FormGrid, FormSection, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { Row, Show, Text } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveExperiences } from '../../hooks/useProfile'
import type { ProfileExperiencesFormValues } from '../../types/Profile.types'
import { arrayErrorMessage, emptyExperience, experienceViews, toExperiencesFormValues, toExperiencesInput } from '../../utils/profileUtils'
import { PROFILE_FIELD_LIMITS, PROFILE_HINTS, profileExperiencesSchema } from '../../validators/Profile.validator'
import { ProfileItemList } from './ProfileItemList'
import { ProfileSectionCard } from './ProfileSectionCard'
import { ProfileSectionForm } from './ProfileSectionForm'
import type { ProfileSectionProps } from './ProfileSummarySection'

const TITLE = 'Experience'

/** The Experience form: the whole list, rows added and removed, saved at once. */
function ExperienceForm({ profile, pageTitle, onClose }: Pick<ProfileSectionProps, 'profile' | 'pageTitle' | 'onClose'>) {
  //#region Hooks
  const save = useSaveExperiences()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty, errors } } = useForm<ProfileExperiencesFormValues>({ resolver: zodResolver(profileExperiencesSchema), defaultValues: toExperiencesFormValues(profile.experiences) })
  const { fields, append, remove } = useFieldArray({ control, name: 'items' })
  //#endregion

  //#region Handlers
  const onValid = async (v: ProfileExperiencesFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toExperiencesInput(v)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (e: FieldErrors<ProfileExperiencesFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(e)) }
  //#endregion

  //#region Render
  const listError = arrayErrorMessage(errors.items)
  return (
    <ProfileSectionForm name="Experience" title={TITLE} description={PROFILE_HINTS.experiences} pageTitle={pageTitle} onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError}
      dirty={isDirty} submitting={isSubmitting} onClose={onClose}>
      <Show when={fields.length === 0}>
        <Text id="txtNoExperienceRows" tone="muted">No experience yet. Add your first role.</Text>
      </Show>
      {fields.map((field, i) => {
        const stem = `Experience${String(i + 1)}`
        return (
          <FormSection key={field.id} id={`section${stem}`} title={`Experience ${String(i + 1)}`} level="secondary"
            actions={<Button id={`btnRemove${stem}`} variant="outline" size="sm" startIcon={<Icon as={Trash2} />} disabled={isSubmitting} onClick={() => { remove(i) }}>Remove</Button>}>
            <FormGrid cols={3}>
              <FormTextField control={control} id={`txt${stem}Title`} name={`items.${i}.title`} label="Job Title" required autoFocus={i === 0} placeholder="Enter job title" maxLength={PROFILE_FIELD_LIMITS.experienceTitle} />
              <FormTextField control={control} id={`txt${stem}Organization`} name={`items.${i}.organization`} label="Organization" required placeholder="Enter organization" maxLength={PROFILE_FIELD_LIMITS.experienceOrganization} />
              <FormTextField control={control} id={`txt${stem}Location`} name={`items.${i}.location`} label="Location" placeholder="Enter location" maxLength={PROFILE_FIELD_LIMITS.experienceLocation} />
              <FormTextField control={control} id={`dtp${stem}StartMonth`} name={`items.${i}.startMonth`} type="date" label="Start Month" required placeholder="Select start month" />
              <FormTextField control={control} id={`dtp${stem}EndMonth`} name={`items.${i}.endMonth`} type="date" label="End Month" hint="Leave empty for your current role." placeholder="Select end month" />
              <FormSpan>
                <FormTextarea control={control} id={`txta${stem}Description`} name={`items.${i}.description`} label="Description" placeholder="Enter description" rows={4} maxLength={PROFILE_FIELD_LIMITS.description} showCount />
              </FormSpan>
            </FormGrid>
          </FormSection>
        )
      })}
      <Show when={listError}>
        <Text id="txtExperienceListError" tone="danger">{listError}</Text>
      </Show>
      <Row gap={2}>
        <Button id="btnAddExperience" variant="outline" startIcon={<Icon as={Plus} />} disabled={isSubmitting || fields.length >= PROFILE_FIELD_LIMITS.experiencesMax} onClick={() => { append(emptyExperience()) }}>Add Experience</Button>
      </Row>
    </ProfileSectionForm>
  )
  //#endregion
}

/** My Profile > Experience: the roles, read only until Edit. */
export function ProfileExperienceSection({ profile, pageTitle, editing, locked, onEdit, onClose }: ProfileSectionProps) {
  //#region Functions
  const views = useMemo(() => experienceViews(profile.experiences), [profile.experiences])
  //#endregion

  //#region Render
  if (editing) return <ExperienceForm profile={profile} pageTitle={pageTitle} onClose={onClose} />
  return (
    <ProfileSectionCard name="Experience" title={TITLE} locked={locked} onEdit={onEdit}>
      <ProfileItemList name="Experience" items={views} emptyText="No experience added yet." />
    </ProfileSectionCard>
  )
  //#endregion
}
