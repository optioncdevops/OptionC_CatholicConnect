import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRadioGroup, FormRequiredNote, FormSection, FormSpan, FormTextField, FormSelect } from '@app/components/form'
import { Show } from '@app/components/layout'
import { Button, ConfirmDialog, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useUnsavedChangesGuard } from '@modules/event-context'
import { useCreateDiscount, useUpdateDiscount } from '../../hooks/useDiscounts'
import type { Discount, DiscountFormValues, DiscountTicket } from '../../types/Discount.types'
import { APPLIES_TO_CHOICES, OFFER_TYPES, discountListPath, emptyDiscount, toChoiceOptions, toDiscountTicketOptions, toFormValues, toInput } from '../../utils/discountUtils'
import { DISCOUNT_CODES, DISCOUNT_FIELD_LIMITS, discountSchema } from '../../validators/Discount.validator'

export interface DiscountFormProps {
  eventId: number
  /** The discount to edit; undefined for an add. */
  discount?: Discount
  /** The tickets of the event; only the paid ones are choices. */
  tickets: DiscountTicket[]
  /** False for a Read Only role, a Completed event or a switched-off module: every field is read only and there is no Save. */
  canChange: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
}

/**
 * The discount form, one for an add and an edit: the ticket, the code, the offer type with its own fields (buy and get quantities, or the value and
 * the tickets it applies to), the validity window and the usage limit. A saved discount returns to the list. The API checks every rule again (a
 * free ticket, a reduction not below the price, numbers above the ticket quantity, a code already used, a ticket number with another discount).
 */
