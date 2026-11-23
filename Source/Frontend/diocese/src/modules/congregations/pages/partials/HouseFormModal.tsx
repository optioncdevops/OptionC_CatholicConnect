import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { FormCheckbox, FormGrid, FormSelect, FormTextarea, FormTextField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Stack } from '@app/components/layout'
import { Alert, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCongregationHouse, useCongregationHouseOptions, useCongregationParishOptions, useSaveCongregationHouse } from '../../hooks/useCongregationDetails'
import type { CongregationHouseDetail, CongregationHouseFormValues } from '../../types/Congregation.types'
import { EMPTY_HOUSE, toHouseFields, toHouseFormValues, toLookupOptions, toParishOptions, type CongregationKindConfig } from '../../utils/congregationUtils'
import { CONGREGATION_DETAIL_LIMITS, congregationHouseSchema } from '../../validators/Congregation.validator'

export interface HouseFormModalProps {
  kind: CongregationKindConfig
  presenceId: number
  /** The house to edit, or `undefined` to add one. */
  houseId?: number
  onClose: () => void
}

interface HouseFormProps extends HouseFormModalProps {
  existing?: CongregationHouseDetail
}

/** The fields of the dialog, once the edited house (if any) is read. */
function HouseForm({ kind, presenceId, houseId, existing, onClose }: HouseFormProps) {
  //#region States
  const [parishSearch, setParishSearch] = useState('')
  //#endregion

  //#region Hooks
  const debouncedSearch = useDebounce(parishSearch, appConfig.searchDebounceMs)
  const save = useSaveCongregationHouse(kind, presenceId, houseId)
  const options = useCongregationHouseOptions(kind, presenceId)
  const parishes = useCongregationParishOptions(kind, undefined, debouncedSearch)
  //#endregion

  //#region Form
  const { control, handleSubmit } = useForm<CongregationHouseFormValues>({ resolver: zodResolver(congregationHouseSchema), defaultValues: existing ? toHouseFormValues(existing) : EMPTY_HOUSE })
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const houseTypeOptions = toLookupOptions(options.data?.houseTypes ?? [])
  const parishOptions = toParishOptions(parishes.data ?? [])
  if (existing?.parishId && existing.parishName && !parishOptions.some((option) => option.value === String(existing.parishId))) {
    parishOptions.unshift({ value: String(existing.parishId), label: existing.parishName })
  }
  //#endregion

  //#region Handlers
  const onValid = (values: CongregationHouseFormValues) => {
    save.mutate(toHouseFields(values, existing), {
      onSuccess: (result) => { notify.result(kind.title, result); onClose() },
      onError: (e) => { notify.failure(kind.title, e) },
    })
  }

  const onInvalid = (errors: FieldErrors<CongregationHouseFormValues>) => {
    notify.error(kind.title, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id={`dlg${houseId === undefined ? 'Add' : 'Edit'}${kind.label}House`}
      open
      onClose={onClose}
      title={houseId === undefined ? 'Add House' : 'Edit House'}
      footer={(
        <>
          <Button id={`btnSave${kind.label}House`} variant="primary" startIcon={<Icon as={Save} />} loading={save.isPending} onClick={() => { void submit() }}>Save</Button>
          <Button id={`btnCancel${kind.label}House`} variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <FormGrid cols={2}>
          <FormTextField id="txtHouseName" control={control} name="name" label="House Name" required autoFocus placeholder="Enter house name" maxLength={CONGREGATION_DETAIL_LIMITS.houseName} />
          <FormSelect id="ddlHouseType" control={control} name="houseTypeId" label="House Type" required placeholder="Select house type" searchable={false} options={houseTypeOptions} loading={options.isFetching} />
          <FormSelect id="ddlHouseParish" control={control} name="parishId" label="Parish" placeholder="Select parish" clearable options={parishOptions} onSearch={setParishSearch} loading={parishes.isFetching} />
          <FormTextField id="dtpBishopConsentOn" control={control} name="bishopConsentOn" label="Bishop Consent On" type="date" placeholder="Select bishop consent on" max={today} />
          <FormTextField id="dtpEstablishedOn" control={control} name="establishedOn" label="Established On" type="date" placeholder="Select established on" max={today} />
          <FormTextField id="dtpClosedOn" control={control} name="closedOn" label="Closed On" type="date" placeholder="Select closed on" />
          <FormTextField id="txtHouseAddressLine1" control={control} name="addressLine1" label="Address Line 1" placeholder="Enter address line 1" maxLength={CONGREGATION_DETAIL_LIMITS.address} />
          <FormTextField id="txtHouseAddressLine2" control={control} name="addressLine2" label="Address Line 2" placeholder="Enter address line 2" maxLength={CONGREGATION_DETAIL_LIMITS.address} />
          <FormTextField id="txtHouseCity" control={control} name="city" label="City" placeholder="Enter city" maxLength={CONGREGATION_DETAIL_LIMITS.city} />
          <FormTextField id="txtHouseZipCode" control={control} name="zipCode" label="Zip Code" placeholder="Enter zip code" maxLength={CONGREGATION_DETAIL_LIMITS.zip} />
          <FormTextField id="txtHousePhone" control={control} name="phone" label="Phone" placeholder="Enter phone" maxLength={CONGREGATION_DETAIL_LIMITS.phone} />
          <FormTextField id="txtHouseEmail" control={control} name="email" label="Email" type="email" placeholder="Enter email" maxLength={CONGREGATION_DETAIL_LIMITS.email} />
        </FormGrid>
        <FormTextarea id="txtaHouseNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" maxLength={CONGREGATION_DETAIL_LIMITS.notes} />
        <FormCheckbox id="chkHouseActive" control={control} name="isActive" label="Active" />
      </Stack>
    </Modal>
  )
  //#endregion
}

/**
 * The Add House and Edit House dialog: name, type, the parish it lies in (searched on the server among the parishes of the diocese), the bishop's consent and the dates, address,
 * contact, notes and Active. It is mounted only while open; an edit reads the house first. It closes after a successful save and stays open on a refusal.
 */
export function HouseFormModal(props: HouseFormModalProps) {
  const existing = useCongregationHouse(props.kind, props.houseId)
  if (props.houseId === undefined) return <HouseForm {...props} />
  if (existing.isLoading) return <PageSpinner />
  if (existing.error || !existing.data) return <Alert tone="danger" title={props.kind.title}>{errorMessage(existing.error)}</Alert>
  return <HouseForm {...props} existing={existing.data} />
}
