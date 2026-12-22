import { useMemo, useState } from 'react'
import { Save, Search, X } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { zodResolver } from '@hookform/resolvers/zod'
import { useFieldArray, useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { ALL_ROWS_PAGE_SIZE, DataTable } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { FilterAction, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, PageSpinner, SecondaryCard } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaleForReturn, useSaveReturn } from '../../hooks/useStoreSales'
import type { StoreReturnFormValues, StoreSale } from '../../types/StoreSales.types'
import { newSubmissionKey } from '../../utils/storeInventoryUtils'
import { STORE_PAYMENT_METHOD_LABEL, STORE_REFUND_METHOD_OPTIONS, STORE_SALE_STATUS_VIEW, moneyText, returnFormValues, toReturnInput } from '../../utils/storeSalesUtils'
import { STORE_SALES_FIELD_LIMITS, storeReceiptLookupSchema, storeReturnSchema } from '../../validators/StoreSales.validator'
import { formatDate } from '@app/utilities/dateFormat'

export interface NewReturnFormProps {
  pageTitle: string
  /** Called after a return was recorded, so the list can open. */
  onReturned: () => void
}

interface ReturnAttempt {
  fingerprint: string
  key: string
}

interface ReturnLinesFormProps {
  sale: StoreSale
  pageTitle: string
  onReturned: () => void
  onCancel: () => void
}