export function DiscountForm({ eventId, discount, tickets, canChange, pageTitle }: DiscountFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const create = useCreateDiscount()
  const update = useUpdateDiscount()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  // With one paid ticket the discount belongs to it and the Ticket dropdown is not shown; an edit keeps the ticket of the saved discount.
  const ticketOptions = toDiscountTicketOptions(tickets)
  const showTicket = discount === undefined && ticketOptions.length !== 1
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<DiscountFormValues>({
    resolver: zodResolver(discountSchema),
    defaultValues: discount ? toFormValues(discount) : { ...emptyDiscount(), ticketId: ticketOptions.length === 1 ? (ticketOptions[0]?.value ?? '') : '' },
  })
  const offerType = useWatch({ control, name: 'offerType' })
  const appliesTo = useWatch({ control, name: 'appliesTo' })
  const limitType = useWatch({ control, name: 'limitType' })
  const [validFrom, validTo] = useWatch({ control, name: ['validFrom', 'validTo'] })
  const isBuyGet = offerType === DISCOUNT_CODES.buyGetFree
  const isPercentage = offerType === DISCOUNT_CODES.percentage
  const hasNumbers = !isBuyGet && (appliesTo === DISCOUNT_CODES.specificTickets || appliesTo === DISCOUNT_CODES.ticketRange)
  //#endregion

  //#region Functions
  const offerOptions = useMemo(() => toChoiceOptions(OFFER_TYPES).map((option) => ({ ...option, disabled: !canChange })), [canChange])
  const appliesToOptions = useMemo(() => toChoiceOptions(APPLIES_TO_CHOICES).map((option) => ({ ...option, disabled: !canChange })), [canChange])
  const limitOptions = useMemo(() => [{ value: 'none', label: 'No Limit', disabled: !canChange }, { value: 'limit', label: 'Limit', disabled: !canChange }], [canChange])
  const goToList = () => { void navigate(discountListPath(eventId)) }
  const guard = useUnsavedChangesGuard(isDirty, goToList)
  //#endregion

  //#region Handlers
  const onValid = async (values: DiscountFormValues) => {
    setFormError(undefined)
    try {
      if (discount) notify.result(pageTitle, await update.mutateAsync({ eventId, id: discount.id, input: toInput(values) }))
      else notify.result(pageTitle, await create.mutateAsync({ eventId, input: toInput(values) }))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<DiscountFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formDiscount" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtDiscountRequiredNote" />
      <FormSection id="sectionDiscount" title="Discount">
        <FormGrid>
          <Show when={showTicket}>
            <FormSelect control={control} id="ddlDiscountTicket" name="ticketId" label="Ticket" required placeholder="Select ticket" options={ticketOptions} disabled={!canChange || discount !== undefined} clearable={false} />
          </Show>
          <FormTextField control={control} id="txtDiscountCode" name="code" label="Discount Code" required autoFocus placeholder="Enter discount code" inputFormat="alphanumeric" maxLength={DISCOUNT_FIELD_LIMITS.code} disabled={!canChange} />
        </FormGrid>
      </FormSection>

      <FormSection id="sectionDiscountOffer" title="Discount">
        <FormGrid>
          <FormRadioGroup control={control} id="rdoDiscountOfferType" name="offerType" legend="Discount Type" required inline options={offerOptions} />
          <Show when={isBuyGet}>
            <FormTextField
              control={control}
              id="txtDiscountBuyQuantity"
              name="buyQuantity"
              label="Quantity To Buy"
              type="number"
              required
              placeholder="Enter quantity to buy"
              min={DISCOUNT_FIELD_LIMITS.quantityMin}
              max={DISCOUNT_FIELD_LIMITS.quantityMax}
              step={DISCOUNT_FIELD_LIMITS.quantityStep}
              disabled={!canChange}
            />
            <FormTextField
              control={control}
              id="txtDiscountGetQuantity"
              name="getQuantity"
              label="Quantity To Get Free"
              type="number"
              required
              placeholder="Enter quantity to get free"
              min={DISCOUNT_FIELD_LIMITS.quantityMin}
              max={DISCOUNT_FIELD_LIMITS.quantityMax}
              step={DISCOUNT_FIELD_LIMITS.quantityStep}
              disabled={!canChange}
            />
          </Show>
          <Show when={!isBuyGet}>
            <FormTextField
              control={control}
              id="txtDiscountValue"
              name="value"
              label={isPercentage ? 'Discount Percentage' : 'Discount Value'}
              type="number"
              required
              placeholder={isPercentage ? 'Enter discount percentage' : 'Enter discount value'}
              min={isPercentage ? DISCOUNT_FIELD_LIMITS.percentageMin : DISCOUNT_FIELD_LIMITS.reductionMin}
              max={isPercentage ? DISCOUNT_FIELD_LIMITS.percentageMax : DISCOUNT_FIELD_LIMITS.reductionMax}
              step={isPercentage ? DISCOUNT_FIELD_LIMITS.percentageStep : DISCOUNT_FIELD_LIMITS.reductionStep}
              disabled={!canChange}
            />
            <FormRadioGroup control={control} id="rdoDiscountAppliesTo" name="appliesTo" legend="Applies To" required inline options={appliesToOptions} />
            <Show when={hasNumbers}>
              <FormSpan>
                <FormTextField
                  control={control}
                  id="txtDiscountTicketNumbers"
                  name="ticketNumbers"
                  label={appliesTo === DISCOUNT_CODES.ticketRange ? 'Ticket Range' : 'Ticket Numbers'}
                  required
                  placeholder={appliesTo === DISCOUNT_CODES.ticketRange ? 'Enter ticket range, like 1-10' : 'Enter ticket numbers, like 1,2,5'}
                  maxLength={DISCOUNT_FIELD_LIMITS.ticketNumbers}
                  disabled={!canChange}
                />
              </FormSpan>
            </Show>
          </Show>
        </FormGrid>
      </FormSection>

      <FormSection id="sectionDiscountValidity" title="Validity">
        <FormGrid cols={3}>
          <FormTextField control={control} id="dtpDiscountValidFrom" name="validFrom" label="Valid From" type="date" placeholder="Select valid from" max={validTo !== '' ? validTo : undefined} disabled={!canChange} />
          <FormTextField control={control} id="dtpDiscountValidTo" name="validTo" label="Valid To" type="date" placeholder="Select valid to" min={validFrom !== '' ? validFrom : undefined} disabled={!canChange} />
          <FormRadioGroup control={control} id="rdoDiscountLimitType" name="limitType" legend="Usage Limit" inline options={limitOptions} />
          <Show when={limitType === 'limit'}>
            <FormTextField
              control={control}
              id="txtDiscountUsageLimit"
              name="usageLimit"
              label="Number Of Orders"
              type="number"
              required
              placeholder="Enter number of orders"
              min={DISCOUNT_FIELD_LIMITS.usageLimitMin}
              max={DISCOUNT_FIELD_LIMITS.usageLimitMax}
              step={DISCOUNT_FIELD_LIMITS.usageLimitStep}
              disabled={!canChange}
            />
          </Show>
        </FormGrid>
      </FormSection>

      <FormActions>
        <Show when={canChange}>
          <Button startIcon={<Icon as={Save} />} id="btnSaveDiscount" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        </Show>
        <Button startIcon={<Icon as={X} />} id="btnCancelDiscount" variant="outline" onClick={guard.requestLeave} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
      <ConfirmDialog id="dlgDiscardDiscount" {...guard.dialogProps} />
    </Form>
  )
  //#endregion
}
