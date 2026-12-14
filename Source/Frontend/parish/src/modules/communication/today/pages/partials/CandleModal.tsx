import { useState } from 'react'
import { Flame, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormTextarea } from '@app/components/formControls'
import { Text } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useLightCandle } from '../../hooks/useToday'
import type { CandleFormValues } from '../../types/Today.types'
import { TODAY_TEXT, emptyCandleFormValues, toCandleInput } from '../../utils/todayUtils'
import { TODAY_FIELD_LIMITS, candleSchema } from '../../validators/Today.validator'

interface CandleModalProps {
  pageTitle: string
  onClose: () => void
}

/** The Light A Candle dialog: a private intention (optional) and the note about the 24 hours. A refused save (a candle already burns) stays in the dialog. */
export function CandleModal({ pageTitle, onClose }: CandleModalProps) {
  //#region Hooks
  const light = useLightCandle()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<CandleFormValues>({ resolver: zodResolver(candleSchema), defaultValues: emptyCandleFormValues() })
  //#endregion

  //#region Handlers
  const handleValid = async (v: CandleFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await light.mutateAsync(toCandleInput(v)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<CandleFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgLightCandle" open onClose={onClose} title="Light A Candle" size="md">
      <Form id="formLightCandle" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} submitting={isSubmitting}>
        <FormTextarea control={control} id="txtaCandleIntention" name="intention" label="Your Intention (Private)" rows={3} placeholder="Enter your intention" maxLength={TODAY_FIELD_LIMITS.intention} showCount/>
        <Text size="xs" tone="muted">{TODAY_TEXT.candleNote}</Text>
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Flame} />} id="btnSaveCandle" type="submit" variant="primary" loading={isSubmitting}>Light Candle</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelCandle" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}
