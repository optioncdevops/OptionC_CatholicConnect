import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { FormSelect, FormTextarea, FormTextField, InputField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useCongregationParishOptions, useSaveCongregationParish } from '../../hooks/useCongregationDetails'
import type { CongregationParishFormValues, CongregationParishLink } from '../../types/Congregation.types'
import { EMPTY_PARISH_LINK, LINK_KIND_ENTRUSTED_VALUE, linkKindOptions, toParishFields, toParishFormValues, toParishOptions, type CongregationKindConfig } from '../../utils/congregationUtils'
import { CONGREGATION_DETAIL_LIMITS, congregationParishSchema } from '../../validators/Congregation.validator'

export interface ParishLinkModalProps {
  kind: CongregationKindConfig
  presenceId: number
  /** The link to edit, or `undefined` to add one. */
  link?: CongregationParishLink
  onClose: () => void
}

/**
 * The Add Parish and Edit Parish dialog: the parish (searched on the server among the parishes of the diocese the congregation is not yet linked with; read only on an edit), the
 * link (Entrusted on the Men menu only), the start date, the agreement end of an Entrusted link and notes. It closes after a successful save and stays open on a refusal.
 */
export function ParishLinkModal({ kind, presenceId, link, onClose }: ParishLinkModalProps) {
  //#region States
  const [search, setSearch] = useState('')
  //#endregion

  //#region Hooks
  const debouncedSearch = useDebounce(search, appConfig.searchDebounceMs)
  const save = useSaveCongregationParish(kind, presenceId, link?.id)
  const parishes = useCongregationParishOptions(kind, presenceId, debouncedSearch, link === undefined)
  //#endregion

  //#region Form
  const { control, handleSubmit } = useForm<CongregationParishFormValues>({ resolver: zodResolver(congregationParishSchema), defaultValues: link ? toParishFormValues(link) : EMPTY_PARISH_LINK })
  const linkKind = useWatch({ control, name: 'linkKind' })
  //#endregion

  //#region Functions
  const parishOptions = toParishOptions(parishes.data ?? [])
  //#endregion

  //#region Handlers
  const onValid = (values: CongregationParishFormValues) => {
    save.mutate({ parishId: toPositiveInt(values.parishId) ?? 0, fields: toParishFields(values) }, {
      onSuccess: (result) => { notify.result(kind.title, result); onClose() },
      onError: (e) => { notify.failure(kind.title, e) },
    })
  }

  const onInvalid = (errors: FieldErrors<CongregationParishFormValues>) => {
    notify.error(kind.title, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id={`dlg${link ? 'Edit' : 'Add'}${kind.label}Parish`}
      open
      onClose={onClose}
      title={link ? 'Edit Parish' : 'Add Parish'}
      footer={(
        <>
          <Button id={`btnSave${kind.label}Parish`} variant="primary" startIcon={<Icon as={Save} />} loading={save.isPending} onClick={() => { void submit() }}>Save</Button>
          <Button id={`btnCancel${kind.label}Parish`} variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        {link ? (
          <InputField id="txtLinkParish" label="Parish" value={link.parishName} readOnly disabled />
        ) : (
          <FormSelect id="ddlLinkParish" control={control} name="parishId" label="Parish" required placeholder="Select parish" options={parishOptions} onSearch={setSearch} loading={parishes.isFetching} />
        )}
        <FormSelect id="ddlLinkKind" control={control} name="linkKind" label="Link" required placeholder="Select link" searchable={false} options={linkKindOptions(kind)} />
        <FormTextField id="dtpLinkStartedOn" control={control} name="startedOn" label="Started On" type="date" required placeholder="Select started on" />
        <Show when={linkKind === LINK_KIND_ENTRUSTED_VALUE}>
          <FormTextField id="dtpLinkAgreementValidTo" control={control} name="agreementValidTo" label="Agreement Valid To" type="date" placeholder="Select agreement valid to" />
        </Show>
        <FormTextarea id="txtaLinkNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" maxLength={CONGREGATION_DETAIL_LIMITS.notes} />
      </Stack>
    </Modal>
  )
  //#endregion
}
