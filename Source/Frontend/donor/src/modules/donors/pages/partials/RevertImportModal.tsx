import { useMemo, useState } from 'react'
import { Undo2, X } from 'lucide-react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, Modal } from '@app/components/ui'
import { idToText } from '@app/utilities/valueConvert'
import { useDonorRevertList, useRevertDonorImport } from '../../hooks/useDonors'
import type { DonorRevertItem } from '../../types/Donor.types'
import { toPageQuery } from '../../utils/donorUtils'

interface RevertImportModalProps {
  open: boolean
  pageTitle: string
  onClose: () => void
}

/**
 * Revert Last Import (legacy Revert modal of the donor list): the accounts and memberships the last import created (accounts with a donation
 * are left out, legacy), paged and searched on the server; Revert asks first, then the server marks them deleted in one transaction.
 */
export function RevertImportModal({ open, pageTitle, onClose }: RevertImportModalProps) {
  //#region Hooks
  const revert = useRevertDonorImport()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [confirming, setConfirming] = useState(false)
  const { data, isLoading, isFetching, error } = useDonorRevertList(toPageQuery(state), open)
  //#endregion

  //#region Handlers
  const handleClose = () => {
    setState(INITIAL_TABLE_STATE)
    onClose()
  }

  const confirmRevert = () => {
    revert.mutate(undefined, {
      onSuccess: (result) => { notify.result(pageTitle, result); setConfirming(false); handleClose() },
      onError: (e) => { notify.failure(pageTitle, e); setConfirming(false) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<DonorRevertItem>[]>(() => [
    { id: 'name', header: 'Donor Name', accessorKey: 'name' },
    { id: 'email', header: 'Email', accessorKey: 'email' },
  ], [])
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgRevertImport"
      open={open}
      onClose={handleClose}
      title="Revert Last Import"
      size="lg"
      footer={(
        <Row>
          <Button id="btnCancelRevertImport" variant="outline" startIcon={<Icon as={X} />} onClick={handleClose}>Cancel</Button>
          <Button id="btnRevertImport" variant="danger" startIcon={<Icon as={Undo2} />} disabled={(data?.totalCount ?? 0) === 0} onClick={() => { setConfirming(true) }}>Revert</Button>
        </Row>
      )}
    >
      <Stack gap={4}>
        <Show when={error}>
          <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
        </Show>
        <DataTable
          id="tblRevertImport"
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => idToText(row.userId)}
          loading={isLoading || isFetching}
          searchPlaceholder="Search by name or email..."
          columnMenu={false}
          emptyTitle="Nothing To Revert"
          emptyDescription="The last import has no donor left to revert."
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
      </Stack>
      <ConfirmDialog
        id="dlgConfirmRevertImport"
        open={confirming}
        title="Revert Last Import"
        message="The Donors Of The Last Import Will Be Removed From The Organization."
        confirmLabel="Revert"
        tone="danger"
        loading={revert.isPending}
        onConfirm={confirmRevert}
        onCancel={() => { setConfirming(false) }}
      />
    </Modal>
  )
  //#endregion
}
