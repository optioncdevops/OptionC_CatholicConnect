import { useState } from 'react'
import { AlertTriangle, ArrowLeft, CheckCircle2, CircleAlert, Download, House, Trash2, Upload, UserCheck } from '@app/components/icons/fontAwesome'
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
import { useConfirmFamilyImport, useDiscardFamilyImport, useFamilyImportRows, useFamilyImportSummary, useFamilyTemplate, useMemberImportRows, useUploadFamilyFile } from '../hooks/useFamilyImport'
import type { FamilyImportView } from '../types/FamilyImport.types'
import { FAMILY_TEMPLATE_FILE_NAME, familiesToImport, firstView, isFamilyView, membersToImport, toImportRowQuery } from '../utils/familyImportUtils'
import { FAMILY_IMPORT_FILE_LIMITS, FAMILY_IMPORT_MAX_ROWS } from '../validators/FamilyImport.validator'
import { FamilyRowsTable } from './partials/FamilyRowsTable'
import { MemberRowsTable } from './partials/MemberRowsTable'

const PAGE_TITLE = 'Import Families And Members'

/**
 * Import Families And Members (legacy `import-family-members`, reached from the Families screen, feature 5): download the template (a Families and a
 * Members sheet with the parish's lists), upload the filled file, review the families and the members the API checked, then confirm (each family
 * without an error is saved with all its members; a family is imported whole or not at all) or discard. The members name their family by its Family
 * Ref (the legacy matched the family name, which mixed two families of the same name). The file is never kept and a password is never shown back.
 */
