import { useMemo, useState } from 'react'
import { Plus, Save, Trash2, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useFieldArray, useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea, Select } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Button, Icon, IconButton, SecondaryCard } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import { useSaleItems, useSaleMembers, useSaleOptions, useSaveSale } from '../../hooks/useStoreSales'
import type { StoreSaleFormValues } from '../../types/StoreSales.types'
import { newSubmissionKey } from '../../utils/storeInventoryUtils'
import {
  STORE_DISCOUNT_TYPE_OPTIONS, STORE_PAYMENT_METHOD_OPTIONS, balanceDue, calculateSale, changeDue, emptySale, emptySalePayment, moneyText, paymentsTotal, saleItemOptionLabel, saleLineFromOption, toSaleInput,
} from '../../utils/storeSalesUtils'
import { STORE_SALES_FIELD_LIMITS, STORE_DISCOUNT_TYPE, storeSaleSchema } from '../../validators/StoreSales.validator'

export interface NewSaleFormProps {
  pageTitle: string
  /** Called with the id of the sale that was just recorded, so the receipt can open. */
  onSold: (saleId: number) => void
}

/** The attempt to record a sale: the body it was sent with and the key it carried, so a retry of the same body carries the same key and a changed body gets a new one. */
interface SaleAttempt {
  fingerprint: string
  key: string
}

/**
 * The New Sale tab (feature 120): a walk-in customer or a member, the items (searched on the server; the price is the item's current price), one discount (percent or amount; a role
 * other than the Admin and the Pastor is held to the limit of the Sales Settings), the tax of the store, and one or more payments (Cash, Card, Check, Other) with the change for cash.
 * The figures on the screen are a preview; the receipt shows the server's. A retry of the same sale carries the same key, so it cannot be recorded twice.
 */
