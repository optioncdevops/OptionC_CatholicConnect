import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Show } from '@app/components/layout'
import { Alert, Modal } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { useCertificateApprovalHistory } from '../../hooks/useCertificateApprovals'
import type { CertificateApprovalHistoryRow, CertificateApprovalRow } from '../../types/CertificateApproval.types'
import { certificateApprovalHistoryActionLabel } from '../../utils/certificateApprovalUtils'

export interface CertificateHistoryDialogProps {
  /** The certificate whose history is shown; null keeps the dialog closed. */
  item: CertificateApprovalRow | null
  pageTitle: string
  onClose: () => void
}

/** "Certificate History": every action on one certificate (requested, approved, rejected, viewed, reissued, cancelled), latest first. */
export function CertificateHistoryDialog({ item, pageTitle, onClose }: CertificateHistoryDialogProps) {
  //#region Hooks
  const history = useCertificateApprovalHistory(item?.id)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CertificateApprovalHistoryRow>[]>(() => [
    { id: 'at', header: 'Date', accessorFn: (row) => formatUtcDateTime(row.at) },
    { id: 'action', header: 'Action', accessorFn: (row) => certificateApprovalHistoryActionLabel(row.action) },
    { id: 'byName', header: 'By', accessorFn: (row) => row.byName ?? '-' },
    { id: 'note', header: 'Note', accessorFn: (row) => row.note ?? '-', enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <Modal id="dlgCertificateApprovalHistory" open={item !== null} onClose={onClose} title="Certificate History" description={item ? `${item.code} · ${item.kindName} · ${item.memberName ?? '-'}` : undefined}>
      <Show when={history.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(history.error)}</Alert>
      </Show>
      <DataTable
        id="tblCertificateApprovalHistory"
        embedded
        columns={columns}
        data={history.data ?? []}
        getRowId={(row) => String(row.id)}
        loading={history.isLoading}
        searchable={false}
        columnMenu={false}
        emptyTitle="No History"
        emptyDescription="No action has been recorded for this certificate."
      />
    </Modal>
  )
  //#endregion
}
