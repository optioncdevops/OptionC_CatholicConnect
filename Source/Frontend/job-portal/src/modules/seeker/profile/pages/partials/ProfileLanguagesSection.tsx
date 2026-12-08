import { useMemo, useState } from 'react'
import { Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useFieldArray, useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { FormGrid, FormSection, FormSelect, FormTextField } from '@app/components/formControls'
import { Row, Show, Text } from '@app/components/layout'
import { Badge, Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveLanguages } from '../../hooks/useProfile'
import type { ProfileLanguagesFormValues, ProfileOption } from '../../types/Profile.types'
import { arrayErrorMessage, emptyLanguage, languageLabel, lookupOptions, toLanguagesFormValues, toLanguagesInput } from '../../utils/profileUtils'
import { PROFILE_FIELD_LIMITS, PROFILE_HINTS, profileLanguagesSchema } from '../../validators/Profile.validator'
import { ProfileSectionCard } from './ProfileSectionCard'
import { ProfileSectionForm } from './ProfileSectionForm'
import type { ProfileSectionProps } from './ProfileSummarySection'

const TITLE = 'Languages'

export interface ProfileLanguagesSectionProps extends ProfileSectionProps {
  /** The language levels (`GetProfileOptions`: Basic, Conversational, Fluent, Native). */
  levels: readonly ProfileOption[]
}

/** The Languages form: the whole list, rows added and removed, saved at once. */
function LanguagesForm({ profile, pageTitle, onClose, levels }: Pick<ProfileLanguagesSectionProps, 'profile' | 'pageTitle' | 'onClose' | 'levels'>) {
  //#region Hooks
  const save = useSaveLanguages()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const levelOptions = useMemo(() => lookupOptions(levels), [levels])
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty, errors } } = useForm<ProfileLanguagesFormValues>({ resolver: zodResolver(profileLanguagesSchema), defaultValues: toLanguagesFormValues(profile.languages) })
  const { fields, append, remove } = useFieldArray({ control, name: 'items' })
  //#endregion

  //#region Handlers
  const onValid = async (v: ProfileLanguagesFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toLanguagesInput(v)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (e: FieldErrors<ProfileLanguagesFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(e)) }
  //#endregion

  //#region Render
  const listError = arrayErrorMessage(errors.items)
  return (
    <ProfileSectionForm name="Languages" title={TITLE} description={PROFILE_HINTS.languages} pageTitle={pageTitle} onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError}
      dirty={isDirty} submitting={isSubmitting} onClose={onClose}>
      <Show when={fields.length === 0}>
        <Text id="txtNoLanguageRows" tone="muted">No languages yet. Add the languages you speak.</Text>
      </Show>
      {fields.map((field, i) => {
        const stem = `Language${String(i + 1)}`
        return (
          <FormSection key={field.id} id={`section${stem}`} title={`Language ${String(i + 1)}`} level="secondary"
            actions={<Button id={`btnRemove${stem}`} variant="outline" size="sm" startIcon={<Icon as={Trash2} />} disabled={isSubmitting} onClick={() => { remove(i) }}>Remove</Button>}>
            <FormGrid cols={2}>
              <FormTextField control={control} id={`txt${stem}Name`} name={`items.${i}.name`} label="Language" required autoFocus={i === 0} placeholder="Enter language" maxLength={PROFILE_FIELD_LIMITS.languageName} />
              <FormSelect control={control} id={`ddl${stem}Level`} name={`items.${i}.levelId`} label="Level" required placeholder="Select level" options={levelOptions} searchable={false} />
            </FormGrid>
          </FormSection>
        )
      })}
      <Show when={listError}>
        <Text id="txtLanguageListError" tone="danger">{listError}</Text>
      </Show>
      <Row gap={2}>
        <Button id="btnAddLanguage" variant="outline" startIcon={<Icon as={Plus} />} disabled={isSubmitting || fields.length >= PROFILE_FIELD_LIMITS.languagesMax} onClick={() => { append(emptyLanguage()) }}>Add Language</Button>
      </Row>
    </ProfileSectionForm>
  )
  //#endregion
}

/** My Profile > Languages: each language with its level, read only until Edit. */
export function ProfileLanguagesSection({ profile, pageTitle, editing, locked, onEdit, onClose, levels }: ProfileLanguagesSectionProps) {
  //#region Render
  if (editing) return <LanguagesForm profile={profile} pageTitle={pageTitle} onClose={onClose} levels={levels} />
  return (
    <ProfileSectionCard name="Languages" title={TITLE} locked={locked} onEdit={onEdit}>
      {profile.languages.length === 0
        ? <Text id="txtNoLanguages" tone="muted">No languages added yet.</Text>
        : (
          <Row gap={2} wrap>
            {profile.languages.map((language) => <Badge key={language.name} tone="primary">{languageLabel(language, levels)}</Badge>)}
          </Row>
        )}
    </ProfileSectionCard>
  )
  //#endregion
}