export function NewSaleForm({ pageTitle, onSold }: NewSaleFormProps) {
  //#region Hooks
  const options = useSaleOptions()
  const saveSale = useSaveSale()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [attempt, setAttempt] = useState<SaleAttempt>()
  const [itemSearchText, setItemSearchText] = useState('')
  const [memberSearchText, setMemberSearchText] = useState('')
  const itemSearch = useDebounce(itemSearchText, appConfig.searchDebounceMs)
  const memberSearch = useDebounce(memberSearchText, appConfig.searchDebounceMs)
  const items = useSaleItems({ search: emptyToUndefined(itemSearch) })
  const members = useSaleMembers({ search: emptyToUndefined(memberSearch) })
  const taxRate = options.data?.taxRate ?? 0
  const currency = options.data?.currency ?? null
  //#endregion

  //#region Form
  const schema = useMemo(
    () => storeSaleSchema({ canDiscountAny: options.data?.canDiscountAny ?? false, maxDiscountPercent: options.data?.maxDiscountPercent ?? 0, totals: (v) => calculateSale(v, taxRate) }),
    [options.data?.canDiscountAny, options.data?.maxDiscountPercent, taxRate],
  )
  const { control, handleSubmit, reset, setValue, formState: { isSubmitting } } = useForm<StoreSaleFormValues>({ resolver: zodResolver(schema), defaultValues: emptySale() })
  const lines = useFieldArray({ control, name: 'lines' })
  const payments = useFieldArray({ control, name: 'payments' })
  const watchedLines = useWatch({ control, name: 'lines' })
  const watchedPayments = useWatch({ control, name: 'payments' })
  const discountType = useWatch({ control, name: 'discountType' })
  const discountValue = useWatch({ control, name: 'discountValue' })
  const memberId = useWatch({ control, name: 'memberId' })
  const totals = calculateSale({ lines: watchedLines, discountType, discountValue }, taxRate)
  const paid = paymentsTotal(watchedPayments)
  //#endregion

  //#region Handlers
  const addItem = (value: string | null) => {
    const option = items.data?.find((candidate) => candidate.itemId === toPositiveInt(value))
    if (!option) return
    const existing = watchedLines.findIndex((line) => line.itemId === option.itemId)
    if (existing >= 0) setValue(`lines.${existing}.quantity`, String((toPositiveInt(watchedLines[existing]?.quantity) ?? 0) + 1), { shouldDirty: true })
    else lines.append(saleLineFromOption(option))
  }

  const payBalance = () => {
    const last = watchedPayments.length - 1
    const amount = balanceDue(paymentsTotal(watchedPayments.slice(0, last)), totals.total)
    setValue(`payments.${last}.amount`, amount > 0 ? String(amount) : '', { shouldDirty: true })
  }

  const onValid = async (values: StoreSaleFormValues) => {
    setFormError(undefined)
    const fingerprint = JSON.stringify(toSaleInput(values, ''))
    const key = attempt?.fingerprint === fingerprint ? attempt.key : newSubmissionKey()
    setAttempt({ fingerprint, key })
    try {
      const result = await saveSale.mutateAsync(toSaleInput(values, key))
      notify.result(pageTitle, result)
      setAttempt(undefined)
      reset(emptySale())
      if (result.data.saleId !== null) onSold(result.data.saleId)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StoreSaleFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }

  const cancel = () => { setFormError(undefined); setAttempt(undefined); reset(emptySale()) }
  //#endregion

  //#region Render
  return (
    <Form id="formNewSale" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError ?? (options.error ? errorMessage(options.error) : undefined)} errorTitle={pageTitle}>
      <FormSection id="sectionSaleCustomer" title="Customer" description="Leave both empty for a walk-in customer, or choose a member.">
        <FormGrid cols={2}>
          <FormTextField control={control} id="txtSaleCustomerName" name="customerName" label="Customer Name" autoFocus placeholder="Enter customer name" maxLength={STORE_SALES_FIELD_LIMITS.customerName} autoComplete="off" disabled={memberId !== ''} />
          <FormSelect control={control} id="ddlSaleMember" name="memberId" label="Member" placeholder="Search member by name, phone or email" options={(members.data ?? []).map((member) => ({ value: String(member.memberId), label: member.fullName }))} onSearch={setMemberSearchText} />
        </FormGrid>
      </FormSection>

      <FormSection id="sectionSaleItems" title="Items" description="Search the item by name or code. The price is the current price of the item.">
        <Stack gap={4}>
          <Select id="ddlSaleAddItem" label="Add Item" placeholder="Search item by name or code" value="" onChange={addItem} onSearch={setItemSearchText} options={(items.data ?? []).map((option) => ({ value: String(option.itemId), label: saleItemOptionLabel(option, currency) }))} />
          <Show when={lines.fields.length === 0}>
            <Text id="txtSaleNoItems" tone="muted">No items added yet. Search for an item above.</Text>
          </Show>
          {lines.fields.map((field, index) => {
            const line = watchedLines[index]
            return (
              <SecondaryCard key={field.id}>
                <Row gap={4} wrap justify="between">
                  <Stack gap={1}>
                    <Text id={`txtSaleLineName${String(field.itemId)}`} weight="semibold">{field.name}</Text>
                    <Text id={`txtSaleLinePrice${String(field.itemId)}`} tone="muted">{`${field.code ? `${field.code} - ` : ''}${moneyText(field.price, currency)} Each, ${String(field.available)} In Stock`}</Text>
                  </Stack>
                  <Row gap={3} wrap>
                    <FormTextField control={control} id={`txtSaleLineQuantity${String(field.itemId)}`} name={`lines.${index}.quantity`} label="Quantity" required placeholder="Enter quantity" inputFormat="digits" maxLength={STORE_SALES_FIELD_LIMITS.quantityDigits} autoComplete="off" />
                    <Text id={`txtSaleLineTotal${String(field.itemId)}`} weight="semibold">{moneyText((line ? field.price * (toPositiveInt(line.quantity) ?? 0) : 0), currency)}</Text>
                    <IconButton id={`ibtnRemoveSaleLine${String(field.itemId)}`} label="Remove Item" icon={<Icon as={Trash2} />} tone="danger" onClick={() => { lines.remove(index) }} />
                  </Row>
                </Row>
              </SecondaryCard>
            )
          })}
        </Stack>
      </FormSection>

      <FormSection id="sectionSaleDiscount" title="Discount" description={options.data?.canDiscountAny ? 'Your role may give any discount.' : `Your role may give a discount of up to ${String(options.data?.maxDiscountPercent ?? 0)} percent of the subtotal.`}>
        <FormGrid cols={2}>
          <FormSelect control={control} id="ddlSaleDiscountType" name="discountType" label="Discount Type" placeholder="Select discount type" options={STORE_DISCOUNT_TYPE_OPTIONS} />
          <FormTextField control={control} id="txtSaleDiscountValue" name="discountValue" label={discountType === String(STORE_DISCOUNT_TYPE.percent) ? 'Discount Percent' : 'Discount Amount'} placeholder="Enter discount value" inputMode="decimal" maxLength={STORE_SALES_FIELD_LIMITS.amountText} autoComplete="off" disabled={discountType === ''} />
        </FormGrid>
      </FormSection>

      <FormSection id="sectionSalePayments" title="Payments" description="Record how the customer paid. Never enter a card number: a reference is a check number or an approval code.">
        <Stack gap={4}>
          {payments.fields.map((field, index) => (
            <SecondaryCard key={field.id}>
              <FormGrid cols={3}>
                <FormSelect control={control} id={`ddlSalePaymentMethod${index}`} name={`payments.${index}.method`} label="Payment Method" required placeholder="Select payment method" options={STORE_PAYMENT_METHOD_OPTIONS} clearable={false} />
                <FormTextField control={control} id={`txtSalePaymentAmount${index}`} name={`payments.${index}.amount`} label="Amount Paid" required placeholder="Enter amount paid" inputMode="decimal" maxLength={STORE_SALES_FIELD_LIMITS.amountText} autoComplete="off" />
                <FormTextField control={control} id={`txtSalePaymentReference${index}`} name={`payments.${index}.reference`} label="Reference" placeholder="Enter check number or approval code" maxLength={STORE_SALES_FIELD_LIMITS.paymentReference} autoComplete="off" />
              </FormGrid>
              <Show when={payments.fields.length > 1}>
                <Row gap={2} justify="end">
                  <Button id={`btnRemoveSalePayment${index}`} size="sm" variant="outline" startIcon={<Icon as={Trash2} />} onClick={() => { payments.remove(index) }}>Remove Payment</Button>
                </Row>
              </Show>
            </SecondaryCard>
          ))}
          <Row gap={2} wrap>
            <Button id="btnAddSalePayment" size="sm" variant="outline" startIcon={<Icon as={Plus} />} onClick={() => { payments.append(emptySalePayment()) }}>Add Payment</Button>
            <Button id="btnPaySaleBalance" size="sm" variant="outline" disabled={watchedLines.length === 0} onClick={payBalance}>Pay The Balance</Button>
          </Row>
        </Stack>
      </FormSection>

      <FormSection id="sectionSaleSummary" title="Summary" description="A preview. The receipt shows the figures the server works out.">
        <FormGrid cols={2}>
          <Stack gap={1}>
            <Text id="txtSaleSubtotal">{`Subtotal: ${moneyText(totals.subtotal, currency)}`}</Text>
            <Text id="txtSaleDiscount">{`Discount: ${moneyText(totals.discount, currency)}`}</Text>
            <Text id="txtSaleTax">{`Tax (${String(taxRate)} Percent): ${moneyText(totals.tax, currency)}`}</Text>
            <Text id="txtSaleTotal" size="lg" weight="bold">{`Total: ${moneyText(totals.total, currency)}`}</Text>
          </Stack>
          <Stack gap={1}>
            <Text id="txtSalePaid">{`Paid: ${moneyText(paid, currency)}`}</Text>
            <Text id="txtSaleBalance" tone={balanceDue(paid, totals.total) > 0 ? 'danger' : 'default'}>{`Balance Due: ${moneyText(balanceDue(paid, totals.total), currency)}`}</Text>
            <Text id="txtSaleChange" weight="semibold">{`Change Due: ${moneyText(changeDue(paid, totals.total), currency)}`}</Text>
          </Stack>
          <FormSpan>
            <FormTextarea control={control} id="txtaSaleNotes" name="notes" label="Notes" placeholder="Enter notes" rows={2} maxLength={STORE_SALES_FIELD_LIMITS.saleNotes} />
          </FormSpan>
        </FormGrid>
      </FormSection>
      <FormRequiredNote id="txtSaleRequiredNote" />
      <FormActions>
        <Button startIcon={<Icon as={Save} />} id="btnCompleteSale" type="submit" variant="primary" loading={isSubmitting}>Complete Sale</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelSale" variant="outline" onClick={cancel} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}
