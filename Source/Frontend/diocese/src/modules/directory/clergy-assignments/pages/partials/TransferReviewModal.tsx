import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import { Check, X } from '@app/components/icons/fontAwesome'
import { Fact, Grid, Stack } from '@app/components/layout'
import { Alert, Button, Icon, Modal } from '@app/components/ui'
import { formatDate, todayIsoDate } from '@app/utilities/dateFormat'
import type { TransferReviewRow } from '../../types/ClergyAssignment.types'

export interface TransferReviewModalProps {
  open: boolean
  rows: TransferReviewRow[]
  loading: boolean
  onConfirm: () => void
  onCancel: () => void
}

/** "Review Transfer": every move of the transfer with where the priest is now and where he goes; nothing changes until the transfer is confirmed. */
export function TransferReviewModal({ open, rows, loading, onConfirm, onCancel }: TransferReviewModalProps) {
  //#region Columns
  const columns = useMemo<ColumnDef<TransferReviewRow>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'fromParish', header: 'From Parish', accessorKey: 'fromParish' },
    { id: 'fromRole', header: 'Current Role', accessorKey: 'fromRole' },
    { id: 'toParish', header: 'To Parish', accessorKey: 'toParish' },
    { id: 'toRole', header: 'New Role', accessorKey: 'toRole' },
  ], [])
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgTransferClergy"
      open={open}
      onClose={onCancel}
      title="Review Transfer"
      description="Check each move. Nothing changes until you confirm."
      size="xl"
      footer={(
        <>
          <Button id="btnConfirmTransferClergy" startIcon={<Icon as={Check} />} loading={loading} onClick={onConfirm}>Confirm Transfer</Button>
          <Button id="btnCancelTransferClergy" variant="outline" startIcon={<Icon as={X} />} disabled={loading} onClick={onCancel}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={4}>
        <Grid cols={2}>
          <Fact id="txtTransferReviewCount" label="People Affected" value={String(rows.length)} />
          <Fact id="txtTransferReviewDate" label="Effective Date" value={formatDate(todayIsoDate())} />
        </Grid>
        <Alert tone="info">The transfer takes effect when you confirm it. The server records the time of confirmation, and the current post of each person is closed on that date.</Alert>
        <DataTable id="tblTransferReview" level="secondary" columns={columns} data={rows} getRowId={(row) => String(row.clergyId)} initialPageSize={25} emptyTitle="No Moves To Review" />
      </Stack>
    </Modal>
  )
  //#endregion
}
