import { useEffect, useMemo, useState } from 'react'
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
import { joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import { useInstitution, useInstitutionOptions, useSaveInstitution, useSimilarInstitutions } from '../hooks/useInstitutions'
import type { InstitutionDetail, InstitutionFormValues, InstitutionOptions } from '../types/Institution.types'
import { INSTITUTION_PATHS, dioceseOfPresence, emptyInstitution, institutionIdFromState, toInstitutionFormValues, toInstitutionInput, toLookupOptions, toParishOptions } from '../utils/institutionUtils'
import { INSTITUTION_FIELD_LIMITS, INSTITUTION_SIMILAR_MIN_LENGTH, institutionSchema } from '../validators/Institution.validator'

/**
 * Add Institution and Edit Institution of the Congregation portal (Institutions phase IN1, decision IN23): the Diocese (the owners list: the congregation's active presences; the
 * institution is owned by that presence, kind 3, and belongs to its diocese), the owner fields (name, code, type, the parish it lies in, filtered to the parishes of the chosen
 * diocese, the established date) and, on add, the first administrator. While the name is typed, the institutions of the chosen diocese with the same or a similar name are listed
 * (IN26). A presence that is not active any more is refused by the server ("Add The Congregation To This Diocese First."). Save and Cancel return to where the page was opened from.
 */
function InstitutionForm({ options, existing }: { options: InstitutionOptions; existing?: InstitutionDetail }) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(INSTITUTION_PATHS.list)
  const save = useSaveInstitution(existing?.id)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const isNew = existing === undefined
  const { control, handleSubmit, setValue, getValues, formState: { isDirty, isSubmitting } } = useForm<InstitutionFormValues>({ resolver: zodResolver(institutionSchema(isNew)), defaultValues: existing ? toInstitutionFormValues(existing) : emptyInstitution(options.owners) })
  const presenceId = toPositiveInt(useWatch({ control, name: 'sponsorPresenceId' }))
  const name = useWatch({ control, name: 'name' })
  const debouncedName = useDebounce(name.trim(), appConfig.searchDebounceMs)
  const similar = useSimilarInstitutions(debouncedName, existing?.id, presenceId, INSTITUTION_SIMILAR_MIN_LENGTH)
  //#endregion

  //#region Functions
  const pageTitle = isNew ? 'Add Institution' : 'Edit Institution'
  const canWrite = access.canWrite && (existing?.canEdit ?? true)
  const today = todayIsoDate()
  const dioceseId = dioceseOfPresence(options.owners, presenceId)
  const parishOptions = useMemo(() => toParishOptions(options.parishes, dioceseId), [options.parishes, dioceseId])
  const matches = debouncedName.length >= INSTITUTION_SIMILAR_MIN_LENGTH && presenceId !== undefined ? similar.data ?? [] : []
  const goBack = () => {
    if (existing) void navigate(INSTITUTION_PATHS.detail, { state: { id: existing.id } })
    else void navigate(INSTITUTION_PATHS.list)
  }
  //#endregion

  //#region Effects
  useEffect(() => {
    const parish = getValues('locatedInParishId')
    if (parish !== '' && !parishOptions.some((option) => option.value === parish)) setValue('locatedInParishId', '', { shouldDirty: true })
  }, [getValues, parishOptions, setValue])
  //#endregion

  //#region Handlers
  const handleValid = async (values: InstitutionFormValues) => {
    setFormError(undefined)
    try {
      const result = await save.mutateAsync(toInstitutionInput(values))
      notify.result(pageTitle, result)
      if (isNew && typeof result.data === 'number') void navigate(INSTITUTION_PATHS.detail, { state: { id: result.data } })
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
      <Form id="formInstitution" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting} readOnly={!canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionInstitution" title="Institution">
          <FormGrid cols={3}>
            <FormSelect id="ddlInstitutionDiocese" control={control} name="sponsorPresenceId" label="Diocese" required placeholder="Select diocese" options={toLookupOptions(options.owners)} />
            <FormTextField id="txtInstitutionName" control={control} name="name" label="Institution Name" required autoFocus placeholder="Enter institution name" maxLength={INSTITUTION_FIELD_LIMITS.name} />
            <FormTextField id="txtInstitutionCode" control={control} name="code" label="Code" placeholder="Enter code" maxLength={INSTITUTION_FIELD_LIMITS.code} />
            <FormSelect id="ddlInstitutionType" control={control} name="institutionTypeId" label="Type" required placeholder="Select type" options={toLookupOptions(options.types)} />
            <FormSelect id="ddlInstitutionParish" control={control} name="locatedInParishId" label="Located In" placeholder="Select located in" clearable options={parishOptions} disabled={dioceseId === undefined} />
            <FormTextField id="dtpInstitutionEstablishedOn" control={control} name="establishedOn" label="Established On" type="date" placeholder="Select established on" max={today} />
          </FormGrid>
        </FormSection>

        <Show when={matches.length > 0}>
          <FormSection id="sectionSimilarInstitutions" title="Similar Names In This Diocese" description="You may still save; an exact same name is refused.">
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
                    <Button id={`btnViewSimilarInstitution${String(match.id)}`} size="sm" variant="outline" startIcon={<Icon as={Eye} />} onClick={() => { void navigate(INSTITUTION_PATHS.detail, { state: { id: match.id } }) }}>View</Button>
                  </Row>
                </Row>
              ))}
            </Stack>
          </FormSection>
        </Show>

        <Show when={isNew}>
          <FormSection id="sectionInstitutionAdmin" title="First Administrator" description="The person who will look after the institution's records. The sign-in account and the invitation come with the institution portal.">
            <FormGrid cols={3}>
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

/** Reads the lists of the form (and, for an edit, the institution) before the form is shown. */
function InstitutionFormLoader({ id }: { id: number | undefined }) {
  const options = useInstitutionOptions()
  const existing = useInstitution(id)
  const title = id === undefined ? 'Add Institution' : 'Edit Institution'
  if (options.isLoading || existing.isLoading) return <PageSpinner />
  if (options.error || !options.data) return <Alert tone="danger" title={title}>{errorMessage(options.error)}</Alert>
  if (id !== undefined && (existing.error || !existing.data)) return <Alert tone="danger" title={title}>{errorMessage(existing.error)}</Alert>
  return <InstitutionForm options={options.data} existing={existing.data} />
}

/** The page of `/add-institution` and `/edit-institution` (the institution id in `location.state`). */
export default function InstitutionFormPage() {
  const location = useLocation()
  const access = useFeatureAccess(INSTITUTION_PATHS.list)
  const isEdit = location.pathname === INSTITUTION_PATHS.edit
  const id = institutionIdFromState(location.state)
  if (isEdit && id === undefined) return <Navigate to={INSTITUTION_PATHS.list} replace />
  if (!isEdit && !access.canWrite) return <Navigate to={INSTITUTION_PATHS.list} replace />
  return <InstitutionFormLoader key={String(id ?? 0)} id={isEdit ? id : undefined} />
}
