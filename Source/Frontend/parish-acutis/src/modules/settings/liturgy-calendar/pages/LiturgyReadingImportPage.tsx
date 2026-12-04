import { useState } from 'react'
import { ArrowLeft, ArrowRight, Download, Save, X } from '@app/components/icons/fontAwesome'
import { Navigate, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { FileDropzone, FormActions } from '@app/components/formControls'
import { Fact, PageHeader, PagePanel, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, Skeleton, Stepper } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { downloadBlob } from '@app/utilities/downloadFile'
import { useCommitLiturgyImport, useDownloadLiturgyTemplate, useValidateLiturgyImport } from '../hooks/useLiturgyReadings'
import type { LiturgyImportResult } from '../types/LiturgyReading.types'
import { LITURGY_IMPORT_STEPS, LITURGY_IMPORT_TEMPLATE_FILE_NAME, LITURGY_PATHS, importResultFromError } from '../utils/liturgyReadingUtils'
import { LITURGY_IMPORT_LIMITS, validateReadingImportFile } from '../validators/LiturgyReading.validator'
import { LiturgyImportResultView } from './partials/LiturgyImportResultView'

const PAGE_TITLE = 'Import Readings'
const STEP_DOWNLOAD = 0
const STEP_UPLOAD = 1
const STEP_VALIDATE = 2
const STEP_SAVE = 3

/**
 * Import readings from Excel (legacy `/import-reading`) in the four steps of the legacy page: download the template, choose the filled file,
 * check it on the server (nothing is saved) and save it. The save repeats the check on the server and stores every row or none. Read/Write only.
 */
export default function LiturgyReadingImportPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(LITURGY_PATHS.list)
  const download = useDownloadLiturgyTemplate()
  const validate = useValidateLiturgyImport()
  const commit = useCommitLiturgyImport()
  //#endregion

  //#region States
  const [step, setStep] = useState(STEP_DOWNLOAD)
  const [files, setFiles] = useState<File[]>([])
  const [fileError, setFileError] = useState<string>()
  const [result, setResult] = useState<LiturgyImportResult>()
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
      onSuccess: (file) => { downloadBlob(file, LITURGY_IMPORT_TEMPLATE_FILE_NAME) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }

  const handleFilesChange = (next: File[]) => {
    setFiles(next)
    setFileError(next.length > 0 ? validateReadingImportFile(next[0]) : undefined)
  }

  /** Moves to the check step and asks the server to read the file; nothing is saved here. */
  const handleValidate = () => {
    const file = files[0]
    const refused = validateReadingImportFile(file)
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
      onSuccess: (answer) => { notify.result(PAGE_TITLE, answer); void navigate(LITURGY_PATHS.list) },
      onError: (e) => {
        notify.failure(PAGE_TITLE, e)
        setProblem(errorMessage(e))
        const refused = importResultFromError(e)
        if (refused) {
          setResult(refused)
          setStep(STEP_VALIDATE)
        }
      },
    })
  }
  //#endregion

  //#region Render
  if (!access.canWrite) return <Navigate to={LITURGY_PATHS.list} replace />

  // The step buttons are the footer bar of the page panel (as the other pages, 2026-12-04): Back, then Next or Save, then Cancel.
  const actionBar = (
    <FormActions variant="footer">
      <Show when={step > STEP_DOWNLOAD}>
        <Button id="btnBackImport" variant="outline" startIcon={<Icon as={ArrowLeft} />} disabled={commit.isPending} onClick={handleBack}>Back</Button>
      </Show>
      <Show when={step < STEP_SAVE}>
        <Button id="btnNextImport" variant="primary" endIcon={<Icon as={ArrowRight} />} disabled={!canGoNext} loading={validate.isPending} onClick={handleNext}>Next</Button>
      </Show>
      <Show when={step === STEP_SAVE}>
        <Button id="btnSaveImport" variant="primary" startIcon={<Icon as={Save} />} loading={commit.isPending} onClick={handleSave}>Save</Button>
      </Show>
      <Button id="btnCancelImport" variant="outline" startIcon={<Icon as={X} />} onClick={() => { void navigate(LITURGY_PATHS.list) }}>Cancel</Button>
    </FormActions>
  )

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel footer={actionBar}>
        <Stepper steps={[...LITURGY_IMPORT_STEPS]} current={step} />
        <Stack gap={4}>
          <Show when={step === STEP_DOWNLOAD}>
            <Text id="txtImportDownloadHint" tone="muted">Download the template, fill one reading per row and keep the columns marked with * filled.</Text>
            <Row>
              <Button id="btnDownloadTemplate" startIcon={<Icon as={Download} />} loading={download.isPending} onClick={handleDownload}>Download Template</Button>
            </Row>
          </Show>
          <Show when={step === STEP_UPLOAD}>
            <FileDropzone
              id="fileReadingImport"
              label="Upload Reading Excel File"
              required
              value={files}
              onChange={handleFilesChange}
              extensions={LITURGY_IMPORT_LIMITS.extensions}
              maxSizeMb={LITURGY_IMPORT_LIMITS.maxSizeMb}
              hint={`XLSX up to ${String(LITURGY_IMPORT_LIMITS.maxSizeMb)} MB and ${String(LITURGY_IMPORT_LIMITS.maxRows)} rows`}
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
            {result ? <LiturgyImportResultView result={result} /> : null}
          </Show>
          <Show when={step === STEP_SAVE}>
            <Fact id="txtImportRowsToSave" label="Rows To Save" value={result?.validRows} />
            <Text id="txtImportSaveHint" tone="muted">Every row is saved together, or none if any row fails.</Text>
            <Show when={problem}>
              <Alert tone="danger" title={PAGE_TITLE}>{problem}</Alert>
            </Show>
          </Show>
        </Stack>
      </PagePanel>
    </Stack>
  )
  //#endregion
}
