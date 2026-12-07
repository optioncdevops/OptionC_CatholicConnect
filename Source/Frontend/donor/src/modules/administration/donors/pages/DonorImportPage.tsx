import { useCallback, useState } from 'react'
import { ArrowLeft, ArrowRight, Download, Save, X } from '@app/components/icons/fontAwesome'
import { Navigate, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Fact, Grid, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, PrimaryCard, Skeleton, Stepper } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useSession } from '@app/stores/sessionStore'
import { fileTimestamp } from '@app/utilities/dateFormat'
import { downloadBlob } from '@app/utilities/downloadFile'
import { useCommitDonorImport, useDonorCountries, useDonorStates, useDownloadDonorImportTemplate, useValidateDonorImport } from '../hooks/useDonors'
import type { DonorImportFields, DonorImportPreviewRow } from '../types/Donor.types'
import {
  DONOR_IMPORT_STEPS, DONOR_PATHS, applyImportEdit, importPreviewFromError, importTemplateFileName, otherImportEmails, toCountryNameOptions, toImportRows, toStateCodeOptions,
} from '../utils/donorUtils'
import { DONOR_IMPORT_LIMITS, validateDonorImportFile } from '../validators/Donor.validator'
import { ImportPreviewTable } from './partials/ImportPreviewTable'
import { ImportRowModal } from './partials/ImportRowModal'

const PAGE_TITLE = 'Import Donors'
const STEP_DOWNLOAD = 0
const STEP_UPLOAD = 1
const STEP_PREVIEW = 2
const STEP_SAVE = 3

/**
 * Import Donors (`/donors/import`, Admin; legacy `import-donors`, "Donor Details Upload Wizard") in four steps: download the template, upload
 * the filled workbook (read on the server in memory, never stored), preview every row with its errors and e-mail status and correct rows in
 * the browser, save. The save sends the edited rows and the server checks them again: rows with errors come back to the preview (422), a clean
 * set is imported in one transaction (new accounts get no password; existing accounts join; members are skipped). No welcome mail (mail is off).
 */