/** The items of the sale to take back, the reason, the refund method and the notes. The refund of each line is worked out by the server from what the customer paid for it. */
function ReturnLinesForm({ sale, pageTitle, onReturned, onCancel }: ReturnLinesFormProps) {
  //#region Hooks
  const saveReturn = useSaveReturn()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [attempt, setAttempt] = useState<ReturnAttempt>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<StoreReturnFormValues>({ resolver: zodResolver(storeReturnSchema), defaultValues: returnFormValues(sale) })
  const lines = useFieldArray({ control, name: 'lines' })
  //#endregion

  //#region Handlers
  const onValid = async (values: StoreReturnFormValues) => {
    setFormError(undefined)
    const fingerprint = JSON.stringify(toReturnInput(sale.header.saleId, values, ''))
    const key = attempt?.fingerprint === fingerprint ? attempt.key : newSubmissionKey()
    setAttempt({ fingerprint, key })
    try {
      notify.result(pageTitle, await saveReturn.mutateAsync(toReturnInput(sale.header.saleId, values, key)))
      setAttempt(undefined)
      onReturned()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StoreReturnFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StoreReturnFormValues['lines'][number]>[]>(() => [
    { id: 'name', header: 'Item Name', accessorKey: 'name', enableSorting: false },
    { id: 'returnable', header: 'Can Return Up To', accessorKey: 'returnable', enableSorting: false },
    { id: 'quantity', header: 'Quantity To Return', enableSorting: false, cell: ({ row }) => <FormTextField control={control} id={`txtReturnLineQuantity${String(row.original.saleLineId)}`} name={`lines.${row.index}.quantity`} label={`${row.original.name} Quantity To Return`} hideLabel placeholder="Enter quantity to return" inputFormat="digits" maxLength={STORE_SALES_FIELD_LIMITS.quantityDigits} autoComplete="off" /> },
    { id: 'restock', header: 'Put Back In Stock', enableSorting: false, cell: ({ row }) => <FormCheckbox control={control} id={`chkReturnLineRestock${String(row.original.saleLineId)}`} name={`lines.${row.index}.restock`} label="Put Back In Stock" hint="Leave this off for a damaged item: it is refunded but does not go back into stock." /> },
  ], [control])
  //#endregion

  //#region Render
  return (
    <Form id="formNewReturn" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormSection id="sectionReturnItems" title="Items To Return" description="Enter the quantity to take back. Leave a quantity empty to keep the item with the customer.">
        <DataTable id="tblReturnItems" level="secondary" columns={columns} data={lines.fields} getRowId={(row) => String(row.saleLineId)} searchable={false} columnMenu={false} hidePrint initialPageSize={ALL_ROWS_PAGE_SIZE} emptyTitle="Nothing To Return" emptyDescription="Every item of this sale has already been returned." />
      </FormSection>
      <FormSection id="sectionReturnRefund" title="Refund">
        <FormGrid cols={2}>
          <FormSelect control={control} id="ddlReturnRefundMethod" name="refundMethod" label="Refund Method" required placeholder="Select refund method" options={STORE_REFUND_METHOD_OPTIONS} clearable={false} />
          <FormTextField control={control} id="txtReturnReason" name="reason" label="Reason" required autoFocus placeholder="Enter reason, for example Wrong Size" maxLength={STORE_SALES_FIELD_LIMITS.returnReason} autoComplete="off" />
          <FormSpan>
            <FormTextarea control={control} id="txtaReturnNotes" name="notes" label="Notes" placeholder="Enter notes" rows={2} maxLength={STORE_SALES_FIELD_LIMITS.returnNotes} />
          </FormSpan>
        </FormGrid>
      </FormSection>
      <FormRequiredNote id="txtReturnRequiredNote" />
      <FormActions>
        <Button startIcon={<Icon as={Save} />} id="btnSaveReturn" type="submit" variant="primary" loading={isSubmitting} disabled={lines.fields.length === 0}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelReturn" variant="outline" onClick={onCancel} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/**
 * The New Return tab (feature 121, the Admin and the Pastor by default): find the sale by its receipt number, choose the items and quantities to take back, give the reason and the
 * refund method, and save. The refund is recorded, not paid by a gateway; the user who saves is the one who approved it. A return that the server refuses (the return period has
 * passed, more than was sold) stays on the form with the API's message.
 */
export function NewReturnForm({ pageTitle, onReturned }: NewReturnFormProps) {
  //#region States
  const [receiptNumber, setReceiptNumber] = useState<string>()
  const sale = useSaleForReturn(receiptNumber === undefined ? undefined : { receiptNumber })
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting } } = useForm<{ receiptNumber: string }>({ resolver: zodResolver(storeReceiptLookupSchema), defaultValues: { receiptNumber: '' } })
  //#endregion

  //#region Handlers
  const onFind = (values: { receiptNumber: string }) => { setReceiptNumber(values.receiptNumber.trim()) }

  const onInvalid = (errors: FieldErrors<{ receiptNumber: string }>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }

  const clear = () => { setReceiptNumber(undefined); reset({ receiptNumber: '' }) }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Form id="formFindReturnSale" onSubmit={(e) => { void handleSubmit(onFind, onInvalid)(e) }}>
        <FormSection id="sectionReturnSale" title="Sale" description="Enter the receipt number printed on the customer's receipt.">
          <Row gap={3} wrap align="end">
            <FormTextField control={control} id="txtReturnReceiptNumber" name="receiptNumber" label="Receipt Number" required autoFocus placeholder="Enter receipt number" maxLength={STORE_SALES_FIELD_LIMITS.receiptNumber} autoComplete="off" />
            <FilterAction>
              <Button id="btnFindReturnSale" type="submit" variant="primary" startIcon={<Icon as={Search} />} loading={isSubmitting || sale.isFetching}>Find Sale</Button>
              <Show when={receiptNumber !== undefined}>
                <Button id="btnClearReturnSale" variant="outline" startIcon={<Icon as={X} />} onClick={clear}>Clear</Button>
              </Show>
            </FilterAction>
          </Row>
        </FormSection>
      </Form>
      <Show when={sale.isLoading}><PageSpinner /></Show>
      <Show when={sale.error}><Alert tone="danger" title={pageTitle}>{errorMessage(sale.error)}</Alert></Show>
      <Show when={sale.data}>
        {sale.data ? (
          <Stack gap={4}>
            <SecondaryCard>
              <Row gap={4} wrap>
                <Text id="txtReturnSaleReceipt" weight="semibold">{sale.data.header.receiptNumber}</Text>
                <Text id="txtReturnSaleDate">{formatDate(sale.data.header.saleDate)}</Text>
                <Text id="txtReturnSaleCustomer">{sale.data.header.memberName ?? sale.data.header.customerName ?? 'Walk-In Customer'}</Text>
                <Text id="txtReturnSaleTotal">{`Total: ${moneyText(sale.data.header.total, sale.data.header.currency)}`}</Text>
                <Text id="txtReturnSalePaid">{`Paid By ${sale.data.payments.map((payment) => STORE_PAYMENT_METHOD_LABEL[payment.method] ?? 'Other').join(', ')}`}</Text>
                <Badge tone={STORE_SALE_STATUS_VIEW[sale.data.header.status]?.tone ?? 'neutral'}>{STORE_SALE_STATUS_VIEW[sale.data.header.status]?.label ?? '-'}</Badge>
              </Row>
            </SecondaryCard>
            <Show when={!sale.data.header.canReturn}>
              <Alert tone="warning" title={pageTitle}>This Sale Cannot Be Returned. Its Return Period Has Passed Or Every Item Was Already Returned.</Alert>
            </Show>
            <Show when={sale.data.header.canReturn}>
              <ReturnLinesForm key={sale.data.header.saleId} sale={sale.data} pageTitle={pageTitle} onReturned={() => { clear(); onReturned() }} onCancel={clear} />
            </Show>
          </Stack>
        ) : null}
      </Show>
    </Stack>
  )
  //#endregion
}
