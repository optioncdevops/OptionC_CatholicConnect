import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { FormCheckbox, FormGrid, FormSelect, FormTextarea, FormTextField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useHouse, useHouseOptions, useSaveHouse } from '../../hooks/useHouses'
import type { HouseDetail, HouseFormValues, HousePresenceOption } from '../../types/House.types'
import { EMPTY_HOUSE, toHouseFields, toHouseFormValues, toLookupOptions, toParishOptions, toPresenceOptions } from '../../utils/houseUtils'
import { HOUSE_FIELD_LIMITS, houseSchema } from '../../validators/House.validator'

export interface HouseFormModalProps {
  /** The page title: the title of every toast (rule F-11). */
  pageTitle: string
  /** The house to edit, or `undefined` to add one. */
  houseId?: number
  /** The dioceses of the scope (the Diocese select of a new house). */
  presences: readonly HousePresenceOption[]
  onClose: () => void
}

interface HouseFormProps extends HouseFormModalProps {
  existing?: HouseDetail
}

/** The fields of the dialog, once the edited house (if any) is read. */
function HouseForm({ pageTitle, houseId, presences, existing, onClose }: HouseFormProps) {
  //#region States
  const [parishSearch, setParishSearch] = useState('')
  //#endregion

  //#region Form
  const isNew = houseId === undefined
  const { control, handleSubmit } = useForm<HouseFormValues>({ resolver: zodResolver(houseSchema(isNew)), defaultValues: existing ? toHouseFormValues(existing) : EMPTY_HOUSE })
  const presenceId = useWatch({ control, name: 'presenceId' })
  //#endregion

  //#region Hooks
  const debouncedSearch = useDebounce(parishSearch, appConfig.searchDebounceMs)
  const save = useSaveHouse(houseId)
  const options = useHouseOptions(toPositiveInt(presenceId), debouncedSearch)
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const parishOptions = toParishOptions(options.data?.parishes ?? [])
  if (existing?.parishId && existing.parishName && !parishOptions.some((option) => option.value === String(existing.parishId))) {
    parishOptions.unshift({ value: String(existing.parishId), label: existing.parishName })
  }
  //#endregion

  //#region Handlers
  const onValid = (values: HouseFormValues) => {
    save.mutate({ presenceId: toPositiveInt(values.presenceId) ?? 0, fields: toHouseFields(values, existing) }, {
      onSuccess: (result) => { notify.result(pageTitle, result); onClose() },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const onInvalid = (errors: FieldErrors<HouseFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id={`dlg${isNew ? 'Add' : 'Edit'}House`}
      open
      onClose={onClose}
      title={isNew ? 'Add House' : 'Edit House'}
      size="lg"
      footer={(
        <>
          <Button id="btnSaveHouse" variant="primary" startIcon={<Icon as={Save} />} loading={save.isPending} onClick={() => { void submit() }}>Save</Button>
          <Button id="btnCancelHouse" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <FormGrid cols={2}>
          <Show when={isNew}>
            <FormSelect id="ddlHouseDiocese" control={control} name="presenceId" label="Diocese" required placeholder="Select diocese" options={toPresenceOptions(presences)} />
          </Show>
          <FormTextField id="txtHouseName" control={control} name="name" label="House Name" required autoFocus placeholder="Enter house name" maxLength={HOUSE_FIELD_LIMITS.houseName} />
          <FormSelect id="ddlHouseType" control={control} name="houseTypeId" label="House Type" required placeholder="Select house type" searchable={false} options={toLookupOptions(options.data?.houseTypes ?? [])} loading={options.isFetching} />
          <FormSelect id="ddlHouseParish" control={control} name="parishId" label="Parish" placeholder="Select parish" clearable options={parishOptions} onSearch={setParishSearch} loading={options.isFetching} disabled={presenceId === ''} />
          <FormTextField id="dtpBishopConsentOn" control={control} name="bishopConsentOn" label="Bishop Consent On" type="date" placeholder="Select bishop consent on" max={today} />
          <FormTextField id="dtpEstablishedOn" control={control} name="establishedOn" label="Established On" type="date" placeholder="Select established on" max={today} />
          <FormTextField id="dtpClosedOn" control={control} name="closedOn" label="Closed On" type="date" placeholder="Select closed on" />
          <FormTextField id="txtHouseAddressLine1" control={control} name="addressLine1" label="Address Line 1" placeholder="Enter address line 1" maxLength={HOUSE_FIELD_LIMITS.address} />
          <FormTextField id="txtHouseAddressLine2" control={control} name="addressLine2" label="Address Line 2" placeholder="Enter address line 2" maxLength={HOUSE_FIELD_LIMITS.address} />
          <FormTextField id="txtHouseCity" control={control} name="city" label="City" placeholder="Enter city" maxLength={HOUSE_FIELD_LIMITS.city} />
          <FormTextField id="txtHouseZipCode" control={control} name="zipCode" label="Zip Code" placeholder="Enter zip code" maxLength={HOUSE_FIELD_LIMITS.zip} />
          <FormTextField id="txtHousePhone" control={control} name="phone" label="Phone" placeholder="Enter phone" maxLength={HOUSE_FIELD_LIMITS.phone} />
          <FormTextField id="txtHouseEmail" control={control} name="email" label="Email" type="email" placeholder="Enter email" maxLength={HOUSE_FIELD_LIMITS.email} />
        </FormGrid>
        <FormTextarea id="txtaHouseNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" maxLength={HOUSE_FIELD_LIMITS.notes} />
        <FormCheckbox id="chkHouseActive" control={control} name="isActive" label="Active" />
      </Stack>
    </Modal>
  )
  //#endregion
}

/**
 * The Add House and Edit House dialog: the diocese (a new house only), name, type, the parish it lies in (searched on the server among the parishes of the
 * presence's diocese), the bishop's consent and the dates, address, contact, notes and Active. An edit reads the house first. It closes after a successful save.
 */
export function HouseFormModal(props: HouseFormModalProps) {
  const existing = useHouse(props.houseId)
  if (props.houseId === undefined) return <HouseForm {...props} />
  if (existing.isLoading) return <PageSpinner />
  if (existing.error || !existing.data) return <Alert tone="danger" title={props.pageTitle}>{errorMessage(existing.error)}</Alert>
  return <HouseForm {...props} existing={existing.data} />
}
