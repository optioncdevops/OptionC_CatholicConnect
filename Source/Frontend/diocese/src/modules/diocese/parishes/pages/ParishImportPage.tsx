import { useState } from 'react'
import { ArrowLeft, ArrowRight, Download, Save, X } from '@app/components/icons/fontAwesome'
import { Navigate, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Fact, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, PrimaryCard, Icon, Skeleton, Stepper } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { downloadBlob } from '@app/utilities/downloadFile'
import { useCommitParishImport, useDownloadParishTemplate, useValidateParishImport } from '../hooks/useParishes'
import type { ParishImportResult } from '../types/Parish.types'
import { PARISH_IMPORT_STEPS, PARISH_IMPORT_TEMPLATE_FILE_NAME, PARISH_PATHS, parishImportResultFromError } from '../utils/parishUtils'
import { PARISH_IMPORT_LIMITS, validateParishImportFile } from '../validators/Parish.validator'
import { ParishImportResultView } from './partials/ParishImportResultView'

const PAGE_TITLE = 'Import Parish'
const STEP_DOWNLOAD = 0
const STEP_UPLOAD = 1
const STEP_VALIDATE = 2
const STEP_SAVE = 3

/**
 * Import parishes from Excel (legacy `/import-parish`) in the four steps of the legacy page: download the template, choose the filled file, check it on
 * the server (nothing is saved) and save it. The save repeats the check on the server and stores every row or none. Read/Write only.
 */
export default function ParishImportPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(PARISH_PATHS.list)
  const download = useDownloadParishTemplate()
  const validate = useValidateParishImport()
  const commit = useCommitParishImport()
  //#endregion

  //#region States
  const [step, setStep] = useState(STEP_DOWNLOAD)
  const [files, setFiles] = useState<File[]>([])
  const [fileError, setFileError] = useState<string>()
  const [result, setResult] = useState<ParishImportResult>()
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
      onSuccess: (file) => { downloadBlob(file, PARISH_IMPORT_TEMPLATE_FILE_NAME) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }

  const handleFilesChange = (next: File[]) => {
    setFiles(next)
    setFileError(next.length > 0 ? validateParishImportFile(next[0]) : undefined)
  }

  /** Moves to the check step and asks the server to read the file; nothing is saved here. */
  const handleValidate = () => {
    const file = files[0]
    const refused = validateParishImportFile(file)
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

  /** Saves the file; a refused save keeps the page on its step, and a file with errors (422) shows those errors again on the check step. */
  const handleSave = () => {
    const file = files[0]
    if (!file) return
    setProblem(undefined)
    commit.mutate(file, {
      onSuccess: (answer) => { notify.result(PAGE_TITLE, answer); void navigate(PARISH_PATHS.list) },
      onError: (e) => {
        notify.failure(PAGE_TITLE, e)
        setProblem(errorMessage(e))
        const refused = parishImportResultFromError(e)
        if (refused) {
          setResult(refused)
          setStep(STEP_VALIDATE)
        }
      },
    })
  }
  //#endregion

  //#region Render
  if (!access.canWrite) return <Navigate to={PARISH_PATHS.list} replace />

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Stepper steps={[...PARISH_IMPORT_STEPS]} current={step} />
      <PrimaryCard>
        <Stack gap={4}>
          <Show when={step === STEP_DOWNLOAD}>
            <Text id="txtImportDownloadHint" tone="muted">Download the template, fill one parish per row with the login of its parish administrator, and keep the columns marked with * filled. The list worksheets show the vicariates, pastors, countries and states you can choose from.</Text>
            <Row>
              <Button id="btnDownloadTemplate" startIcon={<Icon as={Download} />} loading={download.isPending} onClick={handleDownload}>Download Template</Button>
            </Row>
          </Show>
          <Show when={step === STEP_UPLOAD}>
            <Alert tone="warning" title="Administrator Passwords">The file holds the passwords of the parish administrators. It is read on the server and never stored; delete your copy as soon as the import is done.</Alert>
            <FileDropzone
              id="fileParishImport"
              label="Upload Parish Excel File"
              required
              value={files}
              onChange={handleFilesChange}
              extensions={PARISH_IMPORT_LIMITS.extensions}
              maxSizeMb={PARISH_IMPORT_LIMITS.maxSizeMb}
              hint={`XLSX up to ${String(PARISH_IMPORT_LIMITS.maxSizeMb)} MB and ${String(PARISH_IMPORT_LIMITS.maxRows)} rows`}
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
            {result ? <ParishImportResultView result={result} /> : null}
          </Show>
          <Show when={step === STEP_SAVE}>
            <Fact id="txtImportRowsToSave" label="Rows To Save" value={result?.validRows} />
            <Text id="txtImportSaveHint" tone="muted">Every row is saved together, or none if any row fails.</Text>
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
            <Button id="btnSaveImport" variant="primary" startIcon={<Icon as={Save} />} loading={commit.isPending} onClick={handleSave}>Save</Button>
          </Show>
        </Row>
        <Button id="btnCancelImport" variant="outline" startIcon={<Icon as={X} />} onClick={() => { void navigate(PARISH_PATHS.list) }}>Cancel</Button>
      </Row>
    </Stack>
  )
  //#endregion
}
