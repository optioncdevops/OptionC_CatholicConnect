import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { ArrowLeft, ArrowRight, Download, Save, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { FileDropzone, FormGrid, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Fact, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, PrimaryCard, Icon, Skeleton, Stepper } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { downloadBlob } from '@app/utilities/downloadFile'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCommitStaffImport, useDownloadStaffTemplate, useValidateStaffImport } from '../hooks/useStaff'
import type { StaffImportPasswordValues, StaffImportResult } from '../types/Staff.types'
import { STAFF_IMPORT_STEPS, STAFF_IMPORT_TEMPLATE_FILE_NAME, STAFF_PATHS, staffImportResultFromError } from '../utils/staffUtils'
import { STAFF_FIELD_LIMITS, STAFF_IMPORT_LIMITS, staffImportPasswordSchema, validateStaffImportFile } from '../validators/Staff.validator'
import { StaffImportResultView } from './partials/StaffImportResultView'

const PAGE_TITLE = 'Import Staff'
const STEP_DOWNLOAD = 0
const STEP_UPLOAD = 1
const STEP_VALIDATE = 2
const STEP_SAVE = 3

/**
 * Import staff from Excel (legacy `/import-user`) in the four steps of the legacy page: download the template, choose the filled file, check it on the server (nothing is saved) and save it.
 * The file has no password column (the legacy file held clear-text passwords): on the last step the administrator types one default password, typed twice, that every imported account gets. The
 * save repeats the check on the server and stores every row or none. Read/Write only.
 */