export default function FamilyImportPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/families')
  const summary = useFamilyImportSummary()
  const template = useFamilyTemplate()
  const upload = useUploadFamilyFile()
  const confirm = useConfirmFamilyImport()
  const discard = useDiscardFamilyImport()
  //#endregion

  //#region States
  const [files, setFiles] = useState<File[]>([])
  const [view, setView] = useState<FamilyImportView>('familyErrors')
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [asking, setAsking] = useState<'confirm' | 'discard' | null>(null)
  const pending = summary.data ?? undefined
  const query = toImportRowQuery(state, view)
  const families = useFamilyImportRows(query, pending !== undefined && isFamilyView(view))
  const members = useMemberImportRows(query, pending !== undefined && !isFamilyView(view))
  const shown = isFamilyView(view) ? families : members
  //#endregion

  //#region Handlers
  const showView = (next: FamilyImportView) => {
    setView(next)
    setState(INITIAL_TABLE_STATE)
  }

  const downloadTemplate = () => {
    template.mutate(undefined, {
      onSuccess: (file) => { saveFile(file, FAMILY_TEMPLATE_FILE_NAME) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }

  const uploadFile = () => {
    const file = files[0]
    if (!file) return
    upload.mutate(file, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setFiles([]); showView(firstView(result.data)) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }

  const confirmImport = () => {
    if (!pending) return
    confirm.mutate(pending.batchId, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setAsking(null); void navigate('/families') },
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
            <Button id="btnBackToFamilies" variant="ghost" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate('/families') }}>Families</Button>
            <Button id="btnDownloadFamilyTemplate" variant="outline" startIcon={<Icon as={Download} />} loading={template.isPending} onClick={downloadTemplate}>Download Template</Button>
          </Row>
        }
      />
      <PagePanel>
        <SecondaryCard title="Instructions">
          <Stack gap={2}>
            <Text tone="muted">Download the template. Fill one row per family on the Families sheet with a Family Ref of your choice (unique in the file), and one row per member on the Members sheet with the Family Ref of the member&apos;s family. Keep the header rows as they are.</Text>
            <Text tone="muted">Columns marked * are required. Enter dates as YYYY-MM-DD and pick the listed values from the drop-downs. Mark at most one member of a family as the head; without one, the first member is the head. Fill the Id columns only when your parish types its ids (General Settings).</Text>
            <Text tone="muted">A member signs in only with Sign-In Access set to Yes, and then needs the sign-in email and password. At most {FAMILY_IMPORT_MAX_ROWS.families} families and {FAMILY_IMPORT_MAX_ROWS.members} members per file.</Text>
            <Text tone="muted">A family is imported with all its members or not at all: when the family or one of its members has an error, nothing of that family is imported. Correct the rows in the file and upload it again.</Text>
          </Stack>
        </SecondaryCard>
        <Show when={access.canWrite}>
          <SecondaryCard title="Upload File" description={pending ? 'A new upload replaces the pending one.' : undefined}>
            <Stack gap={4}>
              <FileDropzone id="fileFamilyImport" label="Families And Members File" value={files} onChange={setFiles} extensions={FAMILY_IMPORT_FILE_LIMITS.extensions} maxSizeMb={FAMILY_IMPORT_FILE_LIMITS.maxSizeMb} />
              <Row justify="end">
                <Button id="btnUploadFamilyFile" startIcon={<Icon as={Upload} />} disabled={files.length === 0} loading={upload.isPending} onClick={uploadFile}>Upload</Button>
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
                    <Button id="btnConfirmFamilyImport" startIcon={<Icon as={CheckCircle2} />} disabled={familiesToImport(pending) === 0} onClick={() => { setAsking('confirm') }}>Confirm Import</Button>
                    <Button id="btnDiscardFamilyImport" variant="outline" startIcon={<Icon as={Trash2} />} onClick={() => { setAsking('discard') }}>Discard</Button>
                  </Row>
                </Show>
              }
            >
              <Stack gap={5}>
                <Grid cols={3}>
                  <Fact id="txtImportFile" label="File" value={pending.fileName} />
                  <Fact id="txtImportUploadedBy" label="Uploaded By" value={pending.uploadedBy} />
                  <Fact id="txtImportUploadedAt" label="Uploaded On" value={formatDateTime(pending.uploadedAt)} />
                  <Fact id="txtImportFamilies" label="Families To Import" value={`${familiesToImport(pending)} of ${pending.totalFamilies}`} />
                  <Fact id="txtImportMembers" label="Members To Import" value={`${membersToImport(pending)} of ${pending.totalMembers}`} />
                </Grid>
                <ButtonNavbar
                  id="navFamilyImportRows"
                  ariaLabel="Choose Rows"
                  value={view}
                  onChange={showView}
                  items={[
                    { key: 'familyErrors', id: 'tabFamilyImportFamilyErrors', label: <>Families With Errors <Badge tone={pending.familyErrorRows > 0 ? 'danger' : 'neutral'}>{pending.familyErrorRows}</Badge></>, icon: <Icon as={AlertTriangle} /> },
                    { key: 'familyValid', id: 'tabFamilyImportFamilies', label: <>Families To Import <Badge tone="success">{familiesToImport(pending)}</Badge></>, icon: <Icon as={House} /> },
                    { key: 'memberErrors', id: 'tabFamilyImportMemberErrors', label: <>Members With Errors <Badge tone={pending.memberErrorRows > 0 ? 'danger' : 'neutral'}>{pending.memberErrorRows}</Badge></>, icon: <Icon as={CircleAlert} /> },
                    { key: 'memberValid', id: 'tabFamilyImportMembers', label: <>Members To Import <Badge tone="success">{membersToImport(pending)}</Badge></>, icon: <Icon as={UserCheck} /> },
                  ]}
                />
                <Show when={shown.error}>
                  <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(shown.error)}</Alert>
                </Show>
                <Show when={isFamilyView(view)}>
                  <FamilyRowsTable
                    withErrors={view === 'familyErrors'}
                    showCode={!pending.isAutoCode}
                    rows={families.data?.items ?? []}
                    total={families.data?.totalCount ?? 0}
                    loading={families.isLoading || families.isFetching}
                    state={state}
                    onStateChange={setState}
                  />
                </Show>
                <Show when={!isFamilyView(view)}>
                  <MemberRowsTable
                    withErrors={view === 'memberErrors'}
                    showCode={!pending.isAutoCode}
                    rows={members.data?.items ?? []}
                    total={members.data?.totalCount ?? 0}
                    loading={members.isLoading || members.isFetching}
                    state={state}
                    onStateChange={setState}
                  />
                </Show>
              </Stack>
            </SecondaryCard>
          )}
        </Show>
      </PagePanel>
      <ConfirmDialog
        id="dlgConfirmFamilyImport"
        open={asking === 'confirm'}
        title="Confirm Import"
        message={pending ? `Are you sure to import ${familiesToImport(pending)} Families with ${membersToImport(pending)} Members? The rows with an error will be skipped.` : ''}
        confirmLabel="Import"
        loading={confirm.isPending}
        onConfirm={confirmImport}
        onCancel={() => { setAsking(null) }}
      />
      <ConfirmDialog
        id="dlgDiscardFamilyImport"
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
