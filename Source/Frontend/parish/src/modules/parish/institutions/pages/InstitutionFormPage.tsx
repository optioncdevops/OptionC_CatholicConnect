import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Eye, Save, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormTextField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, PageSpinner } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { joinFilled } from '@app/utilities/valueConvert'
import { useInstitution, useInstitutionOptions, useSaveInstitution, useSimilarInstitutions } from '../hooks/useInstitutions'
import type { InstitutionDetail, InstitutionFormValues, InstitutionOptions } from '../types/Institution.types'
import { INSTITUTION_PATHS, emptyInstitution, institutionIdFromState, institutionListStateFrom, parishOwners, toInstitutionFormValues, toInstitutionInput, toLookupOptions, toParishOptions } from '../utils/institutionUtils'
import { INSTITUTION_FIELD_LIMITS, INSTITUTION_SIMILAR_MIN_LENGTH, institutionSchema } from '../validators/Institution.validator'

/**
 * Add Institution and Edit Institution (phase IN1): the owner fields (Owned By: the parish itself, preset on add, always of kind Parish; the mission parishes of decision IN24
 * are not offered in the Parish app, an edit keeps a stored mission owner; name, code, type, the parish it lies in, without mission parishes; the established date) and,
 * on add, the first administrator (decision IN8: recorded as the Admin's staff row; the account and the invitation come with phase IN2).
 * While the name is typed, the institutions of the diocese with the same or a similar name are listed (IN26); an exact same name is refused by the server. The address, contact and
 * the rest are kept by the institution itself (IN22). Save and Cancel return to where the page was opened from.
 */
