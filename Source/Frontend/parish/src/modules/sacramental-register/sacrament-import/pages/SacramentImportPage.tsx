import { useState } from 'react'
import { AlertTriangle, ArrowLeft, CheckCircle2, Download, Trash2, Upload } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { FileDropzone } from '@app/components/formControls'
import { Fact, Grid, PageHeader, PagePanel, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, SecondaryCard, ConfirmDialog, Icon, PageSpinner, ButtonNavbar } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDateTime } from '@app/utilities/dateFormat'
import { saveFile } from '@app/utilities/fileDownload'
import { useConfirmSacramentImport, useDiscardSacramentImport, useSacramentImportRows, useSacramentImportSummary, useSacramentTemplate, useUploadSacramentFile } from '../hooks/useSacramentImport'
import type { ImportRowFilter, SacramentImportRegister } from '../types/SacramentImport.types'
import { firstFilter, rowsToImport, sacramentRegisterOfPath, toImportRowQuery } from '../utils/sacramentImportUtils'
import { SACRAMENT_IMPORT_FILE_LIMITS, SACRAMENT_IMPORT_MAX_ROWS } from '../validators/SacramentImport.validator'
import { SacramentImportRowsTable } from './partials/SacramentImportRowsTable'

/**
 * The register imports (legacy `import-baptism`, `import-eucharist`, `import-confirmation`, `import-matrimony`, reached from the register lists; features 9 to
 * 12): one page for the four routes, the register taken from the path. It unmounts and mounts again when the route changes, so its state never crosses
 * registers.
 */
export default function SacramentImportPage() {
  const location = useLocation()
  const register = sacramentRegisterOfPath(location.pathname)
  if (!register) return <Navigate to="/" replace />
  return <RegisterImport key={register.key} register={register} />
}

/**
 * The import of one register: download the template, upload the filled file, review the rows the API checked (the rows with an error and the message of each
 * rule, the rows to import), then confirm (only the rows without an error are saved, as entries of the register) or discard. The file is read by the API and
 * never kept. Read Only may download the template and see the pending upload.
 */
