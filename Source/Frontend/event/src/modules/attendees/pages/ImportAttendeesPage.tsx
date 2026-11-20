import { useState } from 'react'
import { Navigate, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, PageSpinner, Stepper } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { AttendeeLockNotice } from '../components/AttendeeLockNotice'
import { useAttendeeDetail, useImportAttendees } from '../hooks/useAttendees'
import type { ImportOutcome } from '../types/Attendee.types'
import { ATTENDEE_IMPORT_STEPS, attendeeListPath, isImportRefusal, toAttendeeFormState, toFailureOutcome, toSuccessOutcome } from '../utils/attendeeUtils'
import { ImportResultStep } from './partials/ImportResultStep'
import { ImportTemplateStep } from './partials/ImportTemplateStep'
import { ImportUploadStep } from './partials/ImportUploadStep'
import { EventBand, useRouteIdentity } from '@modules/event-context'

const PAGE_TITLE = 'Import Attendees'

const STEP_TEMPLATE = 0
const STEP_UPLOAD = 1
const STEP_RESULT = 2

/**
 * Import Attendees (`/import-attendees`) in three steps: download the template, upload the `.xlsx`, see the result. The event travels in the
 * router state (rule F-22). The API validates every row and imports all rows or none; a 422 shows its message and the list of row errors.
 */
export default function ImportAttendeesPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/attendees')
  const formState = toAttendeeFormState(useRouteIdentity())
  const eventId = formState?.eventId ?? 0
  const header = useAttendeeDetail(eventId, formState ? 0 : undefined)
  const importer = useImportAttendees()
  //#endregion

  //#region States
  const [step, setStep] = useState(STEP_TEMPLATE)
  const [file, setFile] = useState<File>()
  const [outcome, setOutcome] = useState<ImportOutcome>({ rowErrors: [] })
  //#endregion

  //#region Handlers
  const goToList = () => { void navigate(attendeeListPath(eventId)) }

  const importFile = () => {
    if (!file) return
    importer.mutate({ eventId, file }, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setOutcome(toSuccessOutcome(result.data))
        setStep(STEP_RESULT)
      },
      onError: (e) => {
        notify.failure(PAGE_TITLE, e)
        if (isImportRefusal(e)) {
          setOutcome(toFailureOutcome(e))
          setStep(STEP_RESULT)
        }
      },
    })
  }

  const tryAgain = () => {
    setFile(undefined)
    setStep(STEP_UPLOAD)
  }
  //#endregion

  //#region Render
  if (!formState) return <Navigate to="/attendees" replace />
  if (header.isLoading) return <PageSpinner />
  if (header.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(header.error)}</Alert>
  if (!header.data) return <PageSpinner />

  const canChange = access.canWrite && !header.data.isCompleted
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <EventBand id="txtAttendeeEventName" eventId={eventId} name={header.data.eventName} />
      <AttendeeLockNotice pageTitle={PAGE_TITLE} isCompleted={header.data.isCompleted} isReadOnly={!access.canWrite} />
      <Stepper steps={ATTENDEE_IMPORT_STEPS} current={step} />
      <Show when={step === STEP_TEMPLATE}>
        <ImportTemplateStep eventId={eventId} pageTitle={PAGE_TITLE} onNext={() => { setStep(STEP_UPLOAD) }} onCancel={goToList} />
      </Show>
      <Show when={step === STEP_UPLOAD}>
        <ImportUploadStep pageTitle={PAGE_TITLE} file={file} onFileChange={setFile} canChange={canChange} importing={importer.isPending} onBack={() => { setStep(STEP_TEMPLATE) }} onImport={importFile} />
      </Show>
      <Show when={step === STEP_RESULT}>
        <ImportResultStep pageTitle={PAGE_TITLE} outcome={outcome} onTryAgain={tryAgain} onDone={goToList} />
      </Show>
    </Stack>
  )
  //#endregion
}
