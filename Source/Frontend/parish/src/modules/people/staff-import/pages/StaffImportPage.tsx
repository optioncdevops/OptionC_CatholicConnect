import { useState } from 'react'
import { AlertTriangle, ArrowLeft, CheckCircle2, Download, Trash2, Upload } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Fact, Grid, PageHeader, PagePanel, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, SecondaryCard, ConfirmDialog, Icon, PageSpinner, ButtonNavbar } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDateTime } from '@app/utilities/dateFormat'
import { saveFile } from '@app/utilities/fileDownload'
import { useConfirmStaffImport, useDiscardStaffImport, useStaffImportRows, useStaffImportSummary, useStaffTemplate, useUploadStaffFile } from '../hooks/useStaffImport'
import type { ImportRowFilter } from '../types/StaffImport.types'
import { STAFF_TEMPLATE_FILE_NAME, firstFilter, rowsToImport, toImportRowQuery } from '../utils/staffImportUtils'
import { STAFF_IMPORT_FILE_LIMITS, STAFF_IMPORT_MAX_ROWS } from '../validators/StaffImport.validator'
import { StaffImportRowsTable } from './partials/StaffImportRowsTable'

const PAGE_TITLE = 'Import Staff'

/**
 * Import Staff (legacy `import-staff`, reached from the Staff screen, feature 7): download the template with the parish's lists, upload the filled
 * file, review the rows the API checked (the rows with an error and the message of each rule, the rows to import), then confirm (only the rows
 * without an error are saved, each as a staff member with the Staff role) or discard. The file is read by the API and never kept; a password is
 * never shown back (the legacy grid showed it). Read Only may download the template and see the pending upload.
 */