function InstitutionForm({ existing, options }: { existing?: InstitutionDetail; options: InstitutionOptions }) {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const access = useFeatureAccess(INSTITUTION_PATHS.list)
  const save = useSaveInstitution(existing?.id)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const isNew = existing === undefined
  const owners = parishOwners(options, existing?.sponsorParishId)
  const ownerOptions = toLookupOptions(owners)
  const { control, handleSubmit, formState: { isDirty, isSubmitting } } = useForm<InstitutionFormValues>({ resolver: zodResolver(institutionSchema(isNew, ownerOptions.map((owner) => owner.value))), defaultValues: existing ? toInstitutionFormValues(existing) : emptyInstitution(owners) })
  const name = useWatch({ control, name: 'name' })
  const debouncedName = useDebounce(name.trim(), appConfig.searchDebounceMs)
  const similar = useSimilarInstitutions(debouncedName, existing?.id, INSTITUTION_SIMILAR_MIN_LENGTH)
  //#endregion

  //#region Functions
  const pageTitle = isNew ? 'Add Institution' : 'Edit Institution'
  const canWrite = access.canWrite && (existing?.canEdit ?? true)
  const today = todayIsoDate()
  const matches = debouncedName.length >= INSTITUTION_SIMILAR_MIN_LENGTH ? similar.data ?? [] : []
  const list = institutionListStateFrom(location.state)
  const goBack = () => {
    if (existing) void navigate(INSTITUTION_PATHS.detail, { state: { id: existing.id, list } })
    else void navigate(INSTITUTION_PATHS.list, { state: { list } })
  }
  //#endregion

  //#region Handlers
  const handleValid = async (values: InstitutionFormValues) => {
    setFormError(undefined)
    try {
      const result = await save.mutateAsync(toInstitutionInput(values))
      notify.result(pageTitle, result)
      if (isNew && typeof result.data === 'number') void navigate(INSTITUTION_PATHS.detail, { state: { id: result.data, list } })
      else goBack()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<InstitutionFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Form note={existing && !existing.canEdit ? <Alert tone="info" title={pageTitle}>This institution belongs to another owner; the parish reads it here.</Alert> : undefined} id="formInstitution" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting} readOnly={!canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionInstitution" title="Institution">
          <FormGrid cols={4} compact>
            <FormTextField id="txtInstitutionName" control={control} name="name" label="Institution Name" required autoFocus placeholder="Enter institution name" maxLength={INSTITUTION_FIELD_LIMITS.name} />
            <FormSelect id="ddlInstitutionOwnedBy" control={control} name="sponsorParishId" label="Owned By" required placeholder="Select owned by" options={ownerOptions} />
            <FormTextField id="txtInstitutionCode" control={control} name="code" label="Code" placeholder="Enter code" maxLength={INSTITUTION_FIELD_LIMITS.code} />
            <FormSelect id="ddlInstitutionType" control={control} name="institutionTypeId" label="Type" required placeholder="Select type" options={toLookupOptions(options.types)} />
            <FormSelect id="ddlInstitutionParish" control={control} name="locatedInParishId" label="Parish It Lies In" placeholder="Select parish it lies in" clearable options={toParishOptions(options.parishes, existing?.locatedInParishId)} />
            <FormTextField id="dtpInstitutionEstablishedOn" control={control} name="establishedOn" label="Established On" type="date" placeholder="Select established on" max={today} />
          </FormGrid>
        </FormSection>

        <Show when={matches.length > 0}>
          <FormSection key="similarInstitutions" id="sectionSimilarInstitutions" title="Similar Names In This Diocese" description="You may still save; an exact same name is refused.">
            <Stack gap={3}>
              {matches.map((match) => (
                <Row key={match.id} justify="between" gap={3}>
                  <Stack gap={0}>
                    <Text weight="semibold">{match.name}</Text>
                    <Text size="xs" tone="muted">{joinFilled([match.institutionTypeName, match.ownerName], ' · ')}</Text>
                  </Stack>
                  <Row gap={2}>
                    <Show when={match.isExact}>
                      <Badge tone="danger">Same Name</Badge>
                    </Show>
                    <Button id={`btnViewSimilarInstitution${String(match.id)}`} size="sm" variant="outline" startIcon={<Icon as={Eye} />} onClick={() => { void navigate(INSTITUTION_PATHS.detail, { state: { id: match.id, list } }) }}>View</Button>
                  </Row>
                </Row>
              ))}
            </Stack>
          </FormSection>
        </Show>

        <Show when={isNew}>
          <FormSection key="institutionAdmin" id="sectionInstitutionAdmin" title="First Administrator" description="The person who will look after the institution's records. The sign-in account and the invitation come with the institution portal.">
            <FormGrid cols={4} compact>
              <FormTextField id="txtInstitutionAdminFirstName" control={control} name="adminFirstName" label="Admin First Name" placeholder="Enter admin first name" maxLength={INSTITUTION_FIELD_LIMITS.personName} />
              <FormTextField id="txtInstitutionAdminLastName" control={control} name="adminLastName" label="Admin Last Name" placeholder="Enter admin last name" maxLength={INSTITUTION_FIELD_LIMITS.personName} />
              <FormTextField id="txtInstitutionAdminEmail" control={control} name="adminEmail" label="Admin Email" type="email" placeholder="Enter admin email" maxLength={INSTITUTION_FIELD_LIMITS.email} />
            </FormGrid>
          </FormSection>
        </Show>

        <FormActions>
          <Show when={canWrite}>
            <Button id="btnSaveInstitution" type="submit" variant="primary" startIcon={<Icon as={Save} />} loading={isSubmitting}>Save</Button>
          </Show>
          <Button id="btnCancelInstitution" variant="outline" startIcon={<Icon as={X} />} onClick={goBack}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

/** Reads the lists of the form (the owners preset the add form) before the add form is shown. */
function InstitutionAddLoader() {
  const options = useInstitutionOptions()
  if (options.isLoading) return <PageSpinner />
  if (options.error || !options.data) return <Alert tone="danger" title="Add Institution">{errorMessage(options.error)}</Alert>
  return <InstitutionForm options={options.data} />
}

/** Reads the edited institution and the lists of the form before the form is shown. */
function InstitutionFormLoader({ id }: { id: number }) {
  const existing = useInstitution(id)
  const options = useInstitutionOptions()
  if (existing.isLoading || options.isLoading) return <PageSpinner />
  if (existing.error || !existing.data) return <Alert tone="danger" title="Edit Institution">{errorMessage(existing.error)}</Alert>
  if (options.error || !options.data) return <Alert tone="danger" title="Edit Institution">{errorMessage(options.error)}</Alert>
  return <InstitutionForm existing={existing.data} options={options.data} />
}

/** The page of `/add-institution` and `/edit-institution` (the institution id in `location.state`). */
export default function InstitutionFormPage() {
  const location = useLocation()
  const access = useFeatureAccess(INSTITUTION_PATHS.list)
  const isEdit = location.pathname === INSTITUTION_PATHS.edit
  const id = institutionIdFromState(location.state)
  if (isEdit && id === undefined) return <Navigate to={INSTITUTION_PATHS.list} replace />
  if (!isEdit && !access.canWrite) return <Navigate to={INSTITUTION_PATHS.list} replace />
  return isEdit && id !== undefined ? <InstitutionFormLoader key={String(id)} id={id} /> : <InstitutionAddLoader />
}
