import { useEffect, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { Building2, Lock, MapPin, Pencil, Phone, Save, X } from '@app/components/icons/fontAwesome'
import logoIcon from '@assets/brand/logo-icon.png'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckboxGroup, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon, ImagePreview, PageSpinner } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveSeminaryProfile, useSeminaryProfile } from '../hooks/useSeminaryProfile'
import type { SeminaryProfileValues } from '../types/SeminaryProfile.types'
import { SEMINARY_TYPE_OPTIONS, STAGE_OPTIONS, toSeminaryProfileInput, toSeminaryProfileValues } from '../utils/seminaryProfileUtils'
import { SEMINARY_PROFILE_FIELD_LIMITS, seminaryProfileSchema } from '../validators/SeminaryProfile.validator'

const PAGE_TITLE = 'Seminary Profile'

/** The tip of every field the owner sets. */
const OWNER_HINT = 'Set by the owner; only Acutis can change it.'

/**
 * The seminary's own details, read first and changed with Edit (Administration group). The owner, the province, the diocese it is located in and the
 * status are set by the owner and stay locked here. A Minor Seminary offers the Minor Seminary pathway instead of the four stages.
 */
export default function SeminaryProfilePage() {
  //#region Hooks
  const { data, isLoading, error } = useSeminaryProfile()
  const save = useSaveSeminaryProfile()
  //#endregion

  //#region States
  const [editing, setEditing] = useState(false)
  const [saveError, setSaveError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isDirty } } = useForm<SeminaryProfileValues>({ resolver: zodResolver(seminaryProfileSchema), mode: 'onBlur', defaultValues: toSeminaryProfileValues(undefined) })
  const type = useWatch({ control, name: 'type' })
  const ownerType = useWatch({ control, name: 'ownerType' })
  const minor = type === 'Minor Seminary'
  //#endregion

  //#region Effects
  useEffect(() => { reset(toSeminaryProfileValues(data)) }, [data, reset])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    setSaveError(undefined)
    save.mutate(toSeminaryProfileInput(values), {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setEditing(false) },
      onError: (e) => { setSaveError(errorMessage(e)) },
    })
  }, (errors) => { notify.error(PAGE_TITLE, collectFieldErrorMessages(errors)) })

  const handleCancel = () => {
    reset(toSeminaryProfileValues(data))
    setSaveError(undefined)
    setEditing(false)
  }
  //#endregion

  //#region Render
  if (isLoading) return <PageSpinner />
  return (
    <Stack gap={5}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        breadcrumbs={[{ label: 'Administration' }, { label: PAGE_TITLE }]}
        actions={editing ? undefined : <Button id="btnEditProfile" startIcon={<Icon as={Pencil} />} onClick={() => { setEditing(true) }}>Edit</Button>}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={editing}>
        <FormRequiredNote id="txtRequiredNote" />
      </Show>
      <Form id="formSeminaryProfile" onSubmit={(e) => { void submit(e) }} error={saveError} errorTitle={PAGE_TITLE} dirty={editing && isDirty} submitting={save.isPending} readOnly={!editing}>
        <FormSection id="sectionOwner" title="Owner" description={OWNER_HINT} icon={<Icon as={Lock} />}>
          <FormGrid cols={3}>
            <FormTextField control={control} id="txtOwnerType" name="ownerType" label="Owner Type" hint={OWNER_HINT} startIcon={<Icon as={Lock} />} disabled />
            <FormTextField control={control} id="txtOwner" name="owner" label="Owner" hint={OWNER_HINT} startIcon={<Icon as={Lock} />} disabled />
            <Show when={ownerType === 'Congregation'}>
              <FormTextField control={control} id="txtProvince" name="province" label="Province" hint={OWNER_HINT} startIcon={<Icon as={Lock} />} disabled />
            </Show>
            <FormTextField control={control} id="txtLocatedIn" name="locatedIn" label="Located In Diocese" hint={OWNER_HINT} startIcon={<Icon as={Lock} />} disabled />
            <FormTextField control={control} id="txtStatus" name="status" label="Status" hint={OWNER_HINT} startIcon={<Icon as={Lock} />} disabled />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionSeminary" title="Seminary" icon={<Icon as={Building2} />}>
          <FormGrid cols={3}>
            <FormTextField control={control} id="txtSeminaryName" name="name" label="Seminary Name" placeholder="Enter seminary name" maxLength={SEMINARY_PROFILE_FIELD_LIMITS.name} autoFocus={editing} required />
            <FormTextField control={control} id="txtAbbreviation" name="abbreviation" label="Abbreviation" placeholder="Enter abbreviation" maxLength={SEMINARY_PROFILE_FIELD_LIMITS.abbreviation} required />
            <FormSelect control={control} id="ddlSeminaryType" name="type" label="Seminary Type" placeholder="Select seminary type" options={SEMINARY_TYPE_OPTIONS} searchable={false} clearable={false} required />
            <FormTextField control={control} id="txtAcademicYear" name="academicYear" label="Current Academic Year" placeholder="Enter current academic year" maxLength={SEMINARY_PROFILE_FIELD_LIMITS.academicYear} hint="August to May, written as 2026-2027." required />
            <FormSpan>
              <Show when={!minor} fallback={<Badge tone="info">Minor Seminary Pathway (A Minor Seminary Offers No PPF Stage)</Badge>}>
                <FormCheckboxGroup control={control} id="chkStagesOffered" name="stagesOffered" legend="Formation Stages Offered" options={STAGE_OPTIONS} inline required />
              </Show>
            </FormSpan>
          </FormGrid>
        </FormSection>
        <FormSection id="sectionAddress" title="Address" icon={<Icon as={MapPin} />}>
          <FormGrid cols={3}>
            <FormTextField control={control} id="txtAddress" name="address" label="Address" placeholder="Enter address" maxLength={SEMINARY_PROFILE_FIELD_LIMITS.address} required />
            <FormTextField control={control} id="txtCity" name="city" label="City" placeholder="Enter city" maxLength={SEMINARY_PROFILE_FIELD_LIMITS.city} required />
            <FormTextField control={control} id="txtState" name="state" label="State" placeholder="Enter state" maxLength={SEMINARY_PROFILE_FIELD_LIMITS.state} required />
            <FormTextField control={control} id="txtCountry" name="country" label="Country" placeholder="Enter country" maxLength={SEMINARY_PROFILE_FIELD_LIMITS.country} required />
          </FormGrid>
        </FormSection>
        <FormSection id="sectionContact" title="Contact And Logo" icon={<Icon as={Phone} />}>
          <FormGrid cols={3}>
            <FormTextField control={control} id="txtPhone" name="phone" label="Phone" type="tel" inputFormat="phone" placeholder="Enter phone" />
            <FormTextField control={control} id="txtEmail" name="email" label="Email" type="email" placeholder="Enter email" maxLength={SEMINARY_PROFILE_FIELD_LIMITS.email} required />
            <FormTextField control={control} id="txtWebsite" name="website" label="Website" type="url" placeholder="Enter website" maxLength={SEMINARY_PROFILE_FIELD_LIMITS.website} />
            <ImagePreview id="imgSeminaryLogo" src={logoIcon} alt="Seminary Logo" caption="Logo" aspect="thumb" fit="contain" />
          </FormGrid>
        </FormSection>
        <Show when={editing}>
          <FormActions>
            <Button id="btnSaveProfile" type="submit" startIcon={<Icon as={Save} />} loading={save.isPending}>Save</Button>
            <Button id="btnCancelProfile" variant="outline" startIcon={<Icon as={X} />} onClick={handleCancel}>Cancel</Button>
          </FormActions>
        </Show>
      </Form>
    </Stack>
  )
  //#endregion
}
