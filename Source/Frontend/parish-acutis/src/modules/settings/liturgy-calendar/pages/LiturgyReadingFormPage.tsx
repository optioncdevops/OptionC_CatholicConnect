import { useEffect, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormTextField, FormTextarea } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateLiturgyReading, useLiturgyReading, useUpdateLiturgyReading } from '../hooks/useLiturgyReadings'
import type { LiturgyReadingFormValues } from '../types/LiturgyReading.types'
import { LITURGY_PATHS, emptyReading, liturgyDateFromState, liturgyIdFromState, toFormValues, toInput } from '../utils/liturgyReadingUtils'
import { LITURGY_DATE_LIMITS, LITURGY_FIELD_LIMITS, liturgyReadingSchema } from '../validators/LiturgyReading.validator'

const ADD_TITLE = 'Add Reading Details'
const EDIT_TITLE = 'Edit Reading Details'
const TEXT_ROWS = 6

/**
 * Add (`/add-liturgy-calendar`, an optional date in `location.state` from a free day of the calendar) and edit (`/edit-liturgy-calendar`,
 * the id in `location.state`) a reading (legacy `/add-liturgy-calendar/:liturgyId`). Any date from 1900 to 2100 is allowed, a future date
 * included; the texts keep their line breaks; the API refuses a date that already has a reading (409).
 */
export default function LiturgyReadingFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const isEdit = location.pathname === LITURGY_PATHS.edit
  const id = isEdit ? liturgyIdFromState(location.state) : undefined
  const access = useFeatureAccess(LITURGY_PATHS.list)
  const existing = useLiturgyReading(id)
  const create = useCreateLiturgyReading()
  const update = useUpdateLiturgyReading(id)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<LiturgyReadingFormValues>({
    resolver: zodResolver(liturgyReadingSchema),
    defaultValues: emptyReading(liturgyDateFromState(location.state) || todayIsoDate()),
    values: existing.data ? toFormValues(existing.data) : undefined,
  })
  //#endregion

  //#region Functions
  const pageTitle = isEdit ? EDIT_TITLE : ADD_TITLE
  //#endregion

  //#region Effects
  // A reading that was deleted by someone else (a 404) or cannot be loaded: show the API's text and go back to the calendar.
  useEffect(() => {
    if (!existing.error) return
    notify.failure(EDIT_TITLE, existing.error)
    void navigate(LITURGY_PATHS.list, { replace: true })
  }, [existing.error, navigate])
  //#endregion

  //#region Handlers
  const handleValid = async (values: LiturgyReadingFormValues) => {
    setFormError(undefined)
    const input = toInput(values)
    try {
      notify.result(pageTitle, isEdit ? await update.mutateAsync(input) : await create.mutateAsync(input))
      void navigate(LITURGY_PATHS.list)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<LiturgyReadingFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={LITURGY_PATHS.list} replace />
  if (!isEdit && !access.canWrite) return <Navigate to={LITURGY_PATHS.list} replace />
  if (isEdit && existing.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Form id="formLiturgyReading" readOnly={!access.canWrite} onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={pageTitle}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionReadingDetails" title="Reading Details">
          <FormGrid>
            <FormTextField id="dtpLiturgyDate" control={control} name="liturgyDate" label="Date" type="date" required autoFocus placeholder="Select date" min={LITURGY_DATE_LIMITS.min} max={LITURGY_DATE_LIMITS.max} />
            <FormTextField id="txtLiturgyTitle" control={control} name="liturgyTitle" label="Title" required placeholder="Enter title" maxLength={LITURGY_FIELD_LIMITS.title} />
          </FormGrid>
          <FormTextarea id="txtaFirstReading" control={control} name="firstReading" label="First Reading" required rows={TEXT_ROWS} placeholder="Enter first reading" maxLength={LITURGY_FIELD_LIMITS.text} showCount />
          <FormTextarea id="txtaPsalms" control={control} name="psalms" label="Psalms" rows={TEXT_ROWS} placeholder="Enter psalms" maxLength={LITURGY_FIELD_LIMITS.text} showCount />
          <FormTextarea id="txtaSecondReading" control={control} name="secondReading" label="Second Reading" rows={TEXT_ROWS} placeholder="Enter second reading" maxLength={LITURGY_FIELD_LIMITS.text} showCount />
          <FormTextarea id="txtaAlleluia" control={control} name="alleluia" label="Alleluia" required rows={TEXT_ROWS} placeholder="Enter alleluia" maxLength={LITURGY_FIELD_LIMITS.text} showCount />
          <FormTextarea id="txtaGospel" control={control} name="gospel" label="Gospel" required rows={TEXT_ROWS} placeholder="Enter gospel" maxLength={LITURGY_FIELD_LIMITS.text} showCount />
          <FormTextarea id="txtaDayOfSpecial" control={control} name="dayOfSpecial" label="Day Of Special" rows={TEXT_ROWS} placeholder="Enter day of special" maxLength={LITURGY_FIELD_LIMITS.text} showCount />
          <FormTextarea id="txtaNotes" control={control} name="notes" label="Notes" rows={TEXT_ROWS} placeholder="Enter notes" maxLength={LITURGY_FIELD_LIMITS.text} showCount />
        </FormSection>
        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveReading" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelReading" variant="outline" onClick={() => { void navigate(LITURGY_PATHS.list) }}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