export default function DonorImportPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(DONOR_PATHS.list)
  const download = useDownloadDonorImportTemplate()
  const validate = useValidateDonorImport()
  const commit = useCommitDonorImport()
  const { data: states } = useDonorStates()
  const { data: countries } = useDonorCountries()
  const organizationName = useSession((session) => session.user?.organizationName)
  const organizationId = useSession((session) => session.user?.organizationId)
  //#endregion

  //#region States
  const [step, setStep] = useState(STEP_DOWNLOAD)
  const [files, setFiles] = useState<File[]>([])
  const [fileError, setFileError] = useState<string>()
  const [rows, setRows] = useState<DonorImportPreviewRow[]>()
  const [problem, setProblem] = useState<string>()
  const [editing, setEditing] = useState<DonorImportPreviewRow>()
  //#endregion

  //#region Functions
  const errorRows = rows?.filter((row) => row.errors.length > 0).length ?? 0
  const rowCount = rows?.length ?? 0
  const countOf = (status: string) => rows?.filter((row) => row.emailStatus === status).length ?? 0
  const canGoNext = step === STEP_UPLOAD
    ? files.length > 0 && fileError === undefined && !validate.isPending
    : step === STEP_PREVIEW
      ? rowCount > 0 && errorRows === 0
      : true
  //#endregion

  //#region Handlers
  const handleDownload = () => {
    download.mutate(undefined, {
      onSuccess: (file) => { downloadBlob(file, importTemplateFileName(organizationName, organizationId, fileTimestamp())) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }

  const handleFilesChange = (next: File[]) => {
    setFiles(next)
    setFileError(next.length > 0 ? validateDonorImportFile(next[0]) : undefined)
  }

  /** Moves to the preview and asks the server to read the workbook; nothing is saved here. */
  const handleValidate = () => {
    const file = files[0]
    const refused = validateDonorImportFile(file)
    if (!file || refused) {
      setFileError(refused)
      return
    }
    setRows(undefined)
    setProblem(undefined)
    setStep(STEP_PREVIEW)
    validate.mutate(file, {
      onSuccess: (answer) => { setRows(answer.data.rows); notify.result(PAGE_TITLE, answer) },
      onError: (e) => { setProblem(errorMessage(e)); notify.failure(PAGE_TITLE, e) },
    })
  }

  const handleNext = () => {
    if (step === STEP_UPLOAD) handleValidate()
    else setStep(step + 1)
  }

  const handleBack = () => {
    if (step === STEP_PREVIEW) {
      setRows(undefined)
      setProblem(undefined)
    }
    setStep(step - 1)
  }

  const handleEdit = useCallback((row: DonorImportPreviewRow) => { setEditing(row) }, [])

  const handleRemove = useCallback((row: DonorImportPreviewRow) => {
    setRows((current) => current?.filter((item) => item.rowNumber !== row.rowNumber))
  }, [])

  const handleSaveRow = (values: DonorImportFields) => {
    if (!editing) return
    const edited = applyImportEdit(editing, values)
    setRows((current) => current?.map((item) => (item.rowNumber === edited.rowNumber ? edited : item)))
    setEditing(undefined)
  }

  /** Imports the rows; rows the server refuses (422) come back to the preview with their errors. */
  const handleSave = () => {
    if (!rows) return
    setProblem(undefined)
    commit.mutate({ rows: toImportRows(rows) }, {
      onSuccess: (answer) => { notify.result(PAGE_TITLE, answer); void navigate(DONOR_PATHS.list) },
      onError: (e) => {
        notify.failure(PAGE_TITLE, e)
        const refused = importPreviewFromError(e)
        if (refused) {
          setRows(refused.rows)
          setStep(STEP_PREVIEW)
        } else {
          setProblem(errorMessage(e))
        }
      },
    })
  }
  //#endregion

  //#region Render
  if (!access.canWrite) return <Navigate to={DONOR_PATHS.list} replace />

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Stepper steps={[...DONOR_IMPORT_STEPS]} current={step} />
      <PrimaryCard>
        <Stack gap={4}>
          <Show when={step === STEP_DOWNLOAD}>
            <Text id="txtImportDownloadHint" tone="muted">Download the template, fill one donor per row and keep the columns marked with * filled. Dates are mm/dd/yyyy. Pick the Physical Country from the Countries sheet of the template.</Text>
            <Row>
              <Button id="btnDownloadTemplate" startIcon={<Icon as={Download} />} loading={download.isPending} onClick={handleDownload}>Download Template</Button>
            </Row>
          </Show>
          <Show when={step === STEP_UPLOAD}>
            <FileDropzone
              id="fileDonorImport"
              label="Upload Completed Spreadsheet"
              required
              value={files}
              onChange={handleFilesChange}
              extensions={DONOR_IMPORT_LIMITS.extensions}
              maxSizeMb={DONOR_IMPORT_LIMITS.maxSizeMb}
              hint={`XLSX up to ${String(DONOR_IMPORT_LIMITS.maxSizeMb)} MB and ${String(DONOR_IMPORT_LIMITS.maxRows)} donors`}
              error={fileError}
            />
          </Show>
          <Show when={step === STEP_PREVIEW}>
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
            <Show when={rows}>
              <Grid cols={4}>
                <Fact id="txtImportRowCount" label="Rows" value={rowCount} />
                <Fact id="txtImportErrorRows" label="Rows With Errors" value={errorRows} />
                <Fact id="txtImportNewCount" label="New Accounts" value={countOf('New')} />
                <Fact id="txtImportMemberCount" label="Already Members" value={countOf('Member')} />
              </Grid>
              <Show when={errorRows > 0}>
                <Text id="txtImportErrorHint" tone="muted">Edit or remove the rows with errors to continue.</Text>
              </Show>
              <ImportPreviewTable rows={rows ?? []} onEdit={handleEdit} onRemove={handleRemove} />
            </Show>
          </Show>
          <Show when={step === STEP_SAVE}>
            <Grid cols={4}>
              <Fact id="txtImportRowsToSave" label="Rows To Save" value={rowCount} />
              <Fact id="txtImportNewAccounts" label="New Accounts" value={countOf('New')} />
              <Fact id="txtImportJoining" label="Existing Accounts" value={countOf('Existing') + countOf('Deleted')} />
              <Fact id="txtImportSkipped" label="Already Members" value={countOf('Member')} />
            </Grid>
            <Text id="txtImportSaveHint" tone="muted">Every row is checked again and saved together. New accounts have no password until the donor resets it or an Admin sets one.</Text>
            <Show when={problem}>
              <Alert tone="danger" title={PAGE_TITLE}>{problem}</Alert>
            </Show>
          </Show>
        </Stack>
      </PrimaryCard>
      <Row justify="center" wrap>
        <Button id="btnCancelImport" variant="outline" startIcon={<Icon as={X} />} onClick={() => { void navigate(DONOR_PATHS.list) }}>Cancel</Button>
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
      </Row>
      <ImportRowModal
        row={editing}
        otherEmails={editing && rows ? otherImportEmails(rows, editing.rowNumber) : []}
        stateOptions={toStateCodeOptions(states)}
        countryOptions={toCountryNameOptions(countries)}
        pageTitle={PAGE_TITLE}
        onSave={handleSaveRow}
        onClose={() => { setEditing(undefined) }}
      />
    </Stack>
  )
  //#endregion
}
