import { useEffect, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Send, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { FormSelect, FormTextarea, FormTextField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Stack, Text } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { usePortalRole } from '@app/hooks/usePortalRole'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useParishOptions, useProposeParish } from '../../hooks/useParishes'
import type { ParishPresenceOption, ParishProposalFormValues } from '../../types/Parish.types'
import { EMPTY_PROPOSAL, linkKindOptions, toParishOptions, toPresenceOptions, toProposalInput } from '../../utils/parishUtils'
import { PARISH_FIELD_LIMITS, parishProposalSchema } from '../../validators/Parish.validator'

export interface ProposeParishModalProps {
  /** The page title: the title of every toast (rule F-11). */
  pageTitle: string
  /** The dioceses of the scope. */
  presences: readonly ParishPresenceOption[]
  onClose: () => void
}

/**
 * The Propose Parish dialog: the diocese, the parish (searched on the server among the parishes of that diocese), the link (Serves In; Entrusted for a men's
 * congregation only), Started On and notes. The proposal is Pending until the diocese approves it (RC19). It closes after a successful proposal.
 */
export function ProposeParishModal({ pageTitle, presences, onClose }: ProposeParishModalProps) {
  //#region Hooks
  const role = usePortalRole()
  const propose = useProposeParish()
  //#endregion

  //#region States
  const [parishSearch, setParishSearch] = useState('')
  //#endregion

  //#region Form
  const { control, handleSubmit, setValue } = useForm<ParishProposalFormValues>({ resolver: zodResolver(parishProposalSchema), defaultValues: EMPTY_PROPOSAL })
  const presenceId = useWatch({ control, name: 'presenceId' })
  //#endregion

  //#region Functions
  const debouncedSearch = useDebounce(parishSearch, appConfig.searchDebounceMs)
  const parishes = useParishOptions(toPositiveInt(presenceId) ?? 0, debouncedSearch)
  //#endregion

  //#region Effects
  // A parish belongs to one diocese: a change of diocese clears the chosen parish and its search.
  useEffect(() => {
    setValue('parishId', '')
    setParishSearch('')
  }, [presenceId, setValue])
  //#endregion

  //#region Handlers
  const onValid = (values: ParishProposalFormValues) => {
    propose.mutate(toProposalInput(values), {
      onSuccess: (result) => { notify.result(pageTitle, result); onClose() },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const onInvalid = (errors: FieldErrors<ParishProposalFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgProposeParish"
      open
      onClose={onClose}
      title="Propose Parish"
      footer={(
        <>
          <Button id="btnSaveProposeParish" variant="primary" startIcon={<Icon as={Send} />} loading={propose.isPending} onClick={() => { void submit() }}>Propose</Button>
          <Button id="btnCancelProposeParish" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <Text id="txtProposeParishNote" tone="muted" size="sm">The proposal is sent to the diocese and stays Pending until the diocese approves it.</Text>
        <FormSelect id="ddlProposeParishDiocese" control={control} name="presenceId" label="Diocese" required placeholder="Select diocese" options={toPresenceOptions(presences)} />
        <FormSelect id="ddlProposeParish" control={control} name="parishId" label="Parish" required placeholder="Select parish" options={toParishOptions(parishes.data ?? [])} onSearch={setParishSearch} loading={parishes.isFetching} disabled={presenceId === ''} />
        <FormSelect id="ddlProposeParishLink" control={control} name="linkKind" label="Link" required placeholder="Select link" searchable={false} options={linkKindOptions(role.congregationType)} />
        <FormTextField id="dtpProposeParishStartedOn" control={control} name="startedOn" label="Started On" type="date" required placeholder="Select started on" />
        <FormTextarea id="txtaProposeParishNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" maxLength={PARISH_FIELD_LIMITS.notes} />
      </Stack>
    </Modal>
  )
  //#endregion
}
