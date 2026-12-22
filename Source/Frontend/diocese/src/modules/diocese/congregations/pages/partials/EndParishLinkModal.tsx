import { zodResolver } from '@hookform/resolvers/zod'
import { CalendarCheck, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { FormTextField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Stack, Text } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { toInputDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useEndCongregationParish } from '../../hooks/useCongregationDetails'
import type { CongregationParishEndFormValues, CongregationParishLink } from '../../types/Congregation.types'
import type { CongregationKindConfig } from '../../utils/congregationUtils'
import { congregationParishEndSchema } from '../../validators/Congregation.validator'

export interface EndParishLinkModalProps {
  kind: CongregationKindConfig
  link: CongregationParishLink
  onClose: () => void
}

/** The End Link dialog of a current parish link: the end date (not before the start). The link stays in the list as ended; it closes after a successful save. */
export function EndParishLinkModal({ kind, link, onClose }: EndParishLinkModalProps) {
  //#region Hooks
  const end = useEndCongregationParish(kind)
  //#endregion

  //#region Form
  const startedOn = toInputDate(link.startedOn)
  const { control, handleSubmit } = useForm<CongregationParishEndFormValues>({ mode: 'onChange', resolver: zodResolver(congregationParishEndSchema(startedOn)), defaultValues: { endedOn: '' } })
  //#endregion

  //#region Handlers
  const onValid = (values: CongregationParishEndFormValues) => {
    end.mutate({ id: link.id, endedOn: values.endedOn }, {
      onSuccess: (result) => { notify.result(kind.title, result); onClose() },
      onError: (e) => { notify.failure(kind.title, e) },
    })
  }

  const onInvalid = (errors: FieldErrors<CongregationParishEndFormValues>) => {
    notify.error(kind.title, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id={`dlgEnd${kind.label}Parish`}
      open
      onClose={onClose}
      title="End Parish Link"
      footer={(
        <>
          <Button id={`btnConfirmEnd${kind.label}Parish`} variant="primary" startIcon={<Icon as={CalendarCheck} />} loading={end.isPending} onClick={() => { void submit() }}>Save</Button>
          <Button id={`btnCancelEnd${kind.label}Parish`} variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <Text id="txtEndParishName">{link.parishName}</Text>
        <FormTextField id="dtpLinkEndedOn" control={control} name="endedOn" label="Ended On" type="date" explainYearRange required autoFocus placeholder="Select ended on" min={startedOn} />
      </Stack>
    </Modal>
  )
  //#endregion
}
