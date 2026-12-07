import { useState } from 'react'
import { ArrowLeft, ArrowRight, Check, Download, X } from '@app/components/icons/fontAwesome'
import { Navigate, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { Fact, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, PrimaryCard, Skeleton, Stepper } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { downloadBlob } from '@app/utilities/downloadFile'
import { useCommitStaffImport, useDownloadStaffTemplate, useValidateStaffImport } from '../hooks/useStaff'
import type { StaffImportResult } from '../types/Staff.types'
import { STAFF_IMPORT_STEPS, STAFF_IMPORT_TEMPLATE_FILE_NAME, STAFF_PATHS, importResultFromError } from '../utils/staffUtils'
import { STAFF_IMPORT_LIMITS, validateStaffImportFile } from '../validators/Staff.validator'
import { StaffImportResultView } from './partials/StaffImportResultView'

const PAGE_TITLE = 'Import Staff'
const STEP_DOWNLOAD = 0
const STEP_UPLOAD = 1
const STEP_CHECK = 2
const STEP_CONFIRM = 3

/**
 * Import Staff (IN28, the button on the Staff list): download the template (with the institution's active job roles), upload the filled workbook, check the rows on the
 * server (nothing is saved; each failed rule on its row), then Confirm, which checks the file again and saves every row without an error in one transaction and invites the
 * rows with Can Sign In, or Cancel, which discards the upload (nothing was stored). Manage access only; Can Sign In rows need the Institution Admin.
 */
export default function StaffImportPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(PORTAL_PATHS.staff)
  const download = useDownloadStaffTemplate()
  const validate = useValidateStaffImport()
  const commit = useCommitStaffImport()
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
    : step === STEP_CHECK
      ? result !== undefined && result.validRows > 0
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
  const handleCheck = () => {
    const file = files[0]
    const refused = validateStaffImportFile(file)
    if (!file || refused) {
      setFileError(refused)
      return
    }
    setResult(undefined)
    setProblem(undefined)
    setStep(STEP_CHECK)
    validate.mutate(file, {
      onSuccess: (answer) => { setResult(answer.data); notify.result(PAGE_TITLE, answer) },
      onError: (e) => { setProblem(errorMessage(e)); notify.failure(PAGE_TITLE, e) },
    })
  }

  const handleNext = () => {
    if (step === STEP_UPLOAD) handleCheck()
    else setStep(step + 1)
  }

  const handleBack = () => {
    if (step === STEP_CHECK) {
      setResult(undefined)
      setProblem(undefined)
    }
    setStep(step - 1)
  }

  /** Saves the valid rows; a refusal with a check (422) shows it again on the check step. */
  const handleConfirm = () => {
    const file = files[0]
    if (!file) return
    setProblem(undefined)
    commit.mutate(file, {
      onSuccess: (answer) => { notify.result(PAGE_TITLE, answer); void navigate(STAFF_PATHS.list) },
      onError: (e) => {
        notify.failure(PAGE_TITLE, e)
        setProblem(errorMessage(e))
        const refused = importResultFromError(e)
        if (refused) {
          setResult(refused)
          setStep(STEP_CHECK)
        }
      },
    })
  }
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
            <Text id="txtImportDownloadHint" tone="muted">Download the template and fill one staff person per row; keep the columns marked with * filled. The Job Role List worksheet shows the roles you can use. Can Sign In is Yes or No and needs an e-mail.</Text>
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
          <Show when={step === STEP_CHECK}>
            <Show when={validate.isPending}>
              <Stack gap={3}>
                <Skeleton height="md" />
                <Skeleton height="lg" />
              </Stack>
            </Show>
            <Show when={problem}>
              <Alert tone="danger" title={PAGE_TITLE}>{problem}</Alert>
            </Show>
            {result ? <StaffImportResultView result={result} /> : null}
          </Show>
          <Show when={step === STEP_CONFIRM}>
            <Fact id="txtImportRowsToSave" label="Rows To Import" value={result?.validRows} />
            <Text id="txtImportConfirmHint" tone="muted">Rows with an error are skipped. Each row with Can Sign In gets an invitation e-mail after the import.</Text>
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
          <Show when={step < STEP_CONFIRM}>
            <Button id="btnNextImport" variant="primary" endIcon={<Icon as={ArrowRight} />} disabled={!canGoNext} loading={validate.isPending} onClick={handleNext}>Next</Button>
          </Show>
          <Show when={step === STEP_CONFIRM}>
            <Button id="btnConfirmImport" variant="primary" startIcon={<Icon as={Check} />} loading={commit.isPending} onClick={handleConfirm}>Confirm</Button>
          </Show>
        </Row>
        <Button id="btnCancelImport" variant="outline" startIcon={<Icon as={X} />} onClick={() => { void navigate(STAFF_PATHS.list) }}>Cancel</Button>
      </Row>
    </Stack>
  )
  //#endregion
}
