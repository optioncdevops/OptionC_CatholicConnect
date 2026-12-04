import { useMemo, useState } from 'react'
import { Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { CommonRadio } from '@app/components/formControls'
import { PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, IconButton } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useSession } from '@app/stores/sessionStore'
import { formatDate } from '@app/utilities/dateFormat'
import { idToText } from '@app/utilities/valueConvert'
import { PaymentMethodModal } from '../components/PaymentMethodModal'
import { useAddPaymentMethod, useDeletePaymentMethod, usePaymentMethods, useSetPrimaryPaymentMethod } from '../hooks/usePaymentMethods'
import type { PaymentMethod, PaymentMethodFields, PaymentMethodSubmitResult } from '../types/PaymentMethod.types'
import { PAYMENT_METHOD_PATHS, accountLabel, accountTypeLabel, failedReasonFromError, holderName } from '../utils/paymentMethodUtils'

const PAGE_TITLE = 'My Payment Methods'

/**
 * My Payment Methods (`/payment-methods`, Donor, menu 316 under My Activities; MattMoney's own "Payment Methods" list): the donor's saved cards
 * and checking accounts of his home organisation (the organisation of the session), Primary first, with Account Holder Name, Account
 * ("Visa | XXXX-1111"), Account Type and Created On. The list is small and bounded (the donor's methods of one organisation), so it is returned
 * whole and shown in client mode (rule F-4). Add Payment Method opens the add dialog (the details go once to the API, which tokenises them with
 * MattMoney). The actions column holds a radio per row without text, named by its tooltip "Primary" / "Make Primary" (one group: the checked row
 * is the Primary method; choosing another asks first, owner request 2026-11-30) and Delete, which asks first and is not offered on the Primary method (the API refuses it too).
 */
export default function PaymentMethodsPage() {
  //#region Hooks
  const access = useFeatureAccess(PAYMENT_METHOD_PATHS.list)
  const user = useSession((state) => state.user)
  const organizationId = user?.organizationId
  const { data, isLoading, isFetching, error } = usePaymentMethods(organizationId)
  const add = useAddPaymentMethod()
  const setPrimary = useSetPrimaryPaymentMethod()
  const remove = useDeletePaymentMethod()
  //#endregion

  //#region States
  const [adding, setAdding] = useState(false)
  const [toPrimary, setToPrimary] = useState<PaymentMethod | null>(null)
  const [toDelete, setToDelete] = useState<PaymentMethod | null>(null)
  //#endregion

  //#region Handlers
  const handleAdd = async (fields: PaymentMethodFields): Promise<PaymentMethodSubmitResult> => {
    try {
      notify.result(PAGE_TITLE, await add.mutateAsync({ ...fields, organizationId: organizationId ?? 0 }))
      setAdding(false)
      return { saved: true }
    } catch (e) {
      notify.failure(PAGE_TITLE, e)
      return { saved: false, message: errorMessage(e), failedReason: failedReasonFromError(e) ?? null }
    } finally {
      // The request held the typed numbers: drop the mutation (gcTime 0) so they leave the memory.
      add.reset()
    }
  }

  const confirmPrimary = () => {
    if (!toPrimary) return
    setPrimary.mutate(toPrimary.paymentMethodId, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToPrimary(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToPrimary(null) },
    })
  }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.paymentMethodId, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  // The actions column (DataTable places the column with id 'actions' first): one radio per row, all rows in one radio group, so
  // the checked one is the Primary method and choosing another asks first; Delete beside it, never on the Primary method.
  const columns = useMemo<ColumnDef<PaymentMethod>[]>(() => [
    {
      id: 'actions',
      header: 'Actions',
      enableSorting: false,
      enableHiding: false,
      meta: { align: 'left', system: true, fit: true },
      cell: ({ row }) => (
        <Row gap={1}>
          <CommonRadio
            name="rdoPrimaryPaymentMethod"
            radioValue={row.id}
            label={row.original.isPrimary ? 'Primary' : 'Make Primary'}
            value={row.original.isPrimary ? row.id : ''}
            disabled={!access.canWrite}
            onValueChange={() => { if (!row.original.isPrimary) setToPrimary(row.original) }}
          />
          <Show when={access.canWrite && !row.original.isPrimary}>
            <IconButton id={`menuItemDeletePaymentMethod${row.id}`} label="Delete" tone="danger" size="sm" icon={<Icon as={Trash2} />} onClick={() => { setToDelete(row.original) }} />
          </Show>
        </Row>
      ),
    },
    { id: 'holder', header: 'Account Holder Name', accessorFn: (row) => holderName(row), enableSorting: false },
    { id: 'account', header: 'Account', accessorFn: (row) => accountLabel(row), enableSorting: false },
    { id: 'accountType', header: 'Account Type', accessorFn: (row) => accountTypeLabel(row), enableSorting: false },
    { id: 'createdOn', header: 'Created On', accessorFn: (row) => formatDate(row.createdAt), enableSorting: false },
  ], [access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={(
          <Show when={access.canWrite && Boolean(organizationId)}>
            <Button id="btnAddPaymentMethod" variant="primary" startIcon={<Icon as={Plus} />} onClick={() => { setAdding(true) }}>Add Payment Method</Button>
          </Show>
        )}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblPaymentMethods"
        columns={columns}
        data={data ?? []}
        getRowId={(row) => idToText(row.paymentMethodId)}
        loading={isLoading || isFetching}
        searchable={false}
        columnMenu={false}
        emptyTitle="No Payment Methods"
        emptyDescription="Add a card or a checking account to pay your donations."
      />
      <PaymentMethodModal open={adding} pageTitle={PAGE_TITLE} onSubmit={handleAdd} onClose={() => { setAdding(false) }} />
      <ConfirmDialog
        id="dlgPrimaryPaymentMethod"
        open={toPrimary !== null}
        title="Make Primary"
        message="Are you sure to make this your primary Payment Method?"
        recordName={toPrimary ? accountLabel(toPrimary) : undefined}
        confirmLabel="Confirm"
        loading={setPrimary.isPending}
        onConfirm={confirmPrimary}
        onCancel={() => { setToPrimary(null) }}
      />
      <ConfirmDialog
        id="dlgDeletePaymentMethod"
        open={toDelete !== null}
        title="Delete Payment Method"
        message="Are you sure to delete this Payment Method? This cannot be undone."
        recordName={toDelete ? accountLabel(toDelete) : undefined}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}