export default function StaffImportPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/staff')
  const summary = useStaffImportSummary()
  const template = useStaffTemplate()
  const upload = useUploadStaffFile()
  const confirm = useConfirmStaffImport()
  const discard = useDiscardStaffImport()
  //#endregion

  //#region States
  const [files, setFiles] = useState<File[]>([])
  const [filter, setFilter] = useState<ImportRowFilter>('errors')
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [asking, setAsking] = useState<'confirm' | 'discard' | null>(null)
  const pending = summary.data ?? undefined
  const rows = useStaffImportRows(toImportRowQuery(state, filter), pending !== undefined)
  //#endregion

  //#region Handlers
  const showRows = (next: ImportRowFilter) => {
    setFilter(next)
    setState(INITIAL_TABLE_STATE)
  }

  const downloadTemplate = () => {
    template.mutate(undefined, {
      onSuccess: (file) => { saveFile(file, STAFF_TEMPLATE_FILE_NAME) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }

  const uploadFile = () => {
    const file = files[0]
    if (!file) return
    upload.mutate(file, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setFiles([]); showRows(firstFilter(result.data)) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }

  const confirmImport = () => {
    if (!pending) return
    confirm.mutate(pending.batchId, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setAsking(null); void navigate('/staff') },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setAsking(null) },
    })
  }

  const discardUpload = () => {
    discard.mutate(undefined, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setAsking(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setAsking(null) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Row gap={2}>
            <Button id="btnBackToStaff" variant="ghost" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate('/staff') }}>Staff</Button>
            <Button id="btnDownloadStaffTemplate" variant="outline" startIcon={<Icon as={Download} />} loading={template.isPending} onClick={downloadTemplate}>Download Template</Button>
          </Row>
        }
      />
      <PagePanel>
        <SecondaryCard title="Instructions">
          <Stack gap={2}>
            <Text tone="muted">Download the template, fill one row per staff member on the Staff sheet, keep the header row as it is, and upload the file.</Text>
            <Text tone="muted">Columns marked * are required. Enter dates as YYYY-MM-DD and pick the listed values from the drop-downs. Fill Staff Id only when your parish types its ids (General Settings).</Text>
            <Text tone="muted">Every imported person becomes a staff member with the Staff role and signs in with the sign-in email and password of the row. At most {STAFF_IMPORT_MAX_ROWS} rows per file.</Text>
            <Text tone="muted">Rows with an error are listed with the reason and are not imported; correct them in the file and upload it again.</Text>
          </Stack>
        </SecondaryCard>
        <Show when={access.canWrite}>
          <SecondaryCard title="Upload File" description={pending ? 'A new upload replaces the pending one.' : undefined}>
            <Stack gap={4}>
              <FileDropzone id="fileStaffImport" label="Staff File" value={files} onChange={setFiles} extensions={STAFF_IMPORT_FILE_LIMITS.extensions} maxSizeMb={STAFF_IMPORT_FILE_LIMITS.maxSizeMb} />
              <Row justify="end">
                <Button id="btnUploadStaffFile" startIcon={<Icon as={Upload} />} disabled={files.length === 0} loading={upload.isPending} onClick={uploadFile}>Upload</Button>
              </Row>
            </Stack>
          </SecondaryCard>
        </Show>
        <Show when={summary.isLoading}>
          <PageSpinner />
        </Show>
        <Show when={summary.error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(summary.error)}</Alert>
        </Show>
        <Show when={pending}>
          {pending && (
            <SecondaryCard
              title="Pending Upload"
              actions={
                <Show when={access.canWrite}>
                  <Row gap={2}>
                    <Button id="btnConfirmStaffImport" startIcon={<Icon as={CheckCircle2} />} disabled={rowsToImport(pending) === 0} onClick={() => { setAsking('confirm') }}>Confirm Import</Button>
                    <Button id="btnDiscardStaffImport" variant="outline" startIcon={<Icon as={Trash2} />} onClick={() => { setAsking('discard') }}>Discard</Button>
                  </Row>
                </Show>
              }
            >
              <Stack gap={5}>
                <Grid cols={3}>
                  <Fact id="txtImportFile" label="File" value={pending.fileName} />
                  <Fact id="txtImportUploadedBy" label="Uploaded By" value={pending.uploadedBy} />
                  <Fact id="txtImportUploadedAt" label="Uploaded On" value={formatDateTime(pending.uploadedAt)} />
                  <Fact id="txtImportTotalRows" label="Rows" value={pending.totalRows} />
                  <Fact id="txtImportErrorRows" label="Rows With Errors" value={pending.errorRows} />
                  <Fact id="txtImportValidRows" label="Rows To Import" value={rowsToImport(pending)} />
                </Grid>
                <ButtonNavbar
                  id="navStaffImportRows"
                  ariaLabel="Choose Rows"
                  value={filter}
                  onChange={showRows}
                  items={[
                    { key: 'errors', id: 'tabStaffImportErrors', label: <>Rows With Errors <Badge tone={pending.errorRows > 0 ? 'danger' : 'neutral'}>{pending.errorRows}</Badge></>, icon: <Icon as={AlertTriangle} /> },
                    { key: 'valid', id: 'tabStaffImportValid', label: <>Rows To Import <Badge tone="success">{rowsToImport(pending)}</Badge></>, icon: <Icon as={CheckCircle2} /> },
                  ]}
                />
                <Show when={rows.error}>
                  <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(rows.error)}</Alert>
                </Show>
                <StaffImportRowsTable
                  filter={filter}
                  showCode={!pending.isAutoCode}
                  rows={rows.data?.items ?? []}
                  total={rows.data?.totalCount ?? 0}
                  loading={rows.isLoading || rows.isFetching}
                  state={state}
                  onStateChange={setState}
                />
              </Stack>
            </SecondaryCard>
          )}
        </Show>
      </PagePanel>
      <ConfirmDialog
        id="dlgConfirmStaffImport"
        open={asking === 'confirm'}
        title="Confirm Import"
        message={pending ? `Are you sure to import ${rowsToImport(pending)} rows as Staff? ${pending.errorRows} rows with an error will be skipped.` : ''}
        confirmLabel="Import"
        loading={confirm.isPending}
        onConfirm={confirmImport}
        onCancel={() => { setAsking(null) }}
      />
      <ConfirmDialog
        id="dlgDiscardStaffImport"
        open={asking === 'discard'}
        title="Discard Upload"
        message="Are you sure to discard this Pending Upload? Its rows are removed and nothing is imported."
        confirmLabel="Discard"
        tone="danger"
        loading={discard.isPending}
        onConfirm={discardUpload}
        onCancel={() => { setAsking(null) }}
      />
    </Stack>
  )
  //#endregion
}