export default function StaffImportPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(STAFF_PATHS.list)
  const download = useDownloadStaffTemplate()
  const validate = useValidateStaffImport()
  const commit = useCommitStaffImport()
  const { control, handleSubmit } = useForm<StaffImportPasswordValues>({
    resolver: zodResolver(staffImportPasswordSchema),
    defaultValues: { defaultPassword: '', confirmPassword: '' },
  })
  //#endregion

  //#region States
  const [step, setStep] = useState(STEP_DOWNLOAD)
  const [files, setFiles] = useState<File[]>([])
  const [fileError, setFileError] = useState<string>()
  const [result, setResult] = useState<StaffImportResult>()
  const [problem, setProblem] = useState<string>()
  //#endregion

  //#region Functions
  const canGoNext = step === STEP_UPLOAD
    ? files.length > 0 && fileError === undefined && !validate.isPending
    : step === STEP_VALIDATE
      ? result !== undefined && result.errorRows === 0 && result.validRows > 0
      : true
  //#endregion

  //#region Handlers
  const handleDownload = () => {
    download.mutate(undefined, {
      onSuccess: (file) => { downloadBlob(file, STAFF_IMPORT_TEMPLATE_FILE_NAME) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }

  const handleFilesChange = (next: File[]) => {
    setFiles(next)
    setFileError(next.length > 0 ? validateStaffImportFile(next[0]) : undefined)
  }

  /** Moves to the check step and asks the server to read the file; nothing is saved here. */
  const handleValidate = () => {
    const file = files[0]
    const refused = validateStaffImportFile(file)
    if (!file || refused) {
      setFileError(refused)
      return
    }
    setResult(undefined)
    setProblem(undefined)
    setStep(STEP_VALIDATE)
    validate.mutate(file, {
      onSuccess: (answer) => { setResult(answer.data); notify.result(PAGE_TITLE, answer) },
      onError: (e) => { setProblem(errorMessage(e)); notify.failure(PAGE_TITLE, e) },
    })
  }

  const handleNext = () => {
    if (step === STEP_UPLOAD) handleValidate()
    else setStep(step + 1)
  }

  const handleBack = () => {
    if (step === STEP_VALIDATE) {
      setResult(undefined)
      setProblem(undefined)
    }
    setStep(step - 1)
  }

  /** Saves the file with the default password; a refused save keeps the page on its step, and a file with errors (422) shows those errors again on the check step. */
  const handleValid = (password: StaffImportPasswordValues) => {
    const file = files[0]
    if (!file) return
    setProblem(undefined)
    commit.mutate({ file, password }, {
      onSuccess: (answer) => { notify.result(PAGE_TITLE, answer); void navigate(STAFF_PATHS.list) },
      onError: (e) => {
        notify.failure(PAGE_TITLE, e)
        setProblem(errorMessage(e))
        const refused = staffImportResultFromError(e)
        if (refused) {
          setResult(refused)
          setStep(STEP_VALIDATE)
        }
      },
    })
  }

  const handleInvalid = (errors: FieldErrors<StaffImportPasswordValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (!access.canWrite) return <Navigate to={STAFF_PATHS.list} replace />

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Stepper steps={[...STAFF_IMPORT_STEPS]} current={step} />
      <PrimaryCard>
        <Stack gap={4}>
          <Show when={step === STEP_DOWNLOAD}>
            <Text id="txtImportDownloadHint" tone="muted">Download the template, fill one staff member per row and keep the columns marked with * filled. The list worksheets show the roles, blood groups, parishes, countries and states you can choose from. The file has no password column.</Text>
            <Row>
              <Button id="btnDownloadTemplate" startIcon={<Icon as={Download} />} loading={download.isPending} onClick={handleDownload}>Download Template</Button>
            </Row>
          </Show>
          <Show when={step === STEP_UPLOAD}>
            <FileDropzone
              id="fileStaffImport"
              label="Upload Staff Excel File"
              required
              value={files}
              onChange={handleFilesChange}
              extensions={STAFF_IMPORT_LIMITS.extensions}
              maxSizeMb={STAFF_IMPORT_LIMITS.maxSizeMb}
              hint={`XLSX up to ${String(STAFF_IMPORT_LIMITS.maxSizeMb)} MB and ${String(STAFF_IMPORT_LIMITS.maxRows)} rows`}
              error={fileError}
            />
          </Show>
          <Show when={step === STEP_VALIDATE}>
            <Show when={validate.isPending}>
              <Stack gap={3}>
                <Skeleton height="md" />
                <Skeleton height="lg" />
                <Skeleton height="lg" />
              </Stack>
            </Show>
            <Show when={problem}>
              <Alert tone="danger" title={PAGE_TITLE}>{problem}</Alert>
            </Show>
            {result ? <StaffImportResultView result={result} /> : null}
          </Show>
          <Show when={step === STEP_SAVE}>
            <Fact id="txtImportRowsToSave" label="Rows To Save" value={result?.validRows} />
            <Text id="txtImportSaveHint" tone="muted">Every row is saved together, or none if any row fails.</Text>
            <Alert tone="warning" title="Default Password">Every imported person signs in with this one password. Share it only with them and ask them to change it after they first sign in. It is never stored in the file or shown again.</Alert>
            <FormGrid>
              <FormTextField id="txtDefaultPassword" control={control} name="defaultPassword" label="Default Password" type="password" required autoFocus placeholder="Enter default password" maxLength={STAFF_FIELD_LIMITS.passwordMax} autoComplete="new-password" />
              <FormTextField id="txtConfirmDefaultPassword" control={control} name="confirmPassword" label="Confirm Password" type="password" required placeholder="Re-enter default password" maxLength={STAFF_FIELD_LIMITS.passwordMax} autoComplete="new-password" />
            </FormGrid>
            <FormRequiredNote />
            <Show when={problem}>
              <Alert tone="danger" title={PAGE_TITLE}>{problem}</Alert>
            </Show>
          </Show>
        </Stack>
      </PrimaryCard>
      <Row justify="center" wrap>
        <Row>
          <Show when={step > STEP_DOWNLOAD}>
            <Button id="btnBackImport" variant="outline" startIcon={<Icon as={ArrowLeft} />} disabled={commit.isPending} onClick={handleBack}>Back</Button>
          </Show>
          <Show when={step < STEP_SAVE}>
            <Button id="btnNextImport" variant="primary" endIcon={<Icon as={ArrowRight} />} disabled={!canGoNext} loading={validate.isPending} onClick={handleNext}>Next</Button>
          </Show>
          <Show when={step === STEP_SAVE}>
            <Button id="btnSaveImport" variant="primary" startIcon={<Icon as={Save} />} loading={commit.isPending} onClick={() => { void submit() }}>Save</Button>
          </Show>
        </Row>
        <Button id="btnCancelImport" variant="outline" startIcon={<Icon as={X} />} onClick={() => { void navigate(STAFF_PATHS.list) }}>Cancel</Button>
      </Row>
    </Stack>
  )
  //#endregion
}