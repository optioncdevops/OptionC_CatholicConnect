import { useState } from 'react'
import { Save, Trash2 } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormTextField } from '@app/components/formControls'
import { Row, Stack, Text } from '@app/components/layout'
import { Badge, Button, Icon, SecondaryCard } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { intToText, toPositiveInt } from '@app/utilities/valueConvert'
import { useSaveCartLine } from '../../hooks/useStoreOrders'
import type { StoreCartLine, StoreCartQuantityFormValues } from '../../types/StoreOrders.types'
import { moneyText } from '../../utils/storeSalesUtils'
import { STORE_CART_PROBLEM, STORE_ORDER_FIELD_LIMITS, storeCartQuantitySchema } from '../../validators/StoreOrders.validator'

export interface CartLineCardProps {
  line: StoreCartLine
  currency: string | null
  pageTitle: string
}

/** One line of the cart: the item, its price and what is available, a quantity box with Update Quantity and Remove Item. A line that cannot be ordered, or has more than is available, is flagged. */
export function CartLineCard({ line, currency, pageTitle }: CartLineCardProps) {
  //#region Hooks
  const saveLine = useSaveCartLine()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<StoreCartQuantityFormValues>({ resolver: zodResolver(storeCartQuantitySchema), values: { quantity: intToText(line.quantity) } })
  //#endregion

  //#region Handlers
  const onValid = async (values: StoreCartQuantityFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await saveLine.mutateAsync({ itemId: line.itemId, quantity: toPositiveInt(values.quantity) ?? 0 }))
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StoreCartQuantityFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }

  const remove = async () => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await saveLine.mutateAsync({ itemId: line.itemId, quantity: 0 }))
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }
  //#endregion

  //#region Render
  return (
    <SecondaryCard id={`cardCartLine${String(line.itemId)}`}>
      <Form id={`formCartLine${String(line.itemId)}`} onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
        <Row gap={4} wrap justify="between">
          <Stack gap={1}>
            <Text id={`txtCartLineName${String(line.itemId)}`} weight="semibold">{line.itemName}</Text>
            <Text id={`txtCartLinePrice${String(line.itemId)}`} tone="muted">{`${line.itemCode ? `${line.itemCode} - ` : ''}${moneyText(line.unitPrice, currency)} Each, ${String(line.available)} Available`}</Text>
            {line.problem === STORE_CART_PROBLEM.notOrderable ? <Badge tone="danger">This Item Can No Longer Be Ordered. Remove It To Place The Order.</Badge> : null}
            {line.problem === STORE_CART_PROBLEM.notEnough ? <Badge tone="warning">Not Enough Available. Lower The Quantity To Place The Order.</Badge> : null}
          </Stack>
          <Row gap={3} wrap>
            <FormTextField control={control} id={`txtCartLineQuantity${String(line.itemId)}`} name="quantity" label="Quantity" required placeholder="Enter quantity" inputFormat="digits" maxLength={STORE_ORDER_FIELD_LIMITS.quantityDigits} autoComplete="off" />
            <Text id={`txtCartLineTotal${String(line.itemId)}`} weight="semibold">{moneyText(line.lineSubtotal, currency)}</Text>
            <Button id={`btnUpdateCartLine${String(line.itemId)}`} type="submit" size="sm" variant="outline" startIcon={<Icon as={Save} />} loading={isSubmitting}>Update Quantity</Button>
            <Button id={`btnRemoveCartLine${String(line.itemId)}`} size="sm" variant="danger" startIcon={<Icon as={Trash2} />} disabled={isSubmitting} onClick={() => { void remove() }}>Remove Item</Button>
          </Row>
        </Row>
      </Form>
    </SecondaryCard>
  )
  //#endregion
}
