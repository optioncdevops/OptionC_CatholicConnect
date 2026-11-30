import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Show } from '@app/components/layout'
import { Alert, Badge, Button, Modal, Tooltip } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { shortenText } from '@app/utilities/valueConvert'
import { useCfrSyncAudit } from '../../hooks/useCfrSync'
import type { CfrSyncAuditRow, CfrSyncEntityRef } from '../../types/CfrSync.types'
import { cfrSyncEntityLabel, cfrSyncErrorText, type CfrSyncKindConfig } from '../../utils/cfrSyncUtils'

/** The longest message shown in a cell before it is cut (the tooltip holds the whole text). */
const MESSAGE_PREVIEW_LENGTH = 80

interface CfrSyncHistoryModalProps {
  config: CfrSyncKindConfig
  /** The entity whose history is shown; `undefined` closes the dialog. */
  entity: CfrSyncEntityRef | undefined
  /** The name of the entity, for the dialog description. */
  name: string
  onClose: () => void
}

/** The history of one record: every push made for it, newest first (at most 50 rows). It never shows a password. */
export function CfrSyncHistoryModal({ config, entity, name, onClose }: CfrSyncHistoryModalProps) {
  //#region Hooks
  const audit = useCfrSyncAudit(config, entity)
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CfrSyncAuditRow>[]>(() => [
    { id: 'processedDate', header: 'Date', accessorFn: (row) => formatUtcDateTime(row.processedDate) },
    {
      id: 'result',
      header: 'Result',
      accessorFn: (row) => (row.success ? 'Synced' : 'Failed'),
      cell: ({ row }) => <Badge tone={row.original.success ? 'success' : 'danger'} dot>{row.original.success ? 'Synced' : 'Failed'}</Badge>,
    },
    { id: 'outcome', header: 'Outcome', accessorFn: (row) => row.outcome ?? '-' },
    { id: 'errorCode', header: 'Error Code', accessorFn: (row) => row.errorCode ?? '-' },
    {
      id: 'errorMessage',
      header: 'Message',
      accessorFn: (row) => row.errorMessage ?? '-',
      cell: ({ row }) => <Tooltip content={cfrSyncErrorText(row.original.errorCode, row.original.errorMessage)}>{shortenText(row.original.errorMessage, MESSAGE_PREVIEW_LENGTH) || '-'}</Tooltip>,
    },
    { id: 'triggeredBy', header: 'Triggered By', accessorFn: (row) => row.triggeredBy ?? '-' },
  ], [])
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgCfrSyncHistory"
      open={entity !== undefined}
      onClose={onClose}
      title="CFR Sync History"
      description={entity ? `${cfrSyncEntityLabel(entity.entityType)}: ${name}` : undefined}
      size="xl"
      footer={<Button id="btnCloseCfrSyncHistory" variant="outline" onClick={onClose}>Close</Button>}
    >
      <Show when={audit.error}>
        <Alert tone="danger" title={config.title}>{errorMessage(audit.error)}</Alert>
      </Show>
      <DataTable
        id="tblCfrSyncHistory"
        level="secondary"
        columns={columns}
        data={audit.data ?? []}
        getRowId={(row) => String(row.id)}
        loading={audit.isLoading || audit.isFetching}
        searchable={false}
        columnMenu={false}
        hidePrint
        emptyTitle="No History Found"
        emptyDescription="This record has not been sent to CFR yet."
      />
    </Modal>
  )
  //#endregion
}
