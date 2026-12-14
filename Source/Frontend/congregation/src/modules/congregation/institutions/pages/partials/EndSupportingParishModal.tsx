import { zodResolver } from '@hookform/resolvers/zod'
import { CalendarCheck, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { FormRequiredNote, FormTextField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Stack, Text } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { toInputDate, todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useEndSupportingParish } from '../../hooks/useInstitutions'
import type { InstitutionParishEndFormValues, InstitutionParishLink } from '../../types/Institution.types'
import { institutionParishEndSchema } from '../../validators/Institution.validator'

export interface EndSupportingParishModalProps {
  link: InstitutionParishLink
  pageTitle: string
  onClose: () => void
}

/** The End Support dialog of a current supporting parish: the end date (not before the start). The link stays in the list as ended. */
export function EndSupportingParishModal({ link, pageTitle, onClose }: EndSupportingParishModalProps) {
  //#region Hooks
  const end = useEndSupportingParish()
  //#endregion

  //#region Form
  const startedOn = toInputDate(link.startedOn)
  const { control, handleSubmit } = useForm<InstitutionParishEndFormValues>({ resolver: zodResolver(institutionParishEndSchema(startedOn)), defaultValues: { endedOn: '' } })
  //#endregion

  //#region Handlers
  const onValid = (values: InstitutionParishEndFormValues) => {
    end.mutate({ id: link.id, endedOn: values.endedOn }, {
      onSuccess: (result) => { notify.result(pageTitle, result); onClose() },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const onInvalid = (errors: FieldErrors<InstitutionParishEndFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgEndSupportingParish"
      open
      onClose={onClose}
      title="End Support"
      footer={(
        <>
          <Button id="btnConfirmEndSupportingParish" variant="primary" startIcon={<Icon as={CalendarCheck} />} loading={end.isPending} onClick={() => { void submit() }}>Save</Button>
          <Button id="btnCancelEndSupportingParish" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <FormRequiredNote id="txtRequiredNote" />
        <Text id="txtEndSupportingParishName">{link.parishName}</Text>
        <FormTextField id="dtpSupportEndedOn" control={control} name="endedOn" label="Ended On" type="date" required autoFocus placeholder="Select ended on" min={startedOn} max={todayIsoDate()} />
      </Stack>
    </Modal>
  )
  //#endregion
}
