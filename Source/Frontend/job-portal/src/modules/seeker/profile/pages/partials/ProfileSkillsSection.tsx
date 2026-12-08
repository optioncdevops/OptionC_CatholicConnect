import { useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { FormGrid, FormMultiSelect } from '@app/components/formControls'
import { Row, Text } from '@app/components/layout'
import { Badge } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveSkills } from '../../hooks/useProfile'
import type { ProfileOption, ProfileSkillsFormValues } from '../../types/Profile.types'
import { skillLabel, skillOptions, toSkillsFormValues, toSkillsInput } from '../../utils/profileUtils'
import { PROFILE_HINTS, profileSkillsSchema } from '../../validators/Profile.validator'
import { ProfileSectionCard } from './ProfileSectionCard'
import { ProfileSectionForm } from './ProfileSectionForm'
import type { ProfileSectionProps } from './ProfileSummarySection'

const TITLE = 'Skills'

export interface ProfileSkillsSectionProps extends ProfileSectionProps {
  /** The active skills of the fixed list (`GetProfileOptions`). */
  listed: readonly ProfileOption[]
}

/** The Skills form: the multi-select of the fixed list; a skill no longer listed stays chosen, marked, and can be removed. */
function SkillsForm({ profile, pageTitle, onClose, listed }: Pick<ProfileSkillsSectionProps, 'profile' | 'pageTitle' | 'onClose' | 'listed'>) {
  //#region Hooks
  const save = useSaveSkills()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const options = useMemo(() => skillOptions(listed, profile.skills), [listed, profile.skills])
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<ProfileSkillsFormValues>({ resolver: zodResolver(profileSkillsSchema), defaultValues: toSkillsFormValues(profile.skills) })
  //#endregion

  //#region Handlers
  const onValid = async (v: ProfileSkillsFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toSkillsInput(v)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (e: FieldErrors<ProfileSkillsFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(e)) }
  //#endregion

  //#region Render
  return (
    <ProfileSectionForm name="Skills" title={TITLE} pageTitle={pageTitle} onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} dirty={isDirty} submitting={isSubmitting} onClose={onClose}>
      <FormGrid cols={1}>
        <FormMultiSelect control={control} id="ddlProfileSkills" name="skillIds" label="Skills" hint={PROFILE_HINTS.skills} placeholder="Select skills" options={options} scrollable />
      </FormGrid>
    </ProfileSectionForm>
  )
  //#endregion
}

/** My Profile > Skills: the chosen skills as chips (a skill no longer listed is marked), read only until Edit. */
export function ProfileSkillsSection({ profile, pageTitle, editing, locked, onEdit, onClose, listed }: ProfileSkillsSectionProps) {
  //#region Render
  if (editing) return <SkillsForm profile={profile} pageTitle={pageTitle} onClose={onClose} listed={listed} />
  return (
    <ProfileSectionCard name="Skills" title={TITLE} locked={locked} onEdit={onEdit}>
      {profile.skills.length === 0
        ? <Text id="txtNoSkills" tone="muted">No skills added yet.</Text>
        : (
          <Row gap={2} wrap>
            {profile.skills.map((skill) => <Badge key={skill.id} tone={skill.isActive ? 'primary' : 'neutral'}>{skillLabel(skill)}</Badge>)}
          </Row>
        )}
    </ProfileSectionCard>
  )
  //#endregion
}
