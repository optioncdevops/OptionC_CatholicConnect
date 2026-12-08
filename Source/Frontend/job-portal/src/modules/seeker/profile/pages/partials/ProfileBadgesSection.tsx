import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useFieldArray, useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { FormGrid, FormSwitch } from '@app/components/formControls'
import { Row, Stack, Text } from '@app/components/layout'
import { Badge } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveBadges } from '../../hooks/useProfile'
import type { ProfileBadgesFormValues } from '../../types/Profile.types'
import { badgeKey, toBadgesFormValues, toBadgesInput } from '../../utils/profileUtils'
import { PROFILE_HINTS, profileBadgesSchema } from '../../validators/Profile.validator'
import { ProfileSectionCard } from './ProfileSectionCard'
import { ProfileSectionForm } from './ProfileSectionForm'
import type { ProfileSectionProps } from './ProfileSummarySection'

const TITLE = 'Verified Badges'

/** The Verified Badges form: a Show switch per badge the API answered. */
function BadgesForm({ profile, pageTitle, onClose }: Pick<ProfileSectionProps, 'profile' | 'pageTitle' | 'onClose'>) {
  //#region Hooks
  const save = useSaveBadges()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<ProfileBadgesFormValues>({ resolver: zodResolver(profileBadgesSchema), defaultValues: toBadgesFormValues(profile.badges) })
  const { fields } = useFieldArray({ control, name: 'items' })
  //#endregion

  //#region Handlers
  const onValid = async (v: ProfileBadgesFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toBadgesInput(v)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (e: FieldErrors<ProfileBadgesFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(e)) }
  //#endregion

  //#region Render
  return (
    <ProfileSectionForm name="Badges" title={TITLE} description={PROFILE_HINTS.badges} pageTitle={pageTitle} onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError}
      dirty={isDirty} submitting={isSubmitting} onClose={onClose}>
      <FormGrid cols={2}>
        {fields.map((field, i) => (
          <FormSwitch key={field.id} control={control} id={`chkShow${badgeKey(field)}`} name={`items.${i}.isShown`} label={field.label} description="Show this badge to employers." />
        ))}
      </FormGrid>
    </ProfileSectionForm>
  )
  //#endregion
}

/** My Profile > Verified Badges: the badges our records give the account, each Shown or Hidden by the seeker; Edit is offered only when there are badges. */
export function ProfileBadgesSection({ profile, pageTitle, editing, locked, onEdit, onClose }: ProfileSectionProps) {
  //#region Render
  if (editing) return <BadgesForm profile={profile} pageTitle={pageTitle} onClose={onClose} />
  return (
    <ProfileSectionCard name="Badges" title={TITLE} description={PROFILE_HINTS.badges} locked={locked || profile.badges.length === 0} onEdit={onEdit}>
      {profile.badges.length === 0
        ? <Text id="txtNoBadges" tone="muted">Our records give your account no badges yet.</Text>
        : (
          <Stack gap={2}>
            {profile.badges.map((badge) => (
              <Row key={badgeKey(badge)} gap={2} wrap>
                <Text id={`txt${badgeKey(badge)}`} weight="medium">{badge.label}</Text>
                <Badge tone={badge.isShown ? 'success' : 'neutral'} dot>{badge.isShown ? 'Shown' : 'Hidden'}</Badge>
              </Row>
            ))}
          </Stack>
        )}
    </ProfileSectionCard>
  )
  //#endregion
}
