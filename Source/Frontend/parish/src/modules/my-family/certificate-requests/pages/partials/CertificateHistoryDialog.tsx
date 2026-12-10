import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Show } from '@app/components/layout'
import { Alert, Modal } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { useCertificateHistory } from '../../hooks/useCertificateRequests'
import type { CertificateHistoryRow, CertificateItemRow } from '../../types/CertificateRequest.types'
import { certificateHistoryActionLabel } from '../../utils/certificateRequestUtils'

export interface CertificateHistoryDialogProps {
  /** The certificate whose history is shown; null keeps the dialog closed. */
  item: CertificateItemRow | null
  pageTitle: string
  onClose: () => void
}

/** "Certificate History": every action on one certificate (requested, approved, rejected, viewed, reissued, cancelled), latest first. */
export function CertificateHistoryDialog({ item, pageTitle, onClose }: CertificateHistoryDialogProps) {
  //#region Hooks
  const history = useCertificateHistory(item?.id)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CertificateHistoryRow>[]>(() => [
    { id: 'at', header: 'Date', accessorFn: (row) => formatUtcDateTime(row.at) },
    { id: 'action', header: 'Action', accessorFn: (row) => certificateHistoryActionLabel(row.action) },
    { id: 'byName', header: 'By', accessorFn: (row) => row.byName ?? '-' },
    { id: 'note', header: 'Note', accessorFn: (row) => row.note ?? '-', enableSorting: false },
  ], [])
  //#endregion

  //#region Render
  return (
    <Modal id="dlgCertificateHistory" open={item !== null} onClose={onClose} title="Certificate History" description={item ? `${item.code} · ${item.kindName} · ${item.memberName ?? '-'}` : undefined}>
      <Show when={history.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(history.error)}</Alert>
      </Show>
      <DataTable
        id="tblCertificateHistory"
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
