import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateDailyReading, useDailyReading, useUpdateDailyReading } from '../hooks/useDailyReadings'
import type { DailyReadingFormValues } from '../types/DailyReading.types'
import { dailyReadingIdFromState, emptyDailyReading, toDailyReadingFormValues, toDailyReadingInput, toDailyReadingUpdateInput } from '../utils/dailyReadingUtils'
import { DAILY_READING_FIELD_LIMITS, dailyReadingSchema } from '../validators/DailyReading.validator'

const PAGE_TITLE = 'Daily Reading Details'

/**
 * Add (`/add-daily-reading`) and edit (`/edit-daily-reading`, the id in `location.state`) a reading of the parish (legacy "Basic Information"): the title,
 * the date of reading, the book name, the Bible verse, the reference and the content (a plain text; the legacy rich text editor is not reproduced). Cancel and
 * a saved form return to the list.
 */
export default function DailyReadingFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const access = useFeatureAccess('/daily-readings')
  const isEdit = location.pathname === '/edit-daily-reading'
  const id = isEdit ? dailyReadingIdFromState(location.state) : undefined
  const existing = useDailyReading(id)
  const create = useCreateDailyReading()
  const update = useUpdateDailyReading()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const values = useMemo(() => (existing.data ? toDailyReadingFormValues(existing.data) : undefined), [existing.data])
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<DailyReadingFormValues>({
    resolver: zodResolver(dailyReadingSchema),
    defaultValues: emptyDailyReading(),
    values,
  })
  //#endregion

  //#region Functions
  const goToList = () => { void navigate('/daily-readings') }
  //#endregion

  //#region Handlers
  const handleValid = async (v: DailyReadingFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, id === undefined ? await create.mutateAsync(toDailyReadingInput(v)) : await update.mutateAsync(toDailyReadingUpdateInput(id, v)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<DailyReadingFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to="/daily-readings" replace />
  if (isEdit && existing.isLoading) return <PageSpinner />
  if (isEdit && (existing.error || !existing.data)) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formDailyReading" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionBasicInformation" title="Basic Information">
          <FormGrid>
            <FormTextField control={control} id="txtReadingTitle" name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={DAILY_READING_FIELD_LIMITS.title} />
            <FormTextField control={control} id="dtpReadingDate" name="readingDate" label="Date Of Reading" type="date" required placeholder="Select date of reading" />
            <FormTextField control={control} id="txtBookName" name="bookName" label="Book Name" required placeholder="Enter book name" maxLength={DAILY_READING_FIELD_LIMITS.bookName} />
            <FormTextField control={control} id="txtBibleVerse" name="bibleVerse" label="Bible Verse" required placeholder="Enter bible verse" maxLength={DAILY_READING_FIELD_LIMITS.bibleVerse} />
            <FormTextField control={control} id="txtReference" name="reference" label="Reference" placeholder="Enter reference" maxLength={DAILY_READING_FIELD_LIMITS.reference} />
            <FormSpan>
              <FormTextarea control={control} id="txtaContent" name="content" label="Content" required placeholder="Enter content" rows={8} maxLength={DAILY_READING_FIELD_LIMITS.content} />
            </FormSpan>
          </FormGrid>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveDailyReading" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelDailyReading" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
