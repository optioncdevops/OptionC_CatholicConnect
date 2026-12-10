import { useState } from 'react'
import { Download, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Fact, Grid, Row, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, SecondaryCard, Skeleton, TertiaryCard } from '@app/components/ui'
import { formatDate, formatDateTime } from '@app/utilities/dateFormat'
import { downloadBlob } from '@app/utilities/downloadFile'
import { useDeleteSafeEnvironment, useDownloadTrackingCopy, useSafeEnvironment } from '../../hooks/useStaffTracking'
import { backgroundCheckName, safeStatusOf } from '../../utils/staffTrackingUtils'
import { SafeEnvironmentModal } from './SafeEnvironmentModal'

export interface SafeEnvironmentTabProps {
  staffId: number
  pageTitle: string
  /** The Safe Environment right (feature 11) allows changes. */
  canWrite: boolean
}

/**
 * The Safe Environment tab of Staff Details (feature 11, IN5-2): the person's one record (background check, training, renewal date, copy) and its status, computed by the
 * server (Compliant, Due Soon within 90 days, Expired, Not Cleared). A renewal edits the record and replaces the copy.
 */
export function SafeEnvironmentTab({ staffId, pageTitle, canWrite }: SafeEnvironmentTabProps) {
  //#region Hooks
  const record = useSafeEnvironment(staffId, true)
  const remove = useDeleteSafeEnvironment()
  const download = useDownloadTrackingCopy()
  //#endregion

  //#region States
  const [editing, setEditing] = useState(false)
  const [deleting, setDeleting] = useState(false)
  //#endregion

  //#region Functions
  const data = record.data
  const status = data ? safeStatusOf(data.status) : undefined
  //#endregion

  //#region Handlers
  const handleDownload = () => {
    if (!data?.id) return
    download.mutate({ kind: 'safe-environment', id: data.id }, {
      onSuccess: (file) => { downloadBlob(file, data.originalFileName ?? '') },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const confirmDelete = () => {
    if (!data?.id) return
    remove.mutate(data.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setDeleting(false) },
      onError: (e) => { notify.failure(pageTitle, e); setDeleting(false) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={record.isLoading}>
        <Skeleton height="lg" />
      </Show>
      <Show when={record.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(record.error)}</Alert>
      </Show>
      <Show when={data}>
        <SecondaryCard>
          <Stack gap={4}>
            <Row gap={2} justify="between">
              <Badge tone={status?.tone}>{status?.label ?? '-'}</Badge>
              <Row gap={2}>
                <Show when={data?.originalFileName}>
                  <Button id="btnDownloadSafeEnvironmentCopy" variant="outline" startIcon={<Icon as={Download} />} loading={download.isPending} onClick={handleDownload}>Download Copy</Button>
                </Show>
                <Show when={canWrite && data?.id}>
                  <Button id="btnEditSafeEnvironment" variant="outline" startIcon={<Icon as={Pencil} />} onClick={() => { setEditing(true) }}>Edit</Button>
                  <Button id="btnDeleteSafeEnvironment" variant="outline" startIcon={<Icon as={Trash2} />} onClick={() => { setDeleting(true) }}>Delete</Button>
                </Show>
                <Show when={canWrite && !data?.id}>
                  <Button id="btnAddSafeEnvironment" startIcon={<Icon as={Plus} />} onClick={() => { setEditing(true) }}>Add Safe Environment</Button>
                </Show>
              </Row>
            </Row>
            <Grid cols={3}>
              <TertiaryCard title="Background Check">
                <Stack gap={4}>
                  <Fact id="txtBackgroundCheckOn" label="Background Check On" value={formatDate(data?.backgroundCheckOn)} />
                  <Fact id="txtBackgroundCheckResult" label="Background Check Result" value={backgroundCheckName(data?.backgroundCheckResult ?? null)} />
                </Stack>
              </TertiaryCard>
              <TertiaryCard title="Training">
                <Stack gap={4}>
                  <Fact id="txtTrainingProgram" label="Training Program" value={data?.trainingProgram} />
                  <Fact id="txtTrainingCompletedOn" label="Training Completed On" value={formatDate(data?.trainingCompletedOn)} />
                  <Fact id="txtRenewalDueOn" label="Renewal Due On" value={formatDate(data?.renewalDueOn)} />
                </Stack>
              </TertiaryCard>
              <TertiaryCard title="Record">
                <Stack gap={4}>
                  <Fact id="txtSafeEnvironmentCopy" label="Copy" value={data?.originalFileName} />
                  <Fact id="txtSafeEnvironmentUpdatedAt" label="Last Updated" value={formatDateTime(data?.updatedAt)} />
                  <Fact id="txtSafeEnvironmentNotes" label="Notes" value={data?.notes} multiline />
                </Stack>
              </TertiaryCard>
            </Grid>
          </Stack>
        </SecondaryCard>
      </Show>
      <SafeEnvironmentModal open={editing} staffId={staffId} record={data} pageTitle={pageTitle} onClose={() => { setEditing(false) }} />
      <ConfirmDialog
        id="dlgDeleteSafeEnvironment"
        open={deleting}
        title="Delete Safe Environment"
        message="Are you sure to delete this safe environment record and its copy? This cannot be undone."
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setDeleting(false) }}
      />
    </Stack>
  )
  //#endregion
}
