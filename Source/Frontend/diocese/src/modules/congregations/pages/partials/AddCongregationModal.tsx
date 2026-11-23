import { useEffect, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { FormSelect, FormTextField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Stack } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useAddCongregation, useCongregationMasterOptions, useCongregationProvinceOptions } from '../../hooks/useCongregations'
import type { CongregationPresenceFormValues } from '../../types/Congregation.types'
import { EMPTY_PRESENCE, toMasterOptions, toPresenceInput, toProvinceOptions, type CongregationKindConfig } from '../../utils/congregationUtils'
import { congregationPresenceSchema } from '../../validators/Congregation.validator'

export interface AddCongregationModalProps {
  kind: CongregationKindConfig
  onClose: () => void
}

/**
 * The Add Congregation dialog: a congregation of the master (searched on the server as the user types: active, of the menu's type and not yet in the diocese), a province of that
 * congregation and the arrival date. It is mounted only while open, so it always starts empty; it closes after a successful save and stays open on a refusal.
 */
export function AddCongregationModal({ kind, onClose }: AddCongregationModalProps) {
  //#region States
  const [search, setSearch] = useState('')
  //#endregion

  //#region Hooks
  const debouncedSearch = useDebounce(search, appConfig.searchDebounceMs)
  const save = useAddCongregation(kind)
  const { control, handleSubmit, setValue } = useForm<CongregationPresenceFormValues>({ resolver: zodResolver(congregationPresenceSchema), defaultValues: EMPTY_PRESENCE })
  const congregationId = useWatch({ control, name: 'congregationId' })
  const masters = useCongregationMasterOptions(kind, debouncedSearch)
  const provinces = useCongregationProvinceOptions(kind, toPositiveInt(congregationId))
  //#endregion

  //#region Functions
  const masterOptions = toMasterOptions(masters.data ?? [])
  const provinceOptions = toProvinceOptions(provinces.data ?? [])
  const today = todayIsoDate()
  //#endregion

  //#region Effects
  useEffect(() => {
    setValue('provinceId', '')
  }, [congregationId, setValue])
  //#endregion

  //#region Handlers
  const onValid = (values: CongregationPresenceFormValues) => {
    save.mutate(toPresenceInput(values), {
      onSuccess: (result) => { notify.result(kind.title, result); onClose() },
      onError: (e) => { notify.failure(kind.title, e) },
    })
  }

  const onInvalid = (errors: FieldErrors<CongregationPresenceFormValues>) => {
    notify.error(kind.title, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id={`dlgAdd${kind.label}Congregation`}
      open
      onClose={onClose}
      title="Add Congregation"
      footer={(
        <>
          <Button id={`btnSave${kind.label}Congregation`} variant="primary" startIcon={<Icon as={Save} />} loading={save.isPending} onClick={() => { void submit() }}>Save</Button>
          <Button id={`btnCancel${kind.label}Congregation`} variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <FormSelect
          id="ddlCongregation"
          control={control}
          name="congregationId"
          label="Congregation"
          required
          placeholder="Select congregation"
          options={masterOptions}
          onSearch={setSearch}
          loading={masters.isFetching}
        />
        <FormSelect id="ddlProvince" control={control} name="provinceId" label="Province" placeholder="Select province" options={provinceOptions} loading={provinces.isFetching} disabled={!congregationId} />
        <FormTextField id="dtpArrivedOn" control={control} name="arrivedOn" label="Arrived On" type="date" placeholder="Select arrived on" max={today} />
      </Stack>
    </Modal>
  )
  //#endregion
}
