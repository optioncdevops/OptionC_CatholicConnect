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
import { useSaveCertifications } from '../../hooks/useProfile'
import type { ProfileCertificationsFormValues } from '../../types/Profile.types'
import { arrayErrorMessage, certificationViews, emptyCertification, toCertificationsFormValues, toCertificationsInput } from '../../utils/profileUtils'
import { PROFILE_FIELD_LIMITS, PROFILE_HINTS, profileCertificationsSchema } from '../../validators/Profile.validator'
import { ProfileItemList } from './ProfileItemList'
import { ProfileSectionCard } from './ProfileSectionCard'
import { ProfileSectionForm } from './ProfileSectionForm'
import type { ProfileSectionProps } from './ProfileSummarySection'

const TITLE = 'Certifications'

/** The Certifications form: the whole list, rows added and removed, saved at once. */
function CertificationForm({ profile, pageTitle, onClose }: Pick<ProfileSectionProps, 'profile' | 'pageTitle' | 'onClose'>) {
  //#region Hooks
  const save = useSaveCertifications()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting, isDirty, errors } } = useForm<ProfileCertificationsFormValues>({ resolver: zodResolver(profileCertificationsSchema), defaultValues: toCertificationsFormValues(profile.certifications) })
  const { fields, append, remove } = useFieldArray({ control, name: 'items' })
  //#endregion

  //#region Handlers
  const onValid = async (v: ProfileCertificationsFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync(toCertificationsInput(v)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (e: FieldErrors<ProfileCertificationsFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(e)) }
  //#endregion

  //#region Render
  const listError = arrayErrorMessage(errors.items)
  return (
    <ProfileSectionForm name="Certifications" title={TITLE} description={PROFILE_HINTS.certifications} pageTitle={pageTitle} onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }}
      error={formError} dirty={isDirty} submitting={isSubmitting} onClose={onClose}>
      <Show when={fields.length === 0}>
        <Text id="txtNoCertificationRows" tone="muted">No certifications yet. Add your first one.</Text>
      </Show>
      {fields.map((field, i) => {
        const stem = `Certification${String(i + 1)}`
        return (
          <FormSection key={field.id} id={`section${stem}`} title={`Certification ${String(i + 1)}`} level="secondary"
            actions={<Button id={`btnRemove${stem}`} variant="outline" size="sm" startIcon={<Icon as={Trash2} />} disabled={isSubmitting} onClick={() => { remove(i) }}>Remove</Button>}>
            <FormGrid cols={3}>
              <FormTextField control={control} id={`txt${stem}Name`} name={`items.${i}.name`} label="Certification Name" required autoFocus={i === 0} placeholder="Enter certification name" maxLength={PROFILE_FIELD_LIMITS.certificationName} />
              <FormTextField control={control} id={`txt${stem}Issuer`} name={`items.${i}.issuer`} label="Issuer" placeholder="Enter issuer" maxLength={PROFILE_FIELD_LIMITS.certificationIssuer} />
              <FormTextField control={control} id={`txt${stem}Link`} name={`items.${i}.link`} type="url" label="Link" placeholder="Enter link (https://...)" maxLength={PROFILE_FIELD_LIMITS.certificationLink} />
              <FormTextField control={control} id={`dtp${stem}IssuedMonth`} name={`items.${i}.issuedMonth`} type="date" label="Issued Month" placeholder="Select issued month" />
              <FormTextField control={control} id={`dtp${stem}ExpiresMonth`} name={`items.${i}.expiresMonth`} type="date" label="Expiry Month" placeholder="Select expiry month" />
              <FormSpan>
                <FormTextarea control={control} id={`txta${stem}Description`} name={`items.${i}.description`} label="Description" placeholder="Enter description" rows={3} maxLength={PROFILE_FIELD_LIMITS.description} showCount />
              </FormSpan>
            </FormGrid>
          </FormSection>
        )
      })}
      <Show when={listError}>
        <Text id="txtCertificationListError" tone="danger">{listError}</Text>
      </Show>
      <Row gap={2}>
        <Button id="btnAddCertification" variant="outline" startIcon={<Icon as={Plus} />} disabled={isSubmitting || fields.length >= PROFILE_FIELD_LIMITS.certificationsMax} onClick={() => { append(emptyCertification()) }}>Add Certification</Button>
      </Row>
    </ProfileSectionForm>
  )
  //#endregion
}

/** My Profile > Certifications: read only until Edit. */
export function ProfileCertificationSection({ profile, pageTitle, editing, locked, onEdit, onClose }: ProfileSectionProps) {
  //#region Functions
  const views = useMemo(() => certificationViews(profile.certifications), [profile.certifications])
  //#endregion

  //#region Render
  if (editing) return <CertificationForm profile={profile} pageTitle={pageTitle} onClose={onClose} />
  return (
    <ProfileSectionCard name="Certifications" title={TITLE} locked={locked} onEdit={onEdit}>
      <ProfileItemList name="Certification" items={views} emptyText="No certifications added yet." />
    </ProfileSectionCard>
  )
  //#endregion
}