function RegisterImport({ register }: { register: SacramentImportRegister }) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(register.listPath)
  const summary = useSacramentImportSummary(register)
  const template = useSacramentTemplate(register)
  const upload = useUploadSacramentFile(register)
  const confirm = useConfirmSacramentImport(register)
  const discard = useDiscardSacramentImport(register)
  //#endregion

  //#region States
  const [files, setFiles] = useState<File[]>([])
  const [filter, setFilter] = useState<ImportRowFilter>('errors')
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [asking, setAsking] = useState<'confirm' | 'discard' | 'replace' | null>(null)
  const pending = summary.data ?? undefined
  const rows = useSacramentImportRows(register, toImportRowQuery(state, filter), pending !== undefined)
  //#endregion

  //#region Handlers
  const showRows = (next: ImportRowFilter) => {
    setFilter(next)
    setState(INITIAL_TABLE_STATE)
  }

  const downloadTemplate = () => {
    template.mutate(undefined, {
      onSuccess: (file) => { saveFile(file, register.templateFileName) },
      onError: (e) => { notify.failure(register.title, e) },
    })
  }

  /** A new upload replaces the pending batch, so the person confirms first when one is waiting. */
  const uploadFile = () => {
    if (pending) setAsking('replace')
    else sendFile()
  }

  const sendFile = () => {
    const file = files[0]
    setAsking(null)
    if (!file) return
    upload.mutate(file, {
      onSuccess: (result) => { notify.result(register.title, result); setFiles([]); showRows(firstFilter(result.data)) },
      onError: (e) => { notify.failure(register.title, e) },
    })
  }

  const confirmImport = () => {
    if (!pending) return
    confirm.mutate(pending.batchId, {
      onSuccess: (result) => { notify.result(register.title, result); setAsking(null); void navigate(register.listPath) },
      onError: (e) => { notify.failure(register.title, e); setAsking(null) },
    })
  }

  const discardUpload = () => {
    discard.mutate(undefined, {
      onSuccess: (result) => { notify.result(register.title, result); setAsking(null) },
      onError: (e) => { notify.failure(register.title, e); setAsking(null) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={register.title}
        actions={
          <Row gap={2}>
            <Button id="btnBackToRegister" variant="ghost" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(register.listPath) }}>{register.listLabel}</Button>
            <Button id="btnDownloadTemplate" variant="outline" startIcon={<Icon as={Download} />} loading={template.isPending} onClick={downloadTemplate}>Download Template</Button>
          </Row>
        }
      />
      <PagePanel>
        <SecondaryCard title="Instructions">
          <Stack gap={2}>
            <Text tone="muted">Download the template, fill one row per entry, keep the header row as it is, and upload the file.</Text>
            <Text tone="muted">Columns marked * are required. Enter dates as YYYY-MM-DD. Fill a Member Id with the member code to link an entry to a member of the parish; leave it empty for a non-member. Fill {register.codeLabel} only when your parish types its ids (General Settings).</Text>
            <Text tone="muted">{register.instructions} At most {SACRAMENT_IMPORT_MAX_ROWS} rows per file.</Text>
            <Text tone="muted">Rows with an error are listed with the reason and are not imported; correct them in the file and upload it again.</Text>
          </Stack>
        </SecondaryCard>
        <Show when={access.canWrite}>
          <SecondaryCard title="Upload File" description={pending ? 'A new upload replaces the pending one.' : undefined}>
            <Stack gap={4}>
              <FileDropzone id="fileSacramentImport" label="Register File" value={files} onChange={setFiles} extensions={SACRAMENT_IMPORT_FILE_LIMITS.extensions} maxSizeMb={SACRAMENT_IMPORT_FILE_LIMITS.maxSizeMb} />
              <Row justify="end">
                <Button id="btnUploadFile" startIcon={<Icon as={Upload} />} disabled={files.length === 0} loading={upload.isPending} onClick={uploadFile}>Upload</Button>
              </Row>
            </Stack>
          </SecondaryCard>
        </Show>
        <Show when={summary.isLoading}>
          <PageSpinner />
        </Show>
        <Show when={summary.error}>
          <Alert tone="danger" title={register.title}>{errorMessage(summary.error)}</Alert>
        </Show>
        <Show when={pending}>
          {pending && (
            <SecondaryCard
              title="Pending Upload"
              actions={
                <Show when={access.canWrite}>
                  <Row gap={2}>
                    <Button id="btnConfirmImport" startIcon={<Icon as={CheckCircle2} />} disabled={rowsToImport(pending) === 0} onClick={() => { setAsking('confirm') }}>Confirm Import</Button>
                    <Button id="btnDiscardImport" variant="outline" startIcon={<Icon as={Trash2} />} onClick={() => { setAsking('discard') }}>Discard</Button>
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
                  id="navImportRows"
                  ariaLabel="Choose Rows"
                  value={filter}
                  onChange={showRows}
                  items={[
                    { key: 'errors', id: 'tabImportErrors', label: <>Rows With Errors <Badge tone={pending.errorRows > 0 ? 'danger' : 'neutral'}>{pending.errorRows}</Badge></>, icon: <Icon as={AlertTriangle} /> },
                    { key: 'valid', id: 'tabImportValid', label: <>Rows To Import <Badge tone="success">{rowsToImport(pending)}</Badge></>, icon: <Icon as={CheckCircle2} /> },
                  ]}
                />
                <Show when={rows.error}>
                  <Alert tone="danger" title={register.title}>{errorMessage(rows.error)}</Alert>
                </Show>
                <SacramentImportRowsTable
                  register={register}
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
        id="dlgConfirmImport"
        open={asking === 'confirm'}
        title="Confirm Import"
        message={pending ? `Are you sure to import ${rowsToImport(pending)} rows into the ${register.listLabel} register? ${pending.errorRows} rows with an error will be skipped.` : ''}
        confirmLabel="Import"
        loading={confirm.isPending}
        onConfirm={confirmImport}
        onCancel={() => { setAsking(null) }}
      />
      <ConfirmDialog
        id="dlgReplaceImport"
        open={asking === 'replace'}
        title="Replace Pending Upload"
        message="Are you sure to replace this Pending Upload? It and its rows are replaced by the new file."
        confirmLabel="Replace"
        tone="warning"
        loading={upload.isPending}
        onConfirm={sendFile}
        onCancel={() => { setAsking(null) }}
      />
      <ConfirmDialog
        id="dlgDiscardImport"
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
