import { useMemo, useState } from 'react'
import { Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useFieldArray, useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { FormGrid, FormSection, FormSelect, FormTextField, type FieldOption } from '@app/components/formControls'
import { Row, Show, Text } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveEducation } from '../../hooks/useProfile'
import type { ProfileEducationFormValues, ProfileOption } from '../../types/Profile.types'
import { arrayErrorMessage, educationViews, educationYearOptions, emptyEducation, lookupOptions, toEducationFormValues, toEducationInput } from '../../utils/profileUtils'
import { PROFILE_FIELD_LIMITS, PROFILE_HINTS, profileEducationSchema } from '../../validators/Profile.validator'
import { ProfileItemList } from './ProfileItemList'
import { ProfileSectionCard } from './ProfileSectionCard'
import { ProfileSectionForm } from './ProfileSectionForm'
import type { ProfileSectionProps } from './ProfileSummarySection'

const TITLE = 'Education'

export interface ProfileEducationSectionProps extends ProfileSectionProps {
  /** The education levels (`GetProfileOptions`). */
  levels: readonly ProfileOption[]
}

/** The Education form: the whole list, rows added and removed, saved at once. */
function EducationForm({ profile, pageTitle, onClose, levelOptions }: Pick<ProfileSectionProps, 'profile' | 'pageTitle' | 'onClose'> & { levelOptions: readonly FieldOption[] }) {
  //#region Hooks
  const save = useSaveEducation()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const years = useMemo(() => educationYearOptions(), [])
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty, errors } } = useForm<ProfileEducationFormValues>({ resolver: zodResolver(profileEducationSchema), defaultValues: toEducationFormValues(profile.education) })
  const { fields, append, remove } = useFieldArray({ control, name: 'items' })
  //#endregion

  //#region Handlers
  const onValid = async (v: ProfileEducationFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toEducationInput(v)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (e: FieldErrors<ProfileEducationFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(e)) }
  //#endregion

  //#region Render
  const listError = arrayErrorMessage(errors.items)
  return (
    <ProfileSectionForm name="Education" title={TITLE} description={PROFILE_HINTS.education} pageTitle={pageTitle} onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError}
      dirty={isDirty} submitting={isSubmitting} onClose={onClose}>
      <Show when={fields.length === 0}>
        <Text id="txtNoEducationRows" tone="muted">No education yet. Add your first school.</Text>
      </Show>
      {fields.map((field, i) => {
        const stem = `Education${String(i + 1)}`
        return (
          <FormSection key={field.id} id={`section${stem}`} title={`Education ${String(i + 1)}`} level="secondary"
            actions={<Button id={`btnRemove${stem}`} variant="outline" size="sm" startIcon={<Icon as={Trash2} />} disabled={isSubmitting} onClick={() => { remove(i) }}>Remove</Button>}>
            <FormGrid cols={3}>
              <FormTextField control={control} id={`txt${stem}School`} name={`items.${i}.school`} label="School" required autoFocus={i === 0} placeholder="Enter school" maxLength={PROFILE_FIELD_LIMITS.school} />
              <FormTextField control={control} id={`txt${stem}Qualification`} name={`items.${i}.qualification`} label="Qualification" placeholder="Enter qualification" maxLength={PROFILE_FIELD_LIMITS.qualification} />
              <FormTextField control={control} id={`txt${stem}Field`} name={`items.${i}.field`} label="Field Of Study" placeholder="Enter field of study" maxLength={PROFILE_FIELD_LIMITS.field} />
              <FormSelect control={control} id={`ddl${stem}Level`} name={`items.${i}.educationLevelId`} label="Education Level" placeholder="Select education level" options={levelOptions} searchable={false} />
              <FormSelect control={control} id={`ddl${stem}StartYear`} name={`items.${i}.startYear`} label="Start Year" placeholder="Select start year" options={years} />
              <FormSelect control={control} id={`ddl${stem}EndYear`} name={`items.${i}.endYear`} label="End Year" placeholder="Select end year" options={years} />
            </FormGrid>
          </FormSection>
        )
      })}
      <Show when={listError}>
        <Text id="txtEducationListError" tone="danger">{listError}</Text>
      </Show>
      <Row gap={2}>
        <Button id="btnAddEducation" variant="outline" startIcon={<Icon as={Plus} />} disabled={isSubmitting || fields.length >= PROFILE_FIELD_LIMITS.educationMax} onClick={() => { append(emptyEducation()) }}>Add Education</Button>
      </Row>
    </ProfileSectionForm>
  )
  //#endregion
}

/** My Profile > Education: the schools, read only until Edit. */
export function ProfileEducationSection({ profile, pageTitle, editing, locked, onEdit, onClose, levels }: ProfileEducationSectionProps) {
  //#region Functions
  const views = useMemo(() => educationViews(profile.education, levels), [profile.education, levels])
  const levelOptions = useMemo(() => lookupOptions(levels), [levels])
  //#endregion

  //#region Render
  if (editing) return <EducationForm profile={profile} pageTitle={pageTitle} onClose={onClose} levelOptions={levelOptions} />
  return (
    <ProfileSectionCard name="Education" title={TITLE} locked={locked} onEdit={onEdit}>
      <ProfileItemList name="Education" items={views} emptyText="No education added yet." />
    </ProfileSectionCard>
  )
  //#endregion
}
