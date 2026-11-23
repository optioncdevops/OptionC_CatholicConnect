import { useMemo } from 'react'
import { ArrowRightLeft, X } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { DataTable } from '@app/components/dataTable'
import { Fact, Grid, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, Modal } from '@app/components/ui'
import type { TransferReviewRow } from '../../types/PastorTransfer.types'

export interface PastorTransferReviewModalProps {
  open: boolean
  /** The moves to confirm: who goes from which parish and role to which parish and role. */
  rows: TransferReviewRow[]
  /** The date the transfer takes effect, as text (the day it is confirmed). */
  effectiveDate: string
  loading: boolean
  onConfirm: () => void
  onCancel: () => void
}

/**
 * The review before a transfer is sent: how many people move, who they are, where each one serves now and where he goes, and the date the transfer takes
 * effect. Nothing is sent until Confirm Transfer is pressed; Cancel (or Close) leaves the choices on the page untouched.
 */
export function PastorTransferReviewModal({ open, rows, effectiveDate, loading, onConfirm, onCancel }: PastorTransferReviewModalProps) {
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
      id="dlgTransferPastors"
      open={open}
      onClose={onCancel}
      title="Review Transfer"
      description="Check each move. Nothing changes until you confirm."
      size="xl"
      footer={
        <>
          <Button id="btnConfirmTransferPastors" startIcon={<Icon as={ArrowRightLeft} />} loading={loading} onClick={onConfirm}>Confirm Transfer</Button>
          <Button id="btnCancelTransferPastors" variant="outline" startIcon={<Icon as={X} />} disabled={loading} onClick={onCancel}>Cancel</Button>
        </>
      }
    >
      <Stack gap={4}>
        <Grid cols={2}>
          <Fact id="txtTransferReviewCount" label="People Affected" value={String(rows.length)} />
          <Fact id="txtTransferReviewDate" label="Effective Date" value={effectiveDate} />
        </Grid>
        <Alert tone="info">
          <Text size="sm">The transfer takes effect when you confirm it. The server records the time of confirmation, and the current post of each person is closed on that date.</Text>
        </Alert>
        <DataTable
          id="tblTransferReview"
          level="secondary"
          columns={columns}
          data={rows}
          getRowId={(row) => String(row.userId)}
          initialPageSize={25}
          emptyTitle="No Moves To Review"
        />
      </Stack>
    </Modal>
  )
  //#endregion
}
